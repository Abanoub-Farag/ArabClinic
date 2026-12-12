using ArabClinic.Domain.Doctors;

namespace ArabClinic.Application.Doctors;

public sealed record DoctorDto(
    string DoctorId,
    string FullName,
    string Email,
    string? PhoneNumber,
    int SpecializationId,
    string SpecializationName,
    decimal ConsultationFee,
    string Location,
    bool IsApproved,
    int SlotDurationMinutes,
    string? ImagePath,
    IReadOnlyList<DoctorScheduleDto> Schedules,
    IReadOnlyList<DoctorDayOffDto> DaysOff);

public sealed record DoctorScheduleDto(
    int ScheduleId,
    DayOfWeek DayOfWeek,
    TimeSpan StartTime,
    TimeSpan EndTime,
    ScheduleWeekPattern WeekPattern = ScheduleWeekPattern.EveryWeek);

public sealed record DoctorDayOffDto(
    int DayOffId,
    DateTime StartDateTime,
    DateTime EndDateTime,
    string? Reason);

public sealed record DoctorSearchRequest(string? Search, int? SpecializationId, string? Location,
    DateOnly? AvailableDate, string Sort, int Page, int PageSize);

public sealed record DoctorSearchResult(IReadOnlyList<DoctorDto> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

public interface IDoctorImageStorage
{
    Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default);
    Task DeleteAsync(string? imagePath, CancellationToken cancellationToken = default);
}

public interface IDoctorService
{
    Task<IReadOnlyList<DoctorDto>> GetAllAsync(int? specializationId = null, CancellationToken cancellationToken = default);
    Task<DoctorDto?> GetByIdAsync(string doctorId, CancellationToken cancellationToken = default);
    Task<DoctorSearchResult> SearchAsync(DoctorSearchRequest request, CancellationToken cancellationToken = default);
}