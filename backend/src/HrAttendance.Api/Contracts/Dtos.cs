using System.ComponentModel.DataAnnotations;
using HrAttendance.Domain;

namespace HrAttendance.Api.Contracts;

public record LoginRequest([Required] string Username, [Required] string Password);
public record LoginResponse(string Token, DateTime ExpiresUtc, string Username, UserRole Role, int? EmployeeId);

public record ZoneRequest([Required, StringLength(20)] string Code, [Required, StringLength(100)] string Name);
public record ZoneDto(int Id, string Code, string Name, int BranchCount);

public record BranchRequest(
    int? ZoneId,
    [Required, StringLength(20)] string Code,
    [Required, StringLength(100)] string Name,
    [StringLength(250)] string? Address,
    [EnumDataType(typeof(BranchOperationType))] BranchOperationType OperationType,
    [EnumDataType(typeof(DayOfWeek))] DayOfWeek? ClosedDay);

public record BranchDto(int Id, int? ZoneId, string? ZoneName, string Code, string Name, string? Address,
    BranchOperationType OperationType, DayOfWeek? ClosedDay,
    int Executives, int Labours, int RequiredExecutives, int RequiredLabours);

/// <param name="Password">When set, creates or resets the employee's login. The username is the employee code.</param>
public record EmployeeRequest(
    int BranchId,
    [Required, StringLength(20)] string Code,
    [Required, StringLength(150)] string FullName,
    [StringLength(30)] string? Phone,
    [EnumDataType(typeof(EmployeeType))] EmployeeType Type,
    [EnumDataType(typeof(DayOfWeek))] DayOfWeek WeeklyOffDay,
    DateOnly JoinDate,
    bool IsActive = true,
    [StringLength(100, MinimumLength = 8)] string? Password = null);

public record EmployeeDto(int Id, int BranchId, string BranchName, string Code, string FullName, string? Phone,
    EmployeeType Type, DayOfWeek WeeklyOffDay, DateOnly JoinDate, bool IsActive, int DailyHours);

public record ShiftDto(int Id, string Name, BranchOperationType OperationType, EmployeeType EmployeeType,
    TimeOnly StartTime, int DurationHours);

public record GenerateRosterRequest(int BranchId, DateOnly From, [Range(1, 31)] int Days = 7);
public record AddRosterRequest(int EmployeeId, int ShiftId, DateOnly WorkDate);
public record RosterDto(int Id, int EmployeeId, string EmployeeCode, string EmployeeName, EmployeeType EmployeeType,
    int ShiftId, string ShiftName, DateOnly WorkDate, DateTime StartAt, DateTime EndAt);

public record WeeklyLeaveRow(int EmployeeId, string EmployeeCode, string EmployeeName, EmployeeType EmployeeType,
    DateOnly LeaveDate, bool IsDefined, bool IsLocked, List<DateOnly> AttendedDates, List<DateOnly> ApprovedLeaveDates);
public record WeeklyLeaveSheet(DateOnly WeekStart, DateOnly Today, List<WeeklyLeaveRow> Rows);
public record WeeklyLeaveItem(int EmployeeId, DateOnly LeaveDate);
public record SaveWeeklyLeaveRequest(int BranchId, DateOnly WeekStart, [Required, MinLength(1)] List<WeeklyLeaveItem> Items);
public record WeeklyLeaveResult(bool RosterUpdated, List<CoverageGap> Gaps);

public record SelfAttendanceRequest([StringLength(500)] string? Remarks);
public record ManualAttendanceRequest(DateTime? At, [Required, StringLength(500)] string Remarks, bool OverrideCoverage = false);
public record CorrectAttendanceRequest(DateTime CheckInAt, DateTime? CheckOutAt, [Required, StringLength(500)] string Remarks);
public record AttendanceDto(int Id, int EmployeeId, string EmployeeCode, string EmployeeName, EmployeeType EmployeeType,
    int BranchId, string BranchName, DateOnly WorkDate, DateTime CheckInAt, DateTime? CheckOutAt, AttendanceStatus Status,
    int LateMinutes, int EarlyLeaveMinutes, int WorkedMinutes, int OvertimeMinutes, string? Remarks);

public record TodayDto(DateTime Now, RosterDto? Shift, AttendanceDto? OpenRecord);

public record LeaveCreateRequest(int? EmployeeId, DateOnly FromDate, DateOnly ToDate, [Required, StringLength(500)] string Reason);
public record LeaveDto(int Id, int EmployeeId, string EmployeeCode, string EmployeeName, DateOnly FromDate, DateOnly ToDate,
    string Reason, LeaveStatus Status);

public record PresenceDto(int BranchId, string ZoneName, string BranchName, BranchOperationType OperationType,
    bool IsOpen, int ExecutivesPresent, int LaboursPresent, string Status);

public record MonthlyReportRow(int EmployeeId, string EmployeeCode, string EmployeeName, EmployeeType EmployeeType,
    string BranchName, int PresentDays, int LateDays, int HalfDays, int AbsentDays, int LeaveDays,
    int MissingCheckOuts, double WorkedHours, double OvertimeHours);
