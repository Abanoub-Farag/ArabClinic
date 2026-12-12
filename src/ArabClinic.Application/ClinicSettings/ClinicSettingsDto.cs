namespace ArabClinic.Application.ClinicSettings;

public sealed record ClinicSettingsDto(
    string ClinicName,
    string ContactEmail,
    string Phone,
    string Address,
    string OpeningHours,
    bool RequireEmailConfirmation,
    bool AiExaminationEnabled);

public interface IClinicSettingsService
{
    Task<ClinicSettingsDto> GetAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(ClinicSettingsDto settings, CancellationToken cancellationToken = default);
}