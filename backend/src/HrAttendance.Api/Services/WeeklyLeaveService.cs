using HrAttendance.Api.Contracts;
using HrAttendance.Api.Data;
using HrAttendance.Domain;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Services;

public class WeeklyLeaveService(AppDbContext db, RosterService rosters, BusinessClock clock)
{
    public async Task<WeeklyLeaveSheet> SheetAsync(int branchId, DateOnly date)
    {
        var weekStart = WorkPolicy.WeekStart(date);
        var weekEnd = weekStart.AddDays(6);
        var branch = await db.Branches.FindAsync(branchId) ?? throw AppException.NotFound("Branch");
        var employees = await db.Employees
            .Where(e => e.BranchId == branchId && e.IsActive && e.JoinDate <= weekEnd)
            .OrderBy(e => e.Type).ThenBy(e => e.Code).AsNoTracking().ToListAsync();
        var ids = employees.Select(e => e.Id).ToList();
        var defined = await db.EmployeeWeeklyLeaves
            .Where(l => l.WeekStart == weekStart && ids.Contains(l.EmployeeId)).AsNoTracking().ToListAsync();
        var attended = (await db.Attendance
                .Where(a => a.WorkDate >= weekStart && a.WorkDate <= weekEnd && ids.Contains(a.EmployeeId))
                .Select(a => new { a.EmployeeId, a.WorkDate }).ToListAsync())
            .ToLookup(a => a.EmployeeId, a => a.WorkDate);
        var approved = (await db.Leaves
                .Where(l => l.Status == LeaveStatus.Approved && l.FromDate <= weekEnd && l.ToDate >= weekStart
                    && ids.Contains(l.EmployeeId))
                .AsNoTracking().ToListAsync())
            .ToLookup(l => l.EmployeeId);
        var week = Enumerable.Range(0, 7).Select(weekStart.AddDays).ToList();
        var today = clock.Today;

        var rows = employees.Select(e =>
        {
            var offDate = WorkPolicy.OffDate(e, weekStart, branch.ClosedDay, defined);
            return new WeeklyLeaveRow(e.Id, e.Code, e.FullName, e.Type, offDate,
                defined.Any(l => l.EmployeeId == e.Id),
                // A closing day cannot be moved, and a leave already taken cannot be given again.
                branch.ClosedDay is not null || offDate < today,
                attended[e.Id].ToList(),
                week.Where(d => approved[e.Id].Any(l => l.FromDate <= d && l.ToDate >= d)).ToList());
        }).ToList();

        return new(weekStart, today, rows);
    }

    /// <summary>Saves the chosen leave days and rebuilds the not-yet-started part of an existing roster.</summary>
    public async Task<WeeklyLeaveResult> SaveAsync(SaveWeeklyLeaveRequest request)
    {
        var weekStart = request.WeekStart;
        var weekEnd = weekStart.AddDays(6);
        var today = clock.Today;
        var now = clock.Now;
        if (weekStart != WorkPolicy.WeekStart(weekStart)) throw new AppException("The week must start on a Monday.");
        if (weekEnd < today) throw new AppException("Past weeks cannot be changed.");

        var branch = await db.Branches.FindAsync(request.BranchId) ?? throw AppException.NotFound("Branch");
        var ids = request.Items.Select(i => i.EmployeeId).ToList();
        if (ids.Distinct().Count() != ids.Count) throw new AppException("Each employee can have one leave day per week.");
        var employees = await db.Employees
            .Where(e => ids.Contains(e.Id) && e.BranchId == branch.Id && e.IsActive)
            .ToDictionaryAsync(e => e.Id);
        var defined = await db.EmployeeWeeklyLeaves
            .Where(l => l.WeekStart == weekStart && ids.Contains(l.EmployeeId)).ToListAsync();
        var changed = false;

        foreach (var item in request.Items)
        {
            if (!employees.TryGetValue(item.EmployeeId, out var employee))
                throw new AppException("Only active employees of the selected branch can be scheduled.");
            if (item.LeaveDate < weekStart || item.LeaveDate > weekEnd)
                throw new AppException($"{employee.Code}: the leave day is outside the selected week.");

            var current = WorkPolicy.OffDate(employee, weekStart, branch.ClosedDay, defined);
            if (item.LeaveDate != current)
            {
                if (branch.ClosedDay is not null)
                    throw new AppException($"{employee.Code}: the weekly leave is the branch's closing day.");
                if (current < today)
                    throw AppException.Conflict($"{employee.Code} has already had this week's leave.");
                if (item.LeaveDate < today)
                    throw new AppException($"{employee.Code}: a past day cannot be given as leave.");
                if (await db.Attendance.AnyAsync(a => a.EmployeeId == employee.Id && a.WorkDate == item.LeaveDate)
                    || await db.RosterEntries.AnyAsync(r => r.EmployeeId == employee.Id
                        && r.WorkDate == item.LeaveDate && r.StartAt <= now))
                    throw AppException.Conflict($"{employee.Code}: the shift on that day has already started or been attended.");
                changed = true;
            }
            if (branch.ClosedDay is not null) continue;

            var row = defined.SingleOrDefault(l => l.EmployeeId == employee.Id);
            if (row is null)
                db.EmployeeWeeklyLeaves.Add(new() { EmployeeId = employee.Id, WeekStart = weekStart, LeaveDate = item.LeaveDate });
            else
                row.LeaveDate = item.LeaveDate;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.SaveChangesAsync();

        var rostered = changed
            ? await db.RosterEntries
                .Where(r => r.BranchId == branch.Id && r.WorkDate >= weekStart && r.WorkDate <= weekEnd && r.StartAt > now)
                .Select(r => r.WorkDate).Distinct().ToListAsync()
            : [];
        List<CoverageGap> gaps = [];
        if (rostered.Count > 0)
        {
            var from = rostered.Min();
            gaps = await rosters.GenerateAsync(branch.Id, from, rostered.Max().DayNumber - from.DayNumber + 1);
        }
        await transaction.CommitAsync();

        return new(rostered.Count > 0, gaps);
    }
}
