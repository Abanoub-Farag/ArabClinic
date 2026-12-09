using ArabClinic.Domain.Doctors;

namespace ArabClinic.Application.Doctors;

public sealed record DoctorScheduleManagement(
    IReadOnlyList<DoctorScheduleEntry> Schedules,
    IReadOnlyList<DoctorLeaveEntry> DaysOff);

public sealed record DoctorScheduleEntry(
    DayOfWeek DayOfWeek,
    TimeSpan StartTime,
    TimeSpan EndTime,
    ScheduleWeekPattern WeekPattern = ScheduleWeekPattern.EveryWeek);

public sealed record DoctorLeaveEntry(DateTime StartDateTime, DateTime EndDateTime, string? Reason);

public interface IDoctorScheduleService
{
    Task<DoctorScheduleManagement?> GetAsync(string doctorId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(string doctorId, DoctorScheduleManagement schedule, CancellationToken cancellationToken = default);
}