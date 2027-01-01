using System.Security.Cryptography;
using HrAttendance.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, IHostEnvironment env, ILogger logger)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var hasher = services.GetRequiredService<IPasswordHasher<UserAccount>>();

        // Migrations target SQL Server; SQLite is for local development and tests.
        if (db.Database.IsSqlServer()) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync();

        if (!await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
        {
            var password = config["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(password))
            {
                if (!env.IsDevelopment())
                    throw new InvalidOperationException("Seed:AdminPassword must be configured to create the first admin.");
                password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(12));
                logger.LogWarning("Generated development password for user 'admin': {Password}", password);
            }
            db.Users.Add(Account(hasher, "admin", password, UserRole.Admin, null));
            await db.SaveChangesAsync();
        }

        if (config.GetValue<bool>("Seed:DemoData") && !await db.Zones.AnyAsync())
            await SeedDemoAsync(db, hasher, config["Seed:DemoPassword"]);
    }

    private static UserAccount Account(IPasswordHasher<UserAccount> hasher, string username, string password, UserRole role, Employee? employee)
    {
        var user = new UserAccount { Username = username, Role = role, Employee = employee };
        user.PasswordHash = hasher.HashPassword(user, password);
        return user;
    }

    private static async Task SeedDemoAsync(AppDbContext db, IPasswordHasher<UserAccount> hasher, string? demoPassword)
    {
        var company = new Company { Name = "Demo Company Ltd." };
        var north = new Zone { Company = company, Code = "NZ", Name = "North Zone" };
        var south = new Zone { Company = company, Code = "SZ", Name = "South Zone" };
        db.AddRange(company, north, south);

        var number = 0;
        void Staff(Branch branch, EmployeeType type, params DayOfWeek[] offDays)
        {
            foreach (var off in offDays)
            {
                var code = $"{(type == EmployeeType.Executive ? "EX" : "LB")}{++number:000}";
                var employee = new Employee
                {
                    Branch = branch,
                    Code = code,
                    FullName = $"Demo {type} {number}",
                    Type = type,
                    WeeklyOffDay = off,
                    JoinDate = new DateOnly(2025, 1, 1)
                };
                db.Add(employee);
                if (!string.IsNullOrWhiteSpace(demoPassword))
                    db.Add(Account(hasher, code.ToLowerInvariant(), demoPassword, UserRole.Employee, employee));
            }
        }

        var headOffice = new Branch { Code = "HO", Name = "Head Office", OperationType = BranchOperationType.HeadOffice, ClosedDay = DayOfWeek.Friday };
        Staff(headOffice, EmployeeType.Executive, DayOfWeek.Friday, DayOfWeek.Friday, DayOfWeek.Friday);

        var allDay = new Branch { Zone = north, Code = "NZ-01", Name = "Central 24/7", OperationType = BranchOperationType.TwentyFourSeven };
        Staff(allDay, EmployeeType.Executive, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday, DayOfWeek.Monday);
        Staff(allDay, EmployeeType.Labour, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday);

        var market = new Branch { Zone = north, Code = "NZ-02", Name = "Market Road", OperationType = BranchOperationType.Daytime, ClosedDay = DayOfWeek.Friday };
        Staff(market, EmployeeType.Executive, DayOfWeek.Friday, DayOfWeek.Friday);
        Staff(market, EmployeeType.Labour, DayOfWeek.Friday, DayOfWeek.Friday);

        var harbour = new Branch { Zone = south, Code = "SZ-01", Name = "Harbour View", OperationType = BranchOperationType.Daytime, ClosedDay = DayOfWeek.Sunday };
        Staff(harbour, EmployeeType.Executive, DayOfWeek.Sunday, DayOfWeek.Sunday);
        Staff(harbour, EmployeeType.Labour, DayOfWeek.Sunday, DayOfWeek.Sunday);

        db.AddRange(headOffice, allDay, market, harbour);
        await db.SaveChangesAsync();
    }
}
