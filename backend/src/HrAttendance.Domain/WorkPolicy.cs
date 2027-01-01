namespace HrAttendance.Domain;

public static class WorkPolicy
{
    public const int WorkingDaysPerWeek = 6;
    public const int LateGraceMinutes = 10;
    public const int MinimumRestHours = 8;
    public const int EarlyCheckInHours = 2;
    /// <summary>An attendance record left open longer than this is treated as a missed check-out.</summary>
    public const int MaxOpenRecordHours = 18;

    public static int DailyHours(EmployeeType type) => type == EmployeeType.Executive ? 8 : 12;

    public static bool RequiresCoverage(BranchOperationType type) => type != BranchOperationType.HeadOffice;

    public static bool IsOpenOn(Branch branch, DateOnly date) => branch.ClosedDay != date.DayOfWeek;

    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-DaysFromMonday(date.DayOfWeek));

    /// <summary>The single weekly off in a week. A branch's closing day always wins.</summary>
    public static DateOnly OffDate(Employee employee, DateOnly weekStart, DayOfWeek? closedDay,
        IEnumerable<EmployeeWeeklyLeave> weeklyLeaves)
    {
        var defined = closedDay is null
            ? weeklyLeaves.FirstOrDefault(l => l.EmployeeId == employee.Id && l.WeekStart == weekStart)
            : null;
        return defined?.LeaveDate ?? weekStart.AddDays(DaysFromMonday(closedDay ?? employee.WeeklyOffDay));
    }

    private static int DaysFromMonday(DayOfWeek day) => ((int)day + 6) % 7;

    public static (DateTime Start, DateTime End) OpenWindow(BranchOperationType type, DateOnly date) => type switch
    {
        BranchOperationType.TwentyFourSeven => (At(date, 0), At(date.AddDays(1), 0)),
        BranchOperationType.Daytime => (At(date, 8), At(date, 23)),
        _ => (At(date, 9), At(date, 17))
    };

    public static bool IsOpenAt(Branch branch, DateTime at)
    {
        var date = DateOnly.FromDateTime(at);
        var (start, end) = OpenWindow(branch.OperationType, date);
        return IsOpenOn(branch, date) && at >= start && at < end;
    }

    /// <summary>Smallest headcount of a type that can cover every shift with one weekly off each.</summary>
    public static int MinimumHeadcount(BranchOperationType type, EmployeeType employeeType, IEnumerable<Shift> shifts)
    {
        if (!RequiresCoverage(type)) return 0;
        var openDays = type == BranchOperationType.TwentyFourSeven ? 7 : 6;
        var shiftsPerDay = shifts.Count(s => s.OperationType == type && s.EmployeeType == employeeType);
        return (int)Math.Ceiling(shiftsPerDay * openDays / (double)WorkingDaysPerWeek);
    }

    private static DateTime At(DateOnly date, int hour) => date.ToDateTime(new TimeOnly(hour, 0));
}

public static class DefaultShifts
{
    public static IReadOnlyList<Shift> All { get; } =
    [
        Create(1, "Morning", BranchOperationType.TwentyFourSeven, EmployeeType.Executive, 6),
        Create(2, "Evening", BranchOperationType.TwentyFourSeven, EmployeeType.Executive, 14),
        Create(3, "Night", BranchOperationType.TwentyFourSeven, EmployeeType.Executive, 22),
        Create(4, "Day 12h", BranchOperationType.TwentyFourSeven, EmployeeType.Labour, 6),
        Create(5, "Night 12h", BranchOperationType.TwentyFourSeven, EmployeeType.Labour, 18),
        Create(6, "Opening", BranchOperationType.Daytime, EmployeeType.Executive, 8),
        Create(7, "Closing", BranchOperationType.Daytime, EmployeeType.Executive, 15),
        Create(8, "Opening 12h", BranchOperationType.Daytime, EmployeeType.Labour, 8),
        Create(9, "Closing 12h", BranchOperationType.Daytime, EmployeeType.Labour, 11),
        Create(10, "General", BranchOperationType.HeadOffice, EmployeeType.Executive, 9),
    ];

    private static Shift Create(int id, string name, BranchOperationType op, EmployeeType type, int startHour) => new()
    {
        Id = id,
        Name = name,
        OperationType = op,
        EmployeeType = type,
        StartTime = new TimeOnly(startHour, 0),
        DurationHours = WorkPolicy.DailyHours(type)
    };
}
