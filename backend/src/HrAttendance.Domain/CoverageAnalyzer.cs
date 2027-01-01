namespace HrAttendance.Domain;

public record CoverageGap(DateOnly Date, EmployeeType EmployeeType, DateTime From, DateTime To);

public record DutyInterval(EmployeeType EmployeeType, DateTime Start, DateTime End);

public static class CoverageAnalyzer
{
    /// <summary>
    /// Periods within opening hours with no executive or no labour on duty.
    /// Intervals from the previous day must be included so overnight shifts count.
    /// </summary>
    public static List<CoverageGap> FindGaps(Branch branch, DateOnly from, DateOnly to, IReadOnlyCollection<DutyInterval> duties)
    {
        var gaps = new List<CoverageGap>();
        if (!WorkPolicy.RequiresCoverage(branch.OperationType)) return gaps;

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (!WorkPolicy.IsOpenOn(branch, date)) continue;
            var (open, close) = WorkPolicy.OpenWindow(branch.OperationType, date);
            foreach (var type in Enum.GetValues<EmployeeType>())
            {
                var cursor = open;
                foreach (var d in duties.Where(d => d.EmployeeType == type && d.End > open && d.Start < close).OrderBy(d => d.Start))
                {
                    if (d.Start > cursor) gaps.Add(new(date, type, cursor, d.Start));
                    if (d.End > cursor) cursor = d.End;
                }
                if (cursor < close) gaps.Add(new(date, type, cursor, close));
            }
        }
        return gaps;
    }
}
