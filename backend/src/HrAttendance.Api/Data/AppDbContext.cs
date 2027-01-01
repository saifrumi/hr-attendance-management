using HrAttendance.Domain;
using Microsoft.EntityFrameworkCore;

namespace HrAttendance.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<RosterEntry> RosterEntries => Set<RosterEntry>();
    public DbSet<AttendanceRecord> Attendance => Set<AttendanceRecord>();
    public DbSet<LeaveRequest> Leaves => Set<LeaveRequest>();
    public DbSet<EmployeeWeeklyLeave> EmployeeWeeklyLeaves => Set<EmployeeWeeklyLeave>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<EmployeeWeeklyLeave>().HasIndex(x => new { x.EmployeeId, x.WeekStart }).IsUnique();
        b.Entity<Company>().Property(x => x.Name).HasMaxLength(150);
        b.Entity<Zone>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(100);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<Branch>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Address).HasMaxLength(250);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<Employee>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.FullName).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<UserAccount>(e =>
        {
            e.ToTable("Users");
            e.Property(x => x.Username).HasMaxLength(50);
            e.Property(x => x.PasswordHash).HasMaxLength(200);
            e.HasIndex(x => x.Username).IsUnique();
            e.HasIndex(x => x.EmployeeId).IsUnique();
        });
        b.Entity<Shift>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(50);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasData(DefaultShifts.All);
        });
        b.Entity<RosterEntry>().HasIndex(x => new { x.EmployeeId, x.WorkDate }).IsUnique();
        b.Entity<RosterEntry>().HasIndex(x => new { x.BranchId, x.WorkDate });
        b.Entity<AttendanceRecord>(e =>
        {
            e.ToTable("AttendanceRecords");
            e.Property(x => x.Remarks).HasMaxLength(500);
            e.HasIndex(x => new { x.EmployeeId, x.WorkDate }).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.WorkDate });
        });
        b.Entity<LeaveRequest>(e =>
        {
            e.ToTable("LeaveRequests");
            e.Property(x => x.Reason).HasMaxLength(500);
        });

        // SQL Server rejects multiple cascade paths, and HR history must not disappear implicitly.
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
