using HrAttendance.Domain;

namespace HrAttendance.Tests;

public class PolicyTests
{
    // A Sunday.
    private static readonly DateOnly Start = new(2027, 1, 3);

    private static Branch Branch(BranchOperationType type, DayOfWeek? closed = null) =>
        new() { Id = 1, Code = "B", Name = "B", OperationType = type, ClosedDay = closed };

    private static List<Employee> Staff(Branch branch, int executives, int labours)
    {
        var id = 0;
        Employee Make(EmployeeType type, int index) => new()
        {
            Id = ++id,
            Code = $"E{id}",
            FullName = "x",
            Type = type,
            WeeklyOffDay = branch.ClosedDay ?? (DayOfWeek)((index + (type == EmployeeType.Labour ? 4 : 0)) % 7)
        };
        return Enumerable.Range(0, executives).Select(i => Make(EmployeeType.Executive, i))
            .Concat(Enumerable.Range(0, labours).Select(i => Make(EmployeeType.Labour, i))).ToList();
    }

    [Theory]
    [InlineData(BranchOperationType.TwentyFourSeven, null, 4, 3)]
    [InlineData(BranchOperationType.Daytime, DayOfWeek.Friday, 2, 2)]
    public void Minimum_staff_covers_every_open_hour_within_the_work_rules(
        BranchOperationType type, DayOfWeek? closed, int executives, int labours)
    {
        var branch = Branch(type, closed);
        Assert.Equal(executives, WorkPolicy.MinimumHeadcount(type, EmployeeType.Executive, DefaultShifts.All));
        Assert.Equal(labours, WorkPolicy.MinimumHeadcount(type, EmployeeType.Labour, DefaultShifts.All));
        var staff = Staff(branch, executives, labours);

        var roster = RosterGenerator.Generate(new(branch, DefaultShifts.All, staff, Start, 28, [], []));

        var duties = roster.Select(r => new DutyInterval(staff.Single(e => e.Id == r.EmployeeId).Type, r.StartAt, r.EndAt)).ToList();
        // The first day of a 24/7 branch would also be covered by the previous night's shift.
        Assert.Empty(CoverageAnalyzer.FindGaps(branch, Start.AddDays(1), Start.AddDays(27), duties));
        foreach (var employee in staff)
        {
            var own = roster.Where(r => r.EmployeeId == employee.Id).OrderBy(r => r.StartAt).ToList();
            Assert.DoesNotContain(own, r => r.WorkDate.DayOfWeek == employee.WeeklyOffDay);
            Assert.All(own.Zip(own.Skip(1)), p =>
                Assert.True((p.Second.StartAt - p.First.EndAt).TotalHours >= WorkPolicy.MinimumRestHours));
        }
    }

    [Fact]
    public void Leave_is_respected_and_the_resulting_gap_is_reported()
    {
        var branch = Branch(BranchOperationType.Daytime, DayOfWeek.Friday);
        var staff = Staff(branch, 2, 2);
        var leave = new LeaveRequest { EmployeeId = 3, FromDate = Start, ToDate = Start, Reason = "sick" };

        var roster = RosterGenerator.Generate(new(branch, DefaultShifts.All, staff, Start, 1, [leave], []));
        var duties = roster.Select(r => new DutyInterval(staff.Single(e => e.Id == r.EmployeeId).Type, r.StartAt, r.EndAt)).ToList();

        Assert.DoesNotContain(roster, r => r.EmployeeId == 3);
        var gap = Assert.Single(CoverageAnalyzer.FindGaps(branch, Start, Start, duties));
        Assert.Equal(EmployeeType.Labour, gap.EmployeeType);
    }

    [Theory]
    [InlineData(EmployeeType.Executive, 10, 0, 8, 0, 0, AttendanceStatus.Present)]
    [InlineData(EmployeeType.Executive, 11, 11, 9, 60, 0, AttendanceStatus.Late)]
    [InlineData(EmployeeType.Labour, 0, 0, 13, 0, 60, AttendanceStatus.Present)]
    [InlineData(EmployeeType.Labour, 0, 0, 5, 0, 0, AttendanceStatus.HalfDay)]
    public void Attendance_is_measured_against_the_daily_hours_of_the_employee_type(
        EmployeeType type, int minutesIn, int lateMinutes, int hours, int earlyLeave, int overtime, AttendanceStatus status)
    {
        var start = new DateTime(2027, 1, 3, 8, 0, 0);
        var roster = new RosterEntry { StartAt = start, EndAt = start.AddHours(WorkPolicy.DailyHours(type)) };
        var checkIn = start.AddMinutes(minutesIn);
        // The late case leaves an hour early; the half day leaves far earlier.
        var checkOut = status == AttendanceStatus.Late ? roster.EndAt.AddHours(-1) : checkIn.AddHours(hours);
        var record = new AttendanceRecord { CheckInAt = checkIn, CheckOutAt = checkOut };

        AttendanceCalculator.Apply(record, roster, type);

        Assert.Equal(status, record.Status);
        Assert.Equal(lateMinutes, record.LateMinutes);
        Assert.Equal(overtime, record.OvertimeMinutes);
        if (status != AttendanceStatus.HalfDay) Assert.Equal(earlyLeave, record.EarlyLeaveMinutes);
    }
}
