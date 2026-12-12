using ArabClinic.Domain.Doctors;

namespace ArabClinic.Application.Accounts;

public sealed record AccountProfile(
    string FullName,
    string Email,
    string? PhoneNumber,
    bool EmailConfirmed,
    IReadOnlyList<string> Roles,
    PatientProfile? Patient = null,
    DoctorProfile? Doctor = null);

public sealed record PatientProfile(
    DateOnly DateOfBirth,
    string Gender,
    string? Address,
    string? Allergies,
    string? MedicalHistory);

public sealed record DoctorProfile(
    int SpecializationId,
    string SpecializationName,
    decimal ConsultationFee,
    bool IsApproved,
    string Location,
    int SlotDurationMinutes,
    string? ImagePath,
    IReadOnlyList<DoctorScheduleProfile> Schedules,
    IReadOnlyList<DoctorDayOffProfile> DaysOff);

public sealed record DoctorScheduleProfile(
    DayOfWeek DayOfWeek,
    TimeSpan StartTime,
    TimeSpan EndTime,
    ScheduleWeekPattern WeekPattern = ScheduleWeekPattern.EveryWeek);

public sealed record DoctorDayOffProfile(
    DateTime StartDateTime,
    DateTime EndDateTime,
    string? Reason);

public sealed record UpdateAccountProfileRequest(
    string FullName,
    string Email,
    string? PhoneNumber,
    PatientProfileUpdate? Patient,
    DoctorProfileUpdate? Doctor);

public sealed record PatientProfileUpdate(
    DateOnly DateOfBirth,
    string Gender,
    string? Address,
    string? Allergies,
    string? MedicalHistory);

public sealed record DoctorProfileUpdate(
    int SpecializationId,
    decimal ConsultationFee,
    string Location,
    int SlotDurationMinutes,
    IReadOnlyList<DoctorScheduleUpdate> Schedules,
    IReadOnlyList<DoctorDayOffUpdate> DaysOff);

public sealed record DoctorScheduleUpdate(
    DayOfWeek DayOfWeek,
    TimeSpan StartTime,
    TimeSpan EndTime,
    ScheduleWeekPattern WeekPattern = ScheduleWeekPattern.EveryWeek);

public sealed record DoctorDayOffUpdate(
    DateTime StartDateTime,
    DateTime EndDateTime,
    string? Reason);