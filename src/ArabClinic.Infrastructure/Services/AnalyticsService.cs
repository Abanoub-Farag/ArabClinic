using System.Globalization;

using ArabClinic.Application.Analytics;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Infrastructure.Services;

public sealed class AnalyticsService(ArabClinicDbContext dbContext) : IAnalyticsService
{
    public async Task<AdminAnalyticsDto> GetAdminAsync(AnalyticsFilter? filter = null, CancellationToken cancellationToken = default)
    {
        filter ??= new AnalyticsFilter();
        var defaultSince = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var since = filter.From.HasValue
            ? DateTime.SpecifyKind(filter.From.Value.Date, DateTimeKind.Utc)
            : defaultSince;
        var untilExclusive = filter.To.HasValue
            ? DateTime.SpecifyKind(filter.To.Value.Date.AddDays(1), DateTimeKind.Utc)
            : new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
        if (untilExclusive <= since) untilExclusive = since.AddDays(1);

        var appointmentQuery = dbContext.Appointments.AsNoTracking()
            .Where(item => item.StartDateTime >= since && item.StartDateTime < untilExclusive &&
                item.Status != "Cancelled" && item.Status != "Rejected");
        if (filter.SpecializationId.HasValue)
            appointmentQuery = appointmentQuery.Where(item => item.Doctor!.SpecializationId == filter.SpecializationId.Value);
        if (!string.IsNullOrWhiteSpace(filter.DoctorId))
            appointmentQuery = appointmentQuery.Where(item => item.DoctorId == filter.DoctorId);

        var appointments = await appointmentQuery
            .Select(item => new { item.StartDateTime, item.DoctorId, item.PatientId, DoctorName = item.Doctor!.User!.FullName, Specialization = item.Doctor.Specialization!.Name })
            .ToListAsync(cancellationToken);
        var payments = await dbContext.Payments.AsNoTracking()
            .Where(item => item.PaidAt >= since && item.PaidAt < untilExclusive &&
                (!filter.SpecializationId.HasValue || item.Invoice!.Appointment!.Doctor!.SpecializationId == filter.SpecializationId.Value) &&
                (string.IsNullOrWhiteSpace(filter.DoctorId) || item.Invoice!.Appointment!.DoctorId == filter.DoctorId))
            .Select(item => new { item.PaidAt, item.Amount }).ToListAsync(cancellationToken);
        var outstandingQuery = dbContext.Invoices.AsNoTracking()
            .Where(item => item.Status != "Paid" && item.Status != "Cancelled" &&
                item.Appointment!.StartDateTime >= since && item.Appointment.StartDateTime < untilExclusive);
        if (filter.SpecializationId.HasValue)
            outstandingQuery = outstandingQuery.Where(item => item.Appointment!.Doctor!.SpecializationId == filter.SpecializationId.Value);
        if (!string.IsNullOrWhiteSpace(filter.DoctorId))
            outstandingQuery = outstandingQuery.Where(item => item.Appointment!.DoctorId == filter.DoctorId);
        var outstandingRevenue = await outstandingQuery
            .Select(item => item.TotalAmount - item.Payments.Sum(payment => payment.Amount))
            .SumAsync(cancellationToken);
        var genders = await dbContext.Patients.AsNoTracking().Where(item => !item.IsArchived)
            .GroupBy(item => item.Gender).Select(group => new ChartPoint(group.Key, group.Count())).ToListAsync(cancellationToken);
        var firstMonth = new DateTime(since.Year, since.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var lastMonth = untilExclusive.AddTicks(-1);
        var monthCount = Math.Clamp(((lastMonth.Year - firstMonth.Year) * 12) + lastMonth.Month - firstMonth.Month + 1, 1, 60);
        var months = Enumerable.Range(0, monthCount).Select(offset => firstMonth.AddMonths(offset)).ToArray();
        return new AdminAnalyticsDto(
            await dbContext.Patients.CountAsync(item => !item.IsArchived, cancellationToken),
            await dbContext.Doctors.CountAsync(item => item.IsApproved, cancellationToken),
            appointments.Count(item => item.StartDateTime >= DateTime.UtcNow),
            payments.Sum(item => item.Amount),
            outstandingRevenue,
            months.Select(month => new ChartPoint(month.ToString("MMM yyyy", CultureInfo.InvariantCulture), appointments.Count(item => item.StartDateTime.Year == month.Year && item.StartDateTime.Month == month.Month))).ToArray(),
            appointments.GroupBy(item => item.DoctorName).OrderByDescending(group => group.Count()).Take(5).Select(group => new ChartPoint(group.Key, group.Count())).ToArray(),
            appointments.GroupBy(item => item.Specialization).OrderByDescending(group => group.Count()).Take(5).Select(group => new ChartPoint(group.Key, group.Count())).ToArray(),
            genders,
            months.Select(month => new ChartPoint(month.ToString("MMM yyyy", CultureInfo.InvariantCulture), payments.Where(item => item.PaidAt.Year == month.Year && item.PaidAt.Month == month.Month).Sum(item => item.Amount))).ToArray());
    }
}