using HrAttendance.Api.Contracts;
using HrAttendance.Api.Data;
using HrAttendance.Api.Services;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Controllers;

/// <summary>Self-service for the signed-in employee. Times always come from the server clock.</summary>
[ApiController, Route("api/me")]
public class MeController(AppDbContext db, AttendanceService attendance, BusinessClock clock) : ControllerBase
{
    [HttpGet("today")]
    public async Task<TodayDto> Today()
    {
        var id = User.RequireEmployeeId();
        var now = clock.Now;
        var shift = await db.RosterEntries.Where(r => r.EmployeeId == id && r.EndAt > now)
            .OrderBy(r => r.StartAt).Select(Mapping.Roster).FirstOrDefaultAsync();
        var open = await attendance.OpenRecords(now).Where(a => a.EmployeeId == id)
            .Select(Mapping.Attendance).FirstOrDefaultAsync();
        return new(now, shift, open);
    }

    [HttpPost("check-in")]
    public async Task<AttendanceDto> CheckIn(SelfAttendanceRequest request) =>
        (await attendance.CheckInAsync(User.RequireEmployeeId(), null, request.Remarks)).ToDto();

    [HttpPost("check-out")]
    public async Task<AttendanceDto> CheckOut(SelfAttendanceRequest request) =>
        (await attendance.CheckOutAsync(User.RequireEmployeeId(), null, request.Remarks, overrideCoverage: false)).ToDto();

    [HttpGet("roster")]
    public Task<List<RosterDto>> Roster(DateOnly from, DateOnly to)
    {
        DateRange.Validate(from, to);
        var id = User.RequireEmployeeId();
        return db.RosterEntries.Where(r => r.EmployeeId == id && r.WorkDate >= from && r.WorkDate <= to)
            .OrderBy(r => r.StartAt).Select(Mapping.Roster).ToListAsync();
    }

    [HttpGet("attendance")]
    public Task<List<AttendanceDto>> Attendance(DateOnly from, DateOnly to)
    {
        DateRange.Validate(from, to);
        var id = User.RequireEmployeeId();
        return db.Attendance.Where(a => a.EmployeeId == id && a.WorkDate >= from && a.WorkDate <= to)
            .OrderByDescending(a => a.WorkDate).Select(Mapping.Attendance).ToListAsync();
    }
}

[ApiController, Route("api/attendance"), Authorize(Roles = nameof(UserRole.Admin))]
public class AttendanceController(AppDbContext db, AttendanceService attendance) : ControllerBase
{
    [HttpGet]
    public Task<List<AttendanceDto>> List(DateOnly from, DateOnly to, int? branchId)
    {
        DateRange.Validate(from, to);
        return db.Attendance
            .Where(a => a.WorkDate >= from && a.WorkDate <= to && (branchId == null || a.BranchId == branchId))
            .OrderByDescending(a => a.CheckInAt).Select(Mapping.Attendance).ToListAsync();
    }

    [HttpPost("{employeeId:int}/check-in")]
    public async Task<AttendanceDto> CheckIn(int employeeId, ManualAttendanceRequest request) =>
        (await attendance.CheckInAsync(employeeId, request.At, request.Remarks)).ToDto();

    [HttpPost("{employeeId:int}/check-out")]
    public async Task<AttendanceDto> CheckOut(int employeeId, ManualAttendanceRequest request) =>
        (await attendance.CheckOutAsync(employeeId, request.At, request.Remarks, request.OverrideCoverage)).ToDto();

    [HttpPut("{id:int}")]
    public async Task<AttendanceDto> Correct(int id, CorrectAttendanceRequest request) =>
        (await attendance.CorrectAsync(id, request.CheckInAt, request.CheckOutAt, request.Remarks)).ToDto();
}
