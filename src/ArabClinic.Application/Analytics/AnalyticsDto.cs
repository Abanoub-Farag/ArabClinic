namespace ArabClinic.Application.Analytics;

public sealed record ChartPoint(string Label, decimal Value);

public sealed record AnalyticsFilter(
    DateTime? From = null,
    DateTime? To = null,
    int? SpecializationId = null,
    string? DoctorId = null);

public sealed record AdminAnalyticsDto(
    int PatientCount,
    int DoctorCount,
    int UpcomingAppointments,
    decimal TotalRevenue,
    decimal OutstandingRevenue,
    IReadOnlyList<ChartPoint> MonthlyAppointments,
    IReadOnlyList<ChartPoint> PopularDoctors,
    IReadOnlyList<ChartPoint> PopularSpecializations,
    IReadOnlyList<ChartPoint> PatientDemographics,
    IReadOnlyList<ChartPoint> MonthlyRevenue);

public interface IAnalyticsService
{
    Task<AdminAnalyticsDto> GetAdminAsync(AnalyticsFilter? filter = null, CancellationToken cancellationToken = default);
}