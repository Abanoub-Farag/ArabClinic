namespace ArabClinic.Infrastructure.Services;

internal static class ClinicTime
{
    public static DateTime CairoLocalToUtc(DateTime value) =>
        Domain.Common.ClinicTime.CairoLocalToUtc(value);

    public static DateTime StoredUtcToCairoLocal(DateTime value) =>
        Domain.Common.ClinicTime.UtcToCairoLocal(value);
}