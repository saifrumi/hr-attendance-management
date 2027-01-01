using HrAttendance.Api.Contracts;
using HrAttendance.Api.Data;
using HrAttendance.Api.Services;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Controllers;

[ApiController, Route("api/zones"), Authorize(Roles = nameof(UserRole.Admin))]
public class ZonesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<ZoneDto>> List() =>
        db.Zones.OrderBy(z => z.Name).Select(z => new ZoneDto(z.Id, z.Code, z.Name, z.Branches.Count)).ToListAsync();

    [HttpPost]
    public async Task<ActionResult<ZoneDto>> Create(ZoneRequest request)
    {
        var company = await db.Companies.FirstOrDefaultAsync() ?? new Company { Name = "My Company" };
        var zone = new Zone { Company = company, Code = request.Code.Trim(), Name = request.Name.Trim() };
        db.Zones.Add(zone);
        await db.SaveChangesAsync();
        return Created($"api/zones/{zone.Id}", new ZoneDto(zone.Id, zone.Code, zone.Name, 0));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ZoneRequest request)
    {
        var zone = await db.Zones.FindAsync(id) ?? throw AppException.NotFound("Zone");
        (zone.Code, zone.Name) = (request.Code.Trim(), request.Name.Trim());
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var zone = await db.Zones.FindAsync(id) ?? throw AppException.NotFound("Zone");
        if (await db.Branches.AnyAsync(b => b.ZoneId == id)) throw AppException.Conflict("The zone still has branches.");
        db.Remove(zone);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController, Route("api/branches"), Authorize(Roles = nameof(UserRole.Admin))]
