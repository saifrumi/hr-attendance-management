namespace HrAttendance.Domain;

public static class AttendanceCalculator
{
    /// <summary>Recomputes the derived fields of a record. Unscheduled work has no lateness.</summary>
    public static void Apply(AttendanceRecord record, RosterEntry? roster, EmployeeType type)
    {
        var late = roster is null ? 0 : Minutes(record.CheckInAt - roster.StartAt);
        record.LateMinutes = late > WorkPolicy.LateGraceMinutes ? late : 0;
        record.Status = record.LateMinutes > 0 ? AttendanceStatus.Late : AttendanceStatus.Present;
        record.WorkedMinutes = record.EarlyLeaveMinutes = record.OvertimeMinutes = 0;

        if (record.CheckOutAt is not { } checkOut) return;

        var standard = WorkPolicy.DailyHours(type) * 60;
        record.WorkedMinutes = Math.Max(0, Minutes(checkOut - record.CheckInAt));
        record.OvertimeMinutes = Math.Max(0, record.WorkedMinutes - standard);
        record.EarlyLeaveMinutes = roster is null ? 0 : Math.Max(0, Minutes(roster.EndAt - checkOut));
        if (record.WorkedMinutes < standard / 2) record.Status = AttendanceStatus.HalfDay;
    }

    private static int Minutes(TimeSpan span) => (int)span.TotalMinutes;
}
