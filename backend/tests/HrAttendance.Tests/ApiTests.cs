using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using HrAttendance.Api.Contracts;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace HrAttendance.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"hr-{Guid.NewGuid():N}.db");
    public string Password { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
    public TestClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_db}");
        builder.UseSetting("Seed:AdminPassword", Password);
        builder.UseSetting("Seed:DemoPassword", Password);
        builder.UseSetting("BusinessTime:TimeZone", "UTC");
        builder.ConfigureServices(s => s.AddSingleton<TimeProvider>(Clock));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        File.Delete(_db);
    }
}

/// <summary>Starts at Sunday 2027-01-03 05:55 UTC. Tokens are validated against real time, so only business time is faked.</summary>
public sealed class TestClock : TimeProvider
{
    public DateTime Now { get; set; } = new(2027, 1, 3, 5, 55, 0, DateTimeKind.Utc);
    public override DateTimeOffset GetUtcNow() => new(Now);
}

public class ApiTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static async Task<HttpClient> SignIn(ApiFactory factory, string username)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("api/auth/login", new LoginRequest(username, factory.Password));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    private static async Task<T> Get<T>(HttpClient client, string url) => (await client.GetFromJsonAsync<T>(url, Json))!;

    [Fact]
    public async Task Generated_roster_covers_demo_branches_and_can_be_regenerated()
    {
        using var factory = new ApiFactory();
        var admin = await SignIn(factory, "admin");
        var branches = await Get<List<BranchDto>>(admin, "api/branches");

        foreach (var branch in branches.Where(b => b.OperationType != BranchOperationType.HeadOffice))
        {
            var request = new GenerateRosterRequest(branch.Id, new(2027, 1, 3), 14);
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var response = await admin.PostAsJsonAsync("api/roster/generate", request);
                response.EnsureSuccessStatusCode();
                var gaps = await response.Content.ReadFromJsonAsync<List<CoverageGap>>(Json);
                // Only the hours before the very first shift of a 24/7 branch lack a predecessor.
                Assert.All(gaps!, g => Assert.True(g.Date == request.From && g.To.Hour == 6, $"{branch.Code}: {g}"));
            }
        }
    }

    [Fact]
    public async Task Last_person_of_a_type_cannot_leave_an_open_branch_without_relief()
    {
        using var factory = new ApiFactory();
        var first = await SignIn(factory, "ex004");
        var relief = await SignIn(factory, "ex005");
        var body = new SelfAttendanceRequest(null);

        (await first.PostAsJsonAsync("api/me/check-in", body)).EnsureSuccessStatusCode();
        factory.Clock.Now = factory.Clock.Now.AddHours(8);

        var blocked = await first.PostAsJsonAsync("api/me/check-out", body);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);

        (await relief.PostAsJsonAsync("api/me/check-in", body)).EnsureSuccessStatusCode();
        var allowed = await first.PostAsJsonAsync("api/me/check-out", body);
        allowed.EnsureSuccessStatusCode();
        Assert.Equal(480, (await allowed.Content.ReadFromJsonAsync<AttendanceDto>(Json))!.WorkedMinutes);
    }

    [Fact]
    public async Task Weekly_leave_moves_the_off_day_and_rebuilds_the_roster()
    {
        using var factory = new ApiFactory();
        var admin = await SignIn(factory, "admin");
        var branches = await Get<List<BranchDto>>(admin, "api/branches");
        var branch = branches.Single(b => b.OperationType == BranchOperationType.TwentyFourSeven);
        var monday = new DateOnly(2027, 1, 4);
        (await admin.PostAsJsonAsync("api/roster/generate", new GenerateRosterRequest(branch.Id, monday, 7))).EnsureSuccessStatusCode();
        var row = (await Get<WeeklyLeaveSheet>(admin, $"api/weekly-leaves?branchId={branch.Id}&weekStart=2027-01-04")).Rows[0];
        var newDate = row.LeaveDate == monday ? monday.AddDays(1) : monday;

        var response = await admin.PutAsJsonAsync("api/weekly-leaves",
            new SaveWeeklyLeaveRequest(branch.Id, monday, [new(row.EmployeeId, newDate)]));

        response.EnsureSuccessStatusCode();
        Assert.True((await response.Content.ReadFromJsonAsync<WeeklyLeaveResult>(Json))!.RosterUpdated);
        var worked = (await Get<List<RosterDto>>(admin, $"api/roster?branchId={branch.Id}&from=2027-01-04&to=2027-01-10"))
            .Where(r => r.EmployeeId == row.EmployeeId).Select(r => r.WorkDate).ToList();
        Assert.DoesNotContain(newDate, worked);
        Assert.Contains(row.LeaveDate, worked);

        var closing = branches.First(b => b.ClosedDay is not null);
        var locked = (await Get<WeeklyLeaveSheet>(admin, $"api/weekly-leaves?branchId={closing.Id}&weekStart=2027-01-04")).Rows[0];
        var moved = locked.LeaveDate == monday ? monday.AddDays(1) : monday;
        var rejected = await admin.PutAsJsonAsync("api/weekly-leaves",
            new SaveWeeklyLeaveRequest(closing.Id, monday, [new(locked.EmployeeId, moved)]));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
    }

    [Fact]
    public async Task Employees_cannot_use_admin_endpoints_and_head_office_takes_no_labour()
    {
        using var factory = new ApiFactory();
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("api/me/today")).StatusCode);
        var employee = await SignIn(factory, "ex004");
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync("api/employees")).StatusCode);

        var admin = await SignIn(factory, "admin");
        var headOffice = (await Get<List<BranchDto>>(admin, "api/branches")).Single(b => b.OperationType == BranchOperationType.HeadOffice);
        var response = await admin.PostAsJsonAsync("api/employees",
            new EmployeeRequest(headOffice.Id, "LB999", "x", null, EmployeeType.Labour, DayOfWeek.Friday, new(2027, 1, 1)), Json);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
