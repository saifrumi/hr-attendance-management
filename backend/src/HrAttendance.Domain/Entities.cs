namespace HrAttendance.Domain;

public class Company
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Zone> Zones { get; set; } = [];
}

public class Zone
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public List<Branch> Branches { get; set; } = [];
}

public class Branch
{
    public int Id { get; set; }
    /// <summary>Null only for the head office.</summary>
    public int? ZoneId { get; set; }
    public Zone? Zone { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string? Address { get; set; }
    public BranchOperationType OperationType { get; set; }
    /// <summary>Null for 24/7 branches.</summary>
    public DayOfWeek? ClosedDay { get; set; }
    public List<Employee> Employees { get; set; } = [];
}

public class Employee
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public Branch? Branch { get; set; }
    public required string Code { get; set; }
    public required string FullName { get; set; }
    public string? Phone { get; set; }
    public EmployeeType Type { get; set; }
    public DayOfWeek WeeklyOffDay { get; set; }
    public DateOnly JoinDate { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UserAccount
{
    public int Id { get; set; }
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public required string Username { get; set; }
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
}

public class Shift
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public BranchOperationType OperationType { get; set; }
    public EmployeeType EmployeeType { get; set; }
    public TimeOnly StartTime { get; set; }
    public int DurationHours { get; set; }

    public DateTime StartOn(DateOnly date) => date.ToDateTime(StartTime);
    public DateTime EndOn(DateOnly date) => StartOn(date).AddHours(DurationHours);
}

public class RosterEntry
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int BranchId { get; set; }
    public Branch? Branch { get; set; }
    public int ShiftId { get; set; }
    public Shift? Shift { get; set; }
    public DateOnly WorkDate { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
}

/// <summary>Times are stored as business-local time (see BusinessTime:TimeZone).</summary>
public class AttendanceRecord
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int BranchId { get; set; }
    public Branch? Branch { get; set; }
    public int? RosterEntryId { get; set; }
    public RosterEntry? RosterEntry { get; set; }
    public DateOnly WorkDate { get; set; }
    public DateTime CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
    public AttendanceStatus Status { get; set; }
    public int LateMinutes { get; set; }
    public int EarlyLeaveMinutes { get; set; }
    public int WorkedMinutes { get; set; }
    public int OvertimeMinutes { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>The weekly off HR picked for one week; without it the employee's default day applies.</summary>
public class EmployeeWeeklyLeave
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    /// <summary>Always a Monday.</summary>
    public DateOnly WeekStart { get; set; }
    public DateOnly LeaveDate { get; set; }
}

public class LeaveRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public required string Reason { get; set; }
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
}
