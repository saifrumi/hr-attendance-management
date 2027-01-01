using System.Linq.Expressions;
using HrAttendance.Api.Data;
using HrAttendance.Domain;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Services;

public class RosterService(AppDbContext db, BusinessClock clock)
{
    public async Task<List<CoverageGap>> GenerateAsync(int branchId, DateOnly from, int days)
    {
        if (from < clock.Today) throw new AppException("A roster cannot be generated for past dates.");
        var to = from.AddDays(days - 1);
        var branch = await FindBranchAsync(branchId);

        // Shifts that already started, or have attendance, are history and stay as they are.
        var now = clock.Now;
        var replaceable = await db.RosterEntries
            .Where(r => r.BranchId == branchId && r.WorkDate >= from && r.WorkDate <= to && r.StartAt > now
                && !db.Attendance.Any(a => a.RosterEntryId == r.Id))
            .ToListAsync();

        var request = await BuildRequestAsync(branch, from, days, replaceable.Select(r => r.Id).ToHashSet());
        // Delete first: the replacements reuse the same (employee, date) unique keys.
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync() : null;
        db.RosterEntries.RemoveRange(replaceable);
        await db.SaveChangesAsync();
        // Never create already finished shifts: they would be reported as absences.
        db.RosterEntries.AddRange(RosterGenerator.Generate(request).Where(r => r.EndAt > now));
        await db.SaveChangesAsync();
        if (transaction is not null) await transaction.CommitAsync();

        return await CoverageAsync(branchId, from, to);
    }

    public async Task<RosterEntry> AddAsync(int employeeId, int shiftId, DateOnly date)
    {
        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == employeeId && e.IsActive)
            ?? throw AppException.NotFound("Active employee");
        var branch = await FindBranchAsync(employee.BranchId);
        var shift = await db.Shifts.FindAsync(shiftId) ?? throw AppException.NotFound("Shift");

        if (shift.OperationType != branch.OperationType || shift.EmployeeType != employee.Type)
            throw new AppException("This shift does not apply to the employee's branch and type.");
        if (date < clock.Today) throw new AppException("Past rosters cannot be changed.");
        if (!WorkPolicy.IsOpenOn(branch, date)) throw new AppException("The branch is closed that day.");

        var request = await BuildRequestAsync(branch, date, 1, []);
        if (!RosterGenerator.CanWork(request, employee, date, shift, request.FixedEntries))
            throw AppException.Conflict("Not allowed: weekly off, leave, already rostered that day, or less than the minimum rest.");

        var entry = new RosterEntry
        {
            Employee = employee,
            EmployeeId = employee.Id,
            BranchId = branch.Id,
            Shift = shift,
            ShiftId = shift.Id,
            WorkDate = date,
            StartAt = shift.StartOn(date),
            EndAt = shift.EndOn(date)
        };
        db.RosterEntries.Add(entry);
        await db.SaveChangesAsync();
        return entry;
    }

    public async Task RemoveAsync(int id)
    {
        var entry = await db.RosterEntries.FindAsync(id) ?? throw AppException.NotFound("Roster entry");
        if (entry.WorkDate < clock.Today || await db.Attendance.AnyAsync(a => a.RosterEntryId == id))
            throw AppException.Conflict("Past or attended shifts cannot be removed.");
        db.Remove(entry);
        await db.SaveChangesAsync();
    }

    public async Task<List<CoverageGap>> CoverageAsync(int branchId, DateOnly from, DateOnly to)
    {
        var branch = await FindBranchAsync(branchId);
        var previous = from.AddDays(-1);
        var duties = await db.RosterEntries
            .Where(r => r.BranchId == branchId && r.WorkDate >= previous && r.WorkDate <= to)
            .Select(r => new DutyInterval(r.Employee!.Type, r.StartAt, r.EndAt))
            .ToListAsync();
        return CoverageAnalyzer.FindGaps(branch, from, to, duties);
    }

    /// <summary>Drops shifts that have not started yet, after a change that may invalidate them. Caller saves.</summary>
    public async Task RemoveFutureAsync(Expression<Func<RosterEntry, bool>> filter)
    {
        var now = clock.Now;
        var entries = await db.RosterEntries.Where(filter)
            .Where(r => r.StartAt > now && !db.Attendance.Any(a => a.RosterEntryId == r.Id))
            .ToListAsync();
        db.RosterEntries.RemoveRange(entries);
    }

    private async Task<Branch> FindBranchAsync(int id) =>
        await db.Branches.FindAsync(id) ?? throw AppException.NotFound("Branch");

    private async Task<RosterRequest> BuildRequestAsync(Branch branch, DateOnly from, int days, HashSet<int> excluded)
    {
        var to = from.AddDays(days - 1);
        var before = from.AddDays(-1);
        var after = to.AddDays(1);
        var employees = await db.Employees.Where(e => e.BranchId == branch.Id && e.IsActive).ToListAsync();
        var ids = employees.Select(e => e.Id).ToList();
        var leaves = await db.Leaves
            .Where(l => ids.Contains(l.EmployeeId) && l.Status == LeaveStatus.Approved && l.FromDate <= to && l.ToDate >= from)
            .ToListAsync();
        var existing = await db.RosterEntries.AsNoTracking()
            .Where(r => ids.Contains(r.EmployeeId) && r.WorkDate >= before && r.WorkDate <= after)
            .ToListAsync();
        var shifts = await db.Shifts.AsNoTracking().ToListAsync();
        var firstWeek = WorkPolicy.WeekStart(from);
        var weeklyLeaves = await db.EmployeeWeeklyLeaves.AsNoTracking()
            .Where(l => ids.Contains(l.EmployeeId) && l.WeekStart >= firstWeek && l.WeekStart <= to)
            .ToListAsync();
        return new(branch, shifts, employees, from, days, leaves,
            existing.Where(r => !excluded.Contains(r.Id)).ToList(), weeklyLeaves);
    }
}
