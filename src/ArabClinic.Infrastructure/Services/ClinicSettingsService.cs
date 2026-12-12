using ArabClinic.Application.ClinicSettings;
using ArabClinic.Domain.Common;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Infrastructure.Services;

public sealed class ClinicSettingsService(ArabClinicDbContext dbContext) : IClinicSettingsService
{
    public async Task<ClinicSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var item = await dbContext.ClinicSettings.AsNoTracking().SingleOrDefaultAsync(cancellationToken) ?? new ClinicSettings();
        return new ClinicSettingsDto(item.ClinicName, item.ContactEmail, item.Phone, item.Address,
            item.OpeningHours, item.RequireEmailConfirmation, item.AiExaminationEnabled);
    }

    public async Task UpdateAsync(ClinicSettingsDto settings, CancellationToken cancellationToken = default)
    {
        var item = await dbContext.ClinicSettings.SingleOrDefaultAsync(cancellationToken);
        if (item is null) { item = new ClinicSettings(); dbContext.ClinicSettings.Add(item); }
        item.ClinicName = settings.ClinicName.Trim();
        item.ContactEmail = settings.ContactEmail.Trim();
        item.Phone = settings.Phone.Trim();
        item.Address = settings.Address.Trim();
        item.OpeningHours = settings.OpeningHours.Trim();
        item.RequireEmailConfirmation = settings.RequireEmailConfirmation;
        item.AiExaminationEnabled = settings.AiExaminationEnabled;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}