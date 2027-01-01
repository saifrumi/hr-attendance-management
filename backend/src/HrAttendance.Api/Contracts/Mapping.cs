using System.Linq.Expressions;
using HrAttendance.Domain;

namespace HrAttendance.Api.Contracts;

/// <summary>Projections are expressions so EF can translate them; the compiled forms map loaded entities.</summary>
public static class Mapping
{
    public static readonly Expression<Func<RosterEntry, RosterDto>> Roster = r => new RosterDto(
        r.Id, r.EmployeeId, r.Employee!.Code, r.Employee.FullName, r.Employee.Type,
        r.ShiftId, r.Shift!.Name, r.WorkDate, r.StartAt, r.EndAt);

    public static readonly Expression<Func<AttendanceRecord, AttendanceDto>> Attendance = a => new AttendanceDto(
        a.Id, a.EmployeeId, a.Employee!.Code, a.Employee.FullName, a.Employee.Type, a.BranchId, a.Branch!.Name,
        a.WorkDate, a.CheckInAt, a.CheckOutAt, a.Status, a.LateMinutes, a.EarlyLeaveMinutes, a.WorkedMinutes,
        a.OvertimeMinutes, a.Remarks);

    public static readonly Expression<Func<LeaveRequest, LeaveDto>> Leave = l => new LeaveDto(
        l.Id, l.EmployeeId, l.Employee!.Code, l.Employee.FullName, l.FromDate, l.ToDate, l.Reason, l.Status);

    private static readonly Func<RosterEntry, RosterDto> RosterFn = Roster.Compile();
    private static readonly Func<AttendanceRecord, AttendanceDto> AttendanceFn = Attendance.Compile();
    private static readonly Func<LeaveRequest, LeaveDto> LeaveFn = Leave.Compile();

    public static RosterDto ToDto(this RosterEntry r) => RosterFn(r);
    public static AttendanceDto ToDto(this AttendanceRecord a) => AttendanceFn(a);
    public static LeaveDto ToDto(this LeaveRequest l) => LeaveFn(l);
}
