using HrAttendance.Api.Contracts;
using HrAttendance.Api.Data;
using HrAttendance.Api.Services;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Controllers;

[ApiController, Route("api/leaves")]
public class LeavesController(AppDbContext db, RosterService rosters) : ControllerBase
{
    private bool IsAdmin => User.IsInRole(nameof(UserRole.Admin));

    [HttpGet]
    public Task<List<LeaveDto>> List()
    {
        var own = IsAdmin ? (int?)null : User.RequireEmployeeId();
        return db.Leaves.Where(l => own == null || l.EmployeeId == own)
            .OrderByDescending(l => l.FromDate).Take(200).Select(Mapping.Leave).ToListAsync();
    }

    [HttpPost]
    public async Task<LeaveDto> Create(LeaveCreateRequest request)
    {
        var employeeId = IsAdmin ? request.EmployeeId ?? User.RequireEmployeeId() : User.RequireEmployeeId();
        if (request.ToDate < request.FromDate || request.ToDate.DayNumber - request.FromDate.DayNumber > 60)
            throw new AppException("Invalid leave period.");
        var employee = await db.Employees.FindAsync(employeeId) ?? throw AppException.NotFound("Employee");
        if (await db.Leaves.AnyAsync(l => l.EmployeeId == employeeId && l.Status != LeaveStatus.Rejected
                && l.FromDate <= request.ToDate && l.ToDate >= request.FromDate))
            throw AppException.Conflict("A leave request already covers part of this period.");

        var leave = new LeaveRequest
        {
            Employee = employee,
            EmployeeId = employeeId,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            Reason = request.Reason.Trim()
        };
        db.Leaves.Add(leave);
        await db.SaveChangesAsync();
        return leave.ToDto();
    }

    [HttpPost("{id:int}/approve"), Authorize(Roles = nameof(UserRole.Admin))]
    public Task<LeaveDto> Approve(int id) => DecideAsync(id, LeaveStatus.Approved);

    [HttpPost("{id:int}/reject"), Authorize(Roles = nameof(UserRole.Admin))]
    public Task<LeaveDto> Reject(int id) => DecideAsync(id, LeaveStatus.Rejected);

    private async Task<LeaveDto> DecideAsync(int id, LeaveStatus status)
    {
        var leave = await db.Leaves.Include(l => l.Employee).SingleOrDefaultAsync(l => l.Id == id)
            ?? throw AppException.NotFound("Leave request");
        if (leave.Status != LeaveStatus.Pending) throw AppException.Conflict("The request has already been decided.");

        leave.Status = status;
        if (status == LeaveStatus.Approved)
            await rosters.RemoveFutureAsync(r => r.EmployeeId == leave.EmployeeId
                && r.WorkDate >= leave.FromDate && r.WorkDate <= leave.ToDate);
        await db.SaveChangesAsync();
        return leave.ToDto();
    }
}

[ApiController, Route("api/dashboard"), Authorize(Roles = nameof(UserRole.Admin))]
public class DashboardController(AppDbContext db, AttendanceService attendance, BusinessClock clock) : ControllerBase
{
    /// <summary>Who is on duty right now, and which open branches lack an executive or a labour.</summary>
    [HttpGet("presence")]
    public async Task<List<PresenceDto>> Presence()
    {
        var now = clock.Now;
        var branches = await db.Branches.Include(b => b.Zone).OrderBy(b => b.Code).AsNoTracking().ToListAsync();
        var present = await attendance.OpenRecords(now)
            .Select(a => new { a.BranchId, a.Employee!.Type }).ToListAsync();

        return branches.Select(b =>
        {
            var executives = present.Count(p => p.BranchId == b.Id && p.Type == EmployeeType.Executive);
            var labours = present.Count(p => p.BranchId == b.Id && p.Type == EmployeeType.Labour);
            var open = WorkPolicy.IsOpenAt(b, now);
            var status = !open ? "Closed"
                : !WorkPolicy.RequiresCoverage(b.OperationType) ? "NotRequired"
                : executives > 0 && labours > 0 ? "Covered" : "Uncovered";
            return new PresenceDto(b.Id, b.Zone?.Name ?? "Head Office", b.Name, b.OperationType, open, executives, labours, status);
        }).ToList();
    }

    [HttpGet("monthly-report")]
    public async Task<List<MonthlyReportRow>> Monthly(int year, int month, int? branchId)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12) throw new AppException("Invalid month.");
        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);
        var now = clock.Now;
        var staleBefore = now.AddHours(-WorkPolicy.MaxOpenRecordHours);

        var employees = await db.Employees.Include(e => e.Branch)
            .Where(e => branchId == null || e.BranchId == branchId).OrderBy(e => e.Code).AsNoTracking().ToListAsync();
        var records = (await db.Attendance.Where(a => a.WorkDate >= from && a.WorkDate <= to).AsNoTracking().ToListAsync())
            .ToLookup(a => a.EmployeeId);
        var finishedShifts = (await db.RosterEntries
                .Where(r => r.WorkDate >= from && r.WorkDate <= to && r.EndAt <= now).AsNoTracking().ToListAsync())
            .ToLookup(r => r.EmployeeId);
        var leaves = (await db.Leaves
                .Where(l => l.Status == LeaveStatus.Approved && l.FromDate <= to && l.ToDate >= from).AsNoTracking().ToListAsync())
            .ToLookup(l => l.EmployeeId);
        var firstWeek = WorkPolicy.WeekStart(from);
        var weeklyLeaves = (await db.EmployeeWeeklyLeaves
                .Where(l => l.WeekStart >= firstWeek && l.WeekStart <= to).AsNoTracking().ToListAsync())
            .ToLookup(l => l.EmployeeId);

        return employees.Select(e =>
        {
            var own = records[e.Id].ToList();
            var attended = own.Select(a => a.WorkDate).ToHashSet();
            var leaveDates = leaves[e.Id]
                .SelectMany(l => Enumerable.Range(0, l.ToDate.DayNumber - l.FromDate.DayNumber + 1).Select(l.FromDate.AddDays))
                .Where(d => d >= from && d <= to
                    && d != WorkPolicy.OffDate(e, WorkPolicy.WeekStart(d), e.Branch!.ClosedDay, weeklyLeaves[e.Id]))
                .ToHashSet();
            return new MonthlyReportRow(
                e.Id, e.Code, e.FullName, e.Type, e.Branch!.Name,
                own.Count,
                own.Count(a => a.LateMinutes > 0),
                own.Count(a => a.Status == AttendanceStatus.HalfDay),
                finishedShifts[e.Id].Count(r => !attended.Contains(r.WorkDate) && !leaveDates.Contains(r.WorkDate)),
                leaveDates.Count,
                own.Count(a => a.CheckOutAt == null && a.CheckInAt <= staleBefore),
                Math.Round(own.Sum(a => a.WorkedMinutes) / 60.0, 2),
                Math.Round(own.Sum(a => a.OvertimeMinutes) / 60.0, 2));
        }).ToList();
    }
}
