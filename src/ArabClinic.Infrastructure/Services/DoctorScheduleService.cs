using ArabClinic.Application.Doctors;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Infrastructure.Services;

public sealed class DoctorScheduleService(ArabClinicDbContext dbContext) : IDoctorScheduleService
{
    public async Task<DoctorScheduleManagement?> GetAsync(string doctorId, CancellationToken cancellationToken = default)
    {
        var doctor = await dbContext.Doctors.AsNoTracking()
            .Include(item => item.Schedules)
            .Include(item => item.DaysOff)
            .SingleOrDefaultAsync(item => item.DoctorId == doctorId, cancellationToken);
        return doctor is null ? null : new DoctorScheduleManagement(
            doctor.Schedules.OrderBy(item => item.DayOfWeek).ThenBy(item => item.StartTime)
                .Select(item => new DoctorScheduleEntry(item.DayOfWeek, item.StartTime, item.EndTime)).ToArray(),
            doctor.DaysOff.OrderBy(item => item.StartDateTime)
                .Select(item => new DoctorLeaveEntry(
                    ClinicTime.StoredUtcToCairoLocal(item.StartDateTime),
                    ClinicTime.StoredUtcToCairoLocal(item.EndDateTime),
                    item.Reason)).ToArray());
    }

    public async Task<bool> UpdateAsync(string doctorId, DoctorScheduleManagement schedule, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        if (schedule.Schedules is null || schedule.DaysOff is null ||
            schedule.Schedules.Any(item => !Enum.IsDefined(item.DayOfWeek) || item.StartTime < TimeSpan.Zero ||
                item.StartTime >= TimeSpan.FromDays(1) || item.EndTime > TimeSpan.FromDays(1) || item.EndTime <= item.StartTime) ||
            schedule.Schedules.GroupBy(item => item.DayOfWeek).Any(group =>
                group.OrderBy(item => item.StartTime).Zip(group.OrderBy(item => item.StartTime).Skip(1),
                    (first, next) => first.EndTime > next.StartTime).Any(overlap => overlap)) ||
            schedule.DaysOff.Any(item => item.EndDateTime <= item.StartDateTime || item.Reason?.Length > 500))
        {
            return false;
        }

        var doctor = await dbContext.Doctors
            .Include(item => item.Schedules)
            .Include(item => item.DaysOff)
            .SingleOrDefaultAsync(item => item.DoctorId == doctorId, cancellationToken);
        if (doctor is null)
        {
            return false;
        }

        var futureAppointments = await dbContext.Appointments.AsNoTracking()
            .Where(item => item.DoctorId == doctorId && item.StartDateTime > DateTime.UtcNow
                && item.Status != "Cancelled" && item.Status != "Rejected")
            .Select(item => new { item.StartDateTime, item.EndDateTime })
            .ToListAsync(cancellationToken);
        var cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        foreach (var appointment in futureAppointments)
        {
            var localStart = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(appointment.StartDateTime, DateTimeKind.Utc), cairo);
            var localEnd = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(appointment.EndDateTime, DateTimeKind.Utc), cairo);
            var outsideNewHours = !schedule.Schedules.Any(item => item.DayOfWeek == localStart.DayOfWeek
                && localStart.TimeOfDay >= item.StartTime && localEnd.TimeOfDay <= item.EndTime);
            var coveredByLeave = schedule.DaysOff.Any(item =>
            {
                var leaveStart = ClinicTime.CairoLocalToUtc(item.StartDateTime);
                var leaveEnd = ClinicTime.CairoLocalToUtc(item.EndDateTime);
                return appointment.StartDateTime < leaveEnd && appointment.EndDateTime > leaveStart;
            });
            if (outsideNewHours || coveredByLeave) return false;
        }

        dbContext.DoctorSchedules.RemoveRange(doctor.Schedules);
        foreach (var item in schedule.Schedules)
        {
            doctor.Schedules.Add(new Domain.Doctors.DoctorSchedule
            {
                DoctorId = doctor.DoctorId,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime
            });
        }

        dbContext.DoctorDaysOff.RemoveRange(doctor.DaysOff);
        foreach (var item in schedule.DaysOff)
        {
            doctor.DaysOff.Add(new Domain.Doctors.DoctorDayOff
            {
                DoctorId = doctor.DoctorId,
                StartDateTime = ClinicTime.CairoLocalToUtc(item.StartDateTime),
                EndDateTime = ClinicTime.CairoLocalToUtc(item.EndDateTime),
                Reason = item.Reason?.Trim()
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}