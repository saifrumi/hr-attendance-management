using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace HrAttendance.Api.Services;

/// <summary>A business rule violation that is safe to show to the caller.</summary>
public class AppException(string message, int status = StatusCodes.Status400BadRequest) : Exception(message)
{
    public int Status { get; } = status;

    public static AppException NotFound(string what) => new($"{what} not found.", StatusCodes.Status404NotFound);
    public static AppException Conflict(string message) => new(message, StatusCodes.Status409Conflict);
}

public class AppExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            AppException app => (app.Status, app.Message),
            DbUpdateException => (StatusCodes.Status409Conflict, "The change conflicts with existing data (duplicate code or record in use)."),
            _ => (0, "")
        };
        if (status == 0) return false;

        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new() { HttpContext = context, ProblemDetails = new ProblemDetails { Status = status, Title = title } });
    }
}

/// <summary>Current time in the company's time zone.</summary>
public class BusinessClock(TimeProvider time, IConfiguration config)
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(config["BusinessTime:TimeZone"] ?? "UTC");

    /// <summary>Wall-clock time without an offset, matching what is read back from the database.</summary>
    public DateTime Now => DateTime.SpecifyKind(
        TimeZoneInfo.ConvertTimeFromUtc(time.GetUtcNow().UtcDateTime, _zone), DateTimeKind.Unspecified);
    public DateOnly Today => DateOnly.FromDateTime(Now);
}

public record JwtSettings(SymmetricSecurityKey Key)
{
    public const string Issuer = "hr-attendance";
}

public class TokenService(JwtSettings settings)
{
    public (string Token, DateTime ExpiresUtc) Create(UserAccount user)
    {
        // Token lifetimes are validated against the real clock, not the business clock.
        var now = DateTime.UtcNow;
        var expires = now.AddHours(8);
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("name", user.Username),
            new("role", user.Role.ToString())
        };
        if (user.EmployeeId is { } id) claims.Add(new("employeeId", id.ToString()));

        var jwt = new JwtSecurityToken(JwtSettings.Issuer, JwtSettings.Issuer, claims, now, expires,
            new SigningCredentials(settings.Key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}

public static class ClaimsExtensions
{
    public static int? EmployeeId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue("employeeId"), out var id) ? id : null;

    public static int RequireEmployeeId(this ClaimsPrincipal user) =>
        user.EmployeeId() ?? throw new AppException("This account is not linked to an employee.", StatusCodes.Status403Forbidden);
}
