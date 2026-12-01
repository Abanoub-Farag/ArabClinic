using System.ComponentModel.DataAnnotations;

namespace ArabClinic.Web.Models.Doctors;

public sealed class DoctorScheduleViewModel : IValidatableObject
{
    public List<DoctorScheduleRowViewModel> Schedules { get; set; } = [];
    public List<DoctorLeaveRowViewModel> DaysOff { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var schedules = Schedules.Where(item => item.DayOfWeek.HasValue || item.StartTime.HasValue || item.EndTime.HasValue).ToArray();
        foreach (var item in schedules)
        {
            if (!item.DayOfWeek.HasValue || !item.StartTime.HasValue || !item.EndTime.HasValue || item.EndTime <= item.StartTime)
                yield return new ValidationResult("Complete each working-hours row and make the end time later than the start time.", [nameof(Schedules)]);
        }
        foreach (var group in schedules.Where(item => item.DayOfWeek.HasValue && item.StartTime.HasValue && item.EndTime.HasValue).GroupBy(item => item.DayOfWeek))
        {
            var ordered = group.OrderBy(item => item.StartTime).ToArray();
            if (ordered.Zip(ordered.Skip(1), (first, next) => first.EndTime > next.StartTime).Any(overlap => overlap))
                yield return new ValidationResult("Working-hour ranges cannot overlap on the same day.", [nameof(Schedules)]);
        }

        foreach (var item in DaysOff)
        {
            var any = item.StartDateTime.HasValue || item.EndDateTime.HasValue || !string.IsNullOrWhiteSpace(item.Reason);
            if (any && (!item.StartDateTime.HasValue || !item.EndDateTime.HasValue || item.EndDateTime <= item.StartDateTime))
                yield return new ValidationResult("Each leave entry needs a valid start and end date.", [nameof(DaysOff)]);
        }
    }
}

public sealed class DoctorScheduleRowViewModel
{
    public DayOfWeek? DayOfWeek { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
}

public sealed class DoctorLeaveRowViewModel
{
    public DateTime? StartDateTime { get; set; }
    public DateTime? EndDateTime { get; set; }
    [StringLength(500)] public string? Reason { get; set; }
}