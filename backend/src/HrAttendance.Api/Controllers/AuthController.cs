using HrAttendance.Api.Contracts;
using HrAttendance.Api.Data;
using HrAttendance.Api.Services;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Controllers;

[ApiController, Route("api/auth")]
public class AuthController(AppDbContext db, IPasswordHasher<UserAccount> hasher, TokenService tokens) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var user = await db.Users.Include(u => u.Employee).SingleOrDefaultAsync(u => u.Username == username);
        if (user is null || user.Employee is { IsActive: false }
            || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return Problem(title: "Invalid username or password.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var (token, expires) = tokens.Create(user);
        return new LoginResponse(token, expires, user.Username, user.Role, user.EmployeeId);
    }
}
