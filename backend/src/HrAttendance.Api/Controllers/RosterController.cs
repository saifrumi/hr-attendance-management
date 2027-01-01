using HrAttendance.Api.Contracts;
using HrAttendance.Api.Data;
using HrAttendance.Api.Services;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Controllers;

internal static class DateRange
{
    public static void Validate(DateOnly from, DateOnly to)
    {
        if (to < from || to.DayNumber - from.DayNumber > 61)
            throw new AppException("Choose a date range of at most 62 days.");
    }
}

[ApiController, Route("api/roster"), Authorize(Roles = nameof(UserRole.Admin))]
public class RosterController(AppDbContext db, RosterService rosters) : ControllerBase
{
    [HttpGet("shifts")]
    public Task<List<ShiftDto>> Shifts() =>
        db.Shifts.OrderBy(s => s.Id)
            .Select(s => new ShiftDto(s.Id, s.Name, s.OperationType, s.EmployeeType, s.StartTime, s.DurationHours))
            .ToListAsync();

    [HttpGet]
    public Task<List<RosterDto>> List(int branchId, DateOnly from, DateOnly to)
    {
        DateRange.Validate(from, to);
        return db.RosterEntries.Where(r => r.BranchId == branchId && r.WorkDate >= from && r.WorkDate <= to)
            .OrderBy(r => r.StartAt).ThenBy(r => r.Employee!.Code)
            .Select(Mapping.Roster).ToListAsync();
    }

    [HttpGet("coverage")]
    public Task<List<CoverageGap>> Coverage(int branchId, DateOnly from, DateOnly to)
    {
        DateRange.Validate(from, to);
        return rosters.CoverageAsync(branchId, from, to);
    }

    /// <summary>Replaces the branch's not-yet-started shifts and returns any remaining coverage gaps.</summary>
    [HttpPost("generate")]
    public Task<List<CoverageGap>> Generate(GenerateRosterRequest request) =>
        rosters.GenerateAsync(request.BranchId, request.From, request.Days);

    [HttpPost]
    public async Task<RosterDto> Add(AddRosterRequest request) =>
        (await rosters.AddAsync(request.EmployeeId, request.ShiftId, request.WorkDate)).ToDto();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await rosters.RemoveAsync(id);
        return NoContent();
    }
}
