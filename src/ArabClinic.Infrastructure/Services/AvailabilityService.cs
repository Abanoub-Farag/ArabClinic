using System.Globalization;

using ArabClinic.Application.Appointments;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using ClinicClock = ArabClinic.Domain.Common.ClinicTime;

namespace ArabClinic.Infrastructure.Services;

public sealed class AvailabilityService(ArabClinicDbContext dbContext, TimeProvider? timeProvider = null) : IAvailabilityService
{
    private static readonly HashSet<int> AllowedDurations = [15, 20, 30, 45, 60];

    public async Task<IReadOnlyList<AvailableSlotDto>> GetAvailableSlotsAsync(
        string doctorId, DateOnly appointmentDate, CancellationToken cancellationToken = default)
    {
        var utcNow = ClinicClock.UtcNow(timeProvider);
        var todayInCairo = ClinicClock.TodayInCairo(timeProvider);
        if (appointmentDate < todayInCairo)
        {
            return [];
        }

        var doctor = await dbContext.Doctors.AsNoTracking()
            .Include(item => item.Schedules).Include(item => item.DaysOff)
            .FirstOrDefaultAsync(item => item.DoctorId == doctorId && item.IsApproved, cancellationToken);
        if (doctor is null) return [];

        var schedules = doctor.Schedules
            .Where(item => item.AppliesTo(appointmentDate))
            .OrderBy(item => item.StartTime)
            .ToArray();
        if (schedules.Length == 0) return [];

        var cairo = ClinicClock.CairoTimeZone;
        var dayStartLocal = DateTime.SpecifyKind(appointmentDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var dayEndLocal = dayStartLocal.AddDays(1);
        var dayStartUtc = TimeZoneInfo.ConvertTimeToUtc(dayStartLocal, cairo);
        var dayEndUtc = TimeZoneInfo.ConvertTimeToUtc(dayEndLocal, cairo);
        var booked = await dbContext.Appointments.AsNoTracking()
            .Where(item => item.DoctorId == doctorId && item.Status != "Cancelled" && item.Status != "Rejected"
                && item.StartDateTime >= dayStartUtc && item.StartDateTime < dayEndUtc)
            .Select(item => new { item.StartDateTime, item.EndDateTime }).ToListAsync(cancellationToken);

        var duration = AllowedDurations.Contains(doctor.SlotDurationMinutes)
            ? doctor.SlotDurationMinutes : 30;
        var result = new List<AvailableSlotDto>();
        foreach (var schedule in schedules)
        {
            var cursor = dayStartLocal.Add(schedule.StartTime);
            var scheduleEnd = dayStartLocal.Add(schedule.EndTime);
            while (cursor.AddMinutes(duration) <= scheduleEnd)
            {
                var end = cursor.AddMinutes(duration);
                var startUtc = TimeZoneInfo.ConvertTimeToUtc(cursor, cairo);
                var endUtc = TimeZoneInfo.ConvertTimeToUtc(end, cairo);
                var blocked = startUtc <= utcNow
                    || doctor.DaysOff.Any(off => startUtc < off.EndDateTime && endUtc > off.StartDateTime)
                    || booked.Any(item => startUtc < item.EndDateTime && endUtc > item.StartDateTime);
                if (!blocked)
                    result.Add(new AvailableSlotDto(
                        cursor.ToString("HH:mm", CultureInfo.InvariantCulture),
                        cursor.ToString("hh:mm tt", CultureInfo.InvariantCulture)));
                cursor = end;
            }
        }
        return result;
    }
}