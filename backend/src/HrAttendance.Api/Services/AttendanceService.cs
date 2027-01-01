using System.Data;
using HrAttendance.Api.Data;
using HrAttendance.Domain;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Services;

public class AttendanceService(AppDbContext db, BusinessClock clock)
{
    public async Task<AttendanceRecord> CheckInAsync(int employeeId, DateTime? at, string? remarks)
    {
        var time = ResolveTime(at);
        var employee = await db.Employees.Include(e => e.Branch).SingleOrDefaultAsync(e => e.Id == employeeId)
            ?? throw AppException.NotFound("Employee");
        if (!employee.IsActive) throw new AppException("Employee is inactive.");

        if (await OpenRecords(time).AnyAsync(a => a.EmployeeId == employeeId))
            throw AppException.Conflict("Already checked in.");

        var earliestStart = time.AddHours(WorkPolicy.EarlyCheckInHours);
        var roster = await db.RosterEntries
            .Where(r => r.EmployeeId == employeeId && r.StartAt <= earliestStart && r.EndAt > time)
            .OrderBy(r => r.StartAt).FirstOrDefaultAsync();
        var workDate = roster?.WorkDate ?? DateOnly.FromDateTime(time);
        if (await db.Attendance.AnyAsync(a => a.EmployeeId == employeeId && a.WorkDate == workDate))
            throw AppException.Conflict($"Attendance for {workDate:yyyy-MM-dd} is already recorded.");

        var record = new AttendanceRecord
        {
            Employee = employee,
            EmployeeId = employee.Id,
            Branch = employee.Branch,
            BranchId = employee.BranchId,
            RosterEntryId = roster?.Id,
            WorkDate = workDate,
            CheckInAt = time,
            Remarks = remarks ?? (roster is null ? "Unscheduled" : null)
        };
        AttendanceCalculator.Apply(record, roster, employee.Type);
        db.Attendance.Add(record);
        await db.SaveChangesAsync();
        return record;
    }

    /// <param name="overrideCoverage">Lets HR check out the last person of a type, e.g. for an emergency.</param>
    public async Task<AttendanceRecord> CheckOutAsync(int employeeId, DateTime? at, string? remarks, bool overrideCoverage)
    {
        var time = ResolveTime(at);
        // Serializable so that two colleagues cannot both leave by each seeing the other as present.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var record = await OpenRecords(time)
            .Include(a => a.Employee).Include(a => a.Branch).Include(a => a.RosterEntry)
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.CheckInAt).FirstOrDefaultAsync()
            ?? throw AppException.NotFound("Open check-in");

        var type = record.Employee!.Type;
        if (!overrideCoverage
            && WorkPolicy.RequiresCoverage(record.Branch!.OperationType)
            && WorkPolicy.IsOpenAt(record.Branch, time)
            && !await OpenRecords(time).AnyAsync(a =>
                a.BranchId == record.BranchId && a.EmployeeId != employeeId && a.Employee!.Type == type))
        {
            throw AppException.Conflict(
                $"You are the only {type.ToString().ToLowerInvariant()} on duty. Wait for your relief to check in, or ask HR to override.");
        }

        record.CheckOutAt = time;
        if (remarks is not null) record.Remarks = remarks;
        AttendanceCalculator.Apply(record, record.RosterEntry, type);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return record;
    }

    public async Task<AttendanceRecord> CorrectAsync(int id, DateTime checkInAt, DateTime? checkOutAt, string remarks)
    {
        var record = await db.Attendance
            .Include(a => a.Employee).Include(a => a.Branch).Include(a => a.RosterEntry)
            .SingleOrDefaultAsync(a => a.Id == id) ?? throw AppException.NotFound("Attendance record");

        if (checkInAt > clock.Now || checkOutAt > clock.Now) throw new AppException("Times cannot be in the future.");
        if (checkOutAt is { } o && (o <= checkInAt || o - checkInAt > TimeSpan.FromHours(24)))
            throw new AppException("Check-out must be within 24 hours after check-in.");

        record.CheckInAt = checkInAt;
        record.CheckOutAt = checkOutAt;
        record.Remarks = remarks;
        AttendanceCalculator.Apply(record, record.RosterEntry, record.Employee!.Type);
        await db.SaveChangesAsync();
        return record;
    }

    /// <summary>People who are on duty at the given time.</summary>
    public IQueryable<AttendanceRecord> OpenRecords(DateTime time)
    {
        var cutoff = time.AddHours(-WorkPolicy.MaxOpenRecordHours);
        return db.Attendance.Where(a => a.CheckOutAt == null && a.CheckInAt <= time && a.CheckInAt > cutoff);
    }

    private DateTime ResolveTime(DateTime? at)
    {
        var now = clock.Now;
        if (at > now) throw new AppException("Time cannot be in the future.");
        return at ?? now;
    }
}