public class BranchesController(AppDbContext db, RosterService rosters) : ControllerBase
{
    [HttpGet]
    public async Task<List<BranchDto>> List()
    {
        var shifts = await db.Shifts.ToListAsync();
        var branches = await db.Branches
            .OrderBy(b => b.Code)
            .Select(b => new
            {
                Branch = b,
                ZoneName = b.Zone!.Name,
                Executives = b.Employees.Count(e => e.IsActive && e.Type == EmployeeType.Executive),
                Labours = b.Employees.Count(e => e.IsActive && e.Type == EmployeeType.Labour)
            })
            .ToListAsync();

        return branches.Select(x => new BranchDto(
            x.Branch.Id, x.Branch.ZoneId, x.ZoneName, x.Branch.Code, x.Branch.Name, x.Branch.Address,
            x.Branch.OperationType, x.Branch.ClosedDay, x.Executives, x.Labours,
            WorkPolicy.MinimumHeadcount(x.Branch.OperationType, EmployeeType.Executive, shifts),
            WorkPolicy.MinimumHeadcount(x.Branch.OperationType, EmployeeType.Labour, shifts))).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<int>> Create(BranchRequest request)
    {
        var branch = new Branch { Code = "", Name = "" };
        await ApplyAsync(branch, request);
        db.Branches.Add(branch);
        await db.SaveChangesAsync();
        return Created($"api/branches/{branch.Id}", branch.Id);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, BranchRequest request)
    {
        var branch = await db.Branches.Include(b => b.Employees).SingleOrDefaultAsync(b => b.Id == id)
            ?? throw AppException.NotFound("Branch");
        var previous = (branch.OperationType, branch.ClosedDay);
        await ApplyAsync(branch, request);

        if (previous != (branch.OperationType, branch.ClosedDay))
        {
            if (branch.OperationType == BranchOperationType.HeadOffice && branch.Employees.Any(e => e.IsActive && e.Type == EmployeeType.Labour))
                throw AppException.Conflict("The head office has executives only. Move labour staff first.");
            if (branch.ClosedDay is { } closed)
                branch.Employees.ForEach(e => e.WeeklyOffDay = closed);
            await rosters.RemoveFutureAsync(r => r.BranchId == id);
        }

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var branch = await db.Branches.FindAsync(id) ?? throw AppException.NotFound("Branch");
        if (await db.Employees.AnyAsync(e => e.BranchId == id)) throw AppException.Conflict("The branch still has employees.");
        db.Remove(branch);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task ApplyAsync(Branch branch, BranchRequest request)
    {
        var isHeadOffice = request.OperationType == BranchOperationType.HeadOffice;
        if (!isHeadOffice && !await db.Zones.AnyAsync(z => z.Id == request.ZoneId))
            throw new AppException("A branch must belong to a zone.");
        if (request.OperationType != BranchOperationType.TwentyFourSeven && request.ClosedDay is null)
            throw new AppException("A weekly closing day is required.");

        branch.ZoneId = isHeadOffice ? null : request.ZoneId;
        branch.Code = request.Code.Trim();
        branch.Name = request.Name.Trim();
        branch.Address = request.Address?.Trim();
        branch.OperationType = request.OperationType;
        branch.ClosedDay = request.OperationType == BranchOperationType.TwentyFourSeven ? null : request.ClosedDay;
    }
}

[ApiController, Route("api/employees"), Authorize(Roles = nameof(UserRole.Admin))]
public class EmployeesController(AppDbContext db, RosterService rosters, IPasswordHasher<UserAccount> hasher) : ControllerBase
{
    [HttpGet]
    public async Task<List<EmployeeDto>> List(int? branchId)
    {
        var employees = await db.Employees.Include(e => e.Branch)
            .Where(e => branchId == null || e.BranchId == branchId)
            .OrderBy(e => e.Code).AsNoTracking().ToListAsync();
        return employees.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<EmployeeDto> Get(int id) =>
        ToDto(await db.Employees.Include(e => e.Branch).SingleOrDefaultAsync(e => e.Id == id)
            ?? throw AppException.NotFound("Employee"));

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create(EmployeeRequest request)
    {
        var employee = new Employee { Code = "", FullName = "" };
        await ApplyAsync(employee, request);
        db.Employees.Add(employee);
        await SetLoginAsync(employee, request.Password);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = employee.Id }, ToDto(employee));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EmployeeRequest request)
    {
        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == id) ?? throw AppException.NotFound("Employee");
        var previous = (employee.BranchId, employee.Type, employee.WeeklyOffDay, employee.IsActive);
        await ApplyAsync(employee, request);
        if (previous != (employee.BranchId, employee.Type, employee.WeeklyOffDay, employee.IsActive))
            await rosters.RemoveFutureAsync(r => r.EmployeeId == id);
        await SetLoginAsync(employee, request.Password);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task ApplyAsync(Employee employee, EmployeeRequest request)
    {
        var branch = await db.Branches.FindAsync(request.BranchId) ?? throw AppException.NotFound("Branch");
        if (branch.OperationType == BranchOperationType.HeadOffice && request.Type != EmployeeType.Executive)
            throw new AppException("Only executives can be assigned to the head office.");

        employee.Branch = branch;
        employee.BranchId = branch.Id;
        employee.Code = request.Code.Trim().ToUpperInvariant();
        employee.FullName = request.FullName.Trim();
        employee.Phone = request.Phone?.Trim();
        employee.Type = request.Type;
        // Where the branch closes weekly, that day is everyone's weekly off.
        employee.WeeklyOffDay = branch.ClosedDay ?? request.WeeklyOffDay;
        employee.JoinDate = request.JoinDate;
        employee.IsActive = request.IsActive;
    }

    private async Task SetLoginAsync(Employee employee, string? password)
    {
        var user = employee.Id == 0 ? null : await db.Users.SingleOrDefaultAsync(u => u.EmployeeId == employee.Id);
        var username = employee.Code.ToLowerInvariant();
        if (user is not null) user.Username = username;
        if (string.IsNullOrEmpty(password)) return;

        if (user is null) db.Users.Add(user = new UserAccount { Username = username, Role = UserRole.Employee, Employee = employee });
        user.PasswordHash = hasher.HashPassword(user, password);
    }

    private static EmployeeDto ToDto(Employee e) => new(e.Id, e.BranchId, e.Branch!.Name, e.Code, e.FullName, e.Phone,
        e.Type, e.WeeklyOffDay, e.JoinDate, e.IsActive, WorkPolicy.DailyHours(e.Type));
}
