namespace HrAttendance.Domain;

public record RosterRequest(
    Branch Branch,
    IReadOnlyList<Shift> Shifts,
    IReadOnlyList<Employee> Employees,
    DateOnly From,
    int Days,
    IReadOnlyList<LeaveRequest> ApprovedLeaves,
    /// <summary>Existing entries around the period, used for rest-time and double-booking checks.</summary>
    IReadOnlyList<RosterEntry> FixedEntries,
    IReadOnlyList<EmployeeWeeklyLeave>? WeeklyLeaves = null);

/// <summary>
/// Builds a roster in two passes: a backtracking search that puts one executive and one labour on every shift,
/// then assigns everyone else who is due to work that day.
/// </summary>
public static class RosterGenerator
{
    private const int SearchLimit = 20_000;

    public static List<RosterEntry> Generate(RosterRequest request)
    {
        var dates = Enumerable.Range(0, request.Days).Select(request.From.AddDays)
            .Where(d => WorkPolicy.IsOpenOn(request.Branch, d)).ToList();
        var result = new List<RosterEntry>();

        foreach (var type in Enum.GetValues<EmployeeType>())
        {
            var shifts = request.Shifts
                .Where(s => s.OperationType == request.Branch.OperationType && s.EmployeeType == type)
                .OrderBy(s => s.StartTime).ToList();
            var employees = request.Employees.Where(e => e.Type == type && e.IsActive).OrderBy(e => e.Id).ToList();
            if (shifts.Count == 0 || employees.Count == 0) continue;

            var booked = request.FixedEntries.ToList();
            if (WorkPolicy.RequiresCoverage(request.Branch.OperationType))
                booked.AddRange(Cover(request, dates, shifts, employees, booked));
            Fill(request, dates, shifts, employees, booked);
            result.AddRange(booked.Skip(request.FixedEntries.Count));
        }

        return result.OrderBy(r => r.StartAt).ThenBy(r => r.EmployeeId).ToList();
    }

    private static List<RosterEntry> Cover(RosterRequest request, List<DateOnly> dates, List<Shift> shifts,
        List<Employee> employees, List<RosterEntry> booked)
    {
        var slots = dates.SelectMany(d => shifts.Select(s => (Date: d, Shift: s)))
            // A slot already held by a fixed entry (e.g. one with attendance) needs no one else.
            .Where(slot => !booked.Any(b => b.WorkDate == slot.Date && b.ShiftId == slot.Shift.Id
                && employees.Any(e => e.Id == b.EmployeeId)))
            .ToList();
        var current = new List<RosterEntry>();
        var best = new List<RosterEntry>();
        var bestUnfilled = int.MaxValue;
        var nodes = 0;

        void Search(int index, int unfilled)
        {
            if (bestUnfilled == 0 || unfilled >= bestUnfilled || ++nodes > SearchLimit) return;
            if (index == slots.Count)
            {
                bestUnfilled = unfilled;
                best = [.. current];
                return;
            }

            var (date, shift) = slots[index];
            var all = booked.Concat(current).ToList();
            var candidates = employees
                .Where(e => CanWork(request, e, date, shift, all))
                // Prefer keeping people on the same shift, then balance the load.
                .OrderByDescending(e => all.Where(r => r.EmployeeId == e.Id).MaxBy(r => r.StartAt)?.ShiftId == shift.Id)
                .ThenBy(e => all.Count(r => r.EmployeeId == e.Id))
                .ToList();

            foreach (var employee in candidates)
            {
                current.Add(Entry(request.Branch, employee, shift, date));
                Search(index + 1, unfilled);
                current.RemoveAt(current.Count - 1);
            }
            if (candidates.Count == 0) Search(index + 1, unfilled + 1);
        }

        Search(0, 0);
        // Anything the search could not place is still considered by Fill, and reported as a coverage gap otherwise.
        return best;
    }

    private static void Fill(RosterRequest request, List<DateOnly> dates, List<Shift> shifts,
        List<Employee> employees, List<RosterEntry> booked)
    {
        foreach (var date in dates)
        {
            foreach (var employee in employees)
            {
                var shift = shifts
                    .Where(s => CanWork(request, employee, date, s, booked))
                    .OrderBy(s => booked.Count(r => r.WorkDate == date && r.ShiftId == s.Id))
                    .FirstOrDefault();
                if (shift is not null) booked.Add(Entry(request.Branch, employee, shift, date));
            }
        }
    }

    /// <summary>Weekly off, join date, leave, one shift per day and minimum rest.</summary>
    public static bool CanWork(RosterRequest request, Employee employee, DateOnly date, Shift shift, IReadOnlyList<RosterEntry> booked)
    {
        var offDate = WorkPolicy.OffDate(employee, WorkPolicy.WeekStart(date), request.Branch.ClosedDay,
            request.WeeklyLeaves ?? []);
        if (date == offDate || date < employee.JoinDate) return false;
        if (request.ApprovedLeaves.Any(l => l.EmployeeId == employee.Id && l.FromDate <= date && l.ToDate >= date))
            return false;

        var start = shift.StartOn(date);
        var end = shift.EndOn(date);
        return booked.Where(r => r.EmployeeId == employee.Id).All(r =>
            r.WorkDate != date
            && (start >= r.EndAt.AddHours(WorkPolicy.MinimumRestHours)
                || end.AddHours(WorkPolicy.MinimumRestHours) <= r.StartAt));
    }

    private static RosterEntry Entry(Branch branch, Employee employee, Shift shift, DateOnly date) => new()
    {
        EmployeeId = employee.Id,
        BranchId = branch.Id,
        ShiftId = shift.Id,
        WorkDate = date,
        StartAt = shift.StartOn(date),
        EndAt = shift.EndOn(date)
    };
}
