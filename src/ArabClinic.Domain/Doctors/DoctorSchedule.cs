namespace ArabClinic.Domain.Doctors;

public enum ScheduleWeekPattern
{
    EveryWeek = 0,
    EvenWeeks = 1,
    OddWeeks = 2
}

public static class DoctorScheduleRules
{
    // Anchor on a fixed Monday so 7-day week parity never shifts across year boundaries.
    private static readonly DateOnly ReferenceMonday = new(2024, 1, 1);

    /// <summary>
    /// Returns whether a date falls in an even or odd clinic week.
    /// </summary>
    public static ScheduleWeekPattern GetWeekPattern(DateOnly date)
    {
        var days = date.DayNumber - ReferenceMonday.DayNumber;
        var weekIndex = days >= 0 ? days / 7 : (days - 6) / 7;
        return (weekIndex & 1) == 0 ? ScheduleWeekPattern.EvenWeeks : ScheduleWeekPattern.OddWeeks;
    }

    /// <summary>
    /// Determines whether a schedule entry applies to a given calendar date.
    /// </summary>
    public static bool AppliesTo(ScheduleWeekPattern weekPattern, DayOfWeek scheduleDay, DateOnly date) =>
        date.DayOfWeek == scheduleDay
        && (weekPattern == ScheduleWeekPattern.EveryWeek || weekPattern == GetWeekPattern(date));

    /// <summary>
    /// Determines whether two week patterns can be active on the same calendar week.
    /// </summary>
    public static bool DoWeekPatternsOverlap(ScheduleWeekPattern first, ScheduleWeekPattern second) =>
        first == ScheduleWeekPattern.EveryWeek
        || second == ScheduleWeekPattern.EveryWeek
        || first == second;

    /// <summary>
    /// Checks if any schedule intervals on the same day and overlapping week patterns intersect.
    /// </summary>
    public static bool HasOverlappingIntervals(
        IEnumerable<(DayOfWeek DayOfWeek, TimeSpan StartTime, TimeSpan EndTime, ScheduleWeekPattern WeekPattern)> entries)
    {
        foreach (var dayGroup in entries.GroupBy(item => item.DayOfWeek))
        {
            var ordered = dayGroup.OrderBy(item => item.StartTime).ToArray();
            for (var i = 0; i < ordered.Length; i++)
            {
                for (var j = i + 1; j < ordered.Length; j++)
                {
                    if (ordered[j].StartTime >= ordered[i].EndTime)
                    {
                        break;
                    }

                    if (DoWeekPatternsOverlap(ordered[i].WeekPattern, ordered[j].WeekPattern))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }
}

public class DoctorSchedule
{
    public int ScheduleId { get; set; }
    public string DoctorId { get; set; } = string.Empty;
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public ScheduleWeekPattern WeekPattern { get; set; } = ScheduleWeekPattern.EveryWeek;

    public Doctor? Doctor { get; set; }

    public bool AppliesTo(DateOnly date) =>
        DoctorScheduleRules.AppliesTo(WeekPattern, DayOfWeek, date);
}
