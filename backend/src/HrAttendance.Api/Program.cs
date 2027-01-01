using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using HrAttendance.Api.Data;
using HrAttendance.Api.Services;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var settings = sp.GetRequiredService<IConfiguration>();
    var connection = settings.GetConnectionString("Default")
        ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");
    if (string.Equals(settings["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase))
        options.UseSqlite(connection);
    else
        options.UseSqlServer(connection);
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<BusinessClock>();
builder.Services.AddSingleton<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddSingleton(sp =>
{
    var key = sp.GetRequiredService<IConfiguration>()["Jwt:Key"];
    if (string.IsNullOrEmpty(key))
    {
        if (!sp.GetRequiredService<IHostEnvironment>().IsDevelopment())
            throw new InvalidOperationException("Jwt:Key (at least 32 characters) must be configured.");
        key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    }
    if (key.Length < 32) throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");
    return new JwtSettings(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)));
});
builder.Services.AddSingleton<TokenService>();
builder.Services.AddScoped<AttendanceService>();
builder.Services.AddScoped<RosterService>();
builder.Services.AddScoped<WeeklyLeaveService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<JwtSettings>((options, jwt) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = JwtSettings.Issuer,
            ValidAudience = JwtSettings.Issuer,
            IssuerSigningKey = jwt.Key,
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        // Deactivating an employee must take effect before their token expires.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                if (context.Principal!.EmployeeId() is not { } id) return;
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                if (!await db.Employees.AnyAsync(e => e.Id == id && e.IsActive)) context.Fail("Inactive employee.");
            }
        };
    });
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    o.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
// Serves the built Angular app when it is published into wwwroot.
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html").AllowAnonymous();

using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration, app.Environment, app.Logger);
}

app.Run();

public partial class Program;
