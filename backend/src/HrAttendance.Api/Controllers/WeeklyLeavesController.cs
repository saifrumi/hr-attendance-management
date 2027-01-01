using HrAttendance.Api.Contracts;
using HrAttendance.Api.Services;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAttendance.Api.Controllers;

[ApiController, Route("api/weekly-leaves"), Authorize(Roles = nameof(UserRole.Admin))]
public class WeeklyLeavesController(WeeklyLeaveService weeklyLeaves) : ControllerBase
{
    /// <summary>One row per employee for the week containing <paramref name="weekStart"/>.</summary>
    [HttpGet]
    public Task<WeeklyLeaveSheet> Get(int branchId, DateOnly weekStart) => weeklyLeaves.SheetAsync(branchId, weekStart);

    [HttpPut]
    public Task<WeeklyLeaveResult> Save(SaveWeeklyLeaveRequest request) => weeklyLeaves.SaveAsync(request);
}
