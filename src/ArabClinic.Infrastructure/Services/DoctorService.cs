using ArabClinic.Application.Doctors;
using ArabClinic.Domain.Doctors;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Infrastructure.Services;

public sealed class DoctorService(ArabClinicDbContext dbContext) : IDoctorService
{
    public async Task<IReadOnlyList<DoctorDto>> GetAllAsync(int? specializationId = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .Include(d => d.Schedules)
            .Include(d => d.DaysOff)
            .Where(d => d.IsApproved);

        if (specializationId.HasValue)
        {
            query = query.Where(d => d.SpecializationId == specializationId.Value);
        }

        var doctors = await query
            .OrderBy(d => d.User != null ? d.User.FullName : d.DoctorId)
            .ToListAsync(cancellationToken);

        return doctors.Select(Map).ToList();
    }

    public async Task<DoctorDto?> GetByIdAsync(string doctorId, CancellationToken cancellationToken = default)
    {
        var doctor = await dbContext.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .Include(d => d.Schedules)
            .Include(d => d.DaysOff)
            .FirstOrDefaultAsync(d => d.DoctorId == doctorId, cancellationToken);

        return doctor == null ? null : Map(doctor);
    }

    public async Task<DoctorSearchResult> SearchAsync(DoctorSearchRequest request, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 6, 48);
        var query = dbContext.Doctors.AsNoTracking().Where(item => item.IsApproved);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(item => item.User != null && item.User.FullName.Contains(search));
        }
        if (request.SpecializationId.HasValue) query = query.Where(item => item.SpecializationId == request.SpecializationId);
        if (!string.IsNullOrWhiteSpace(request.Location))
        {
            var location = request.Location.Trim();
            query = query.Where(item => item.Location.Contains(location));
        }
        if (request.AvailableDate.HasValue)
        {
            var date = request.AvailableDate.Value;
            var activePattern = DoctorScheduleRules.GetWeekPattern(date);
            var cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
            var localStart = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
            var utcStart = TimeZoneInfo.ConvertTimeToUtc(localStart, cairo);
            var utcEnd = TimeZoneInfo.ConvertTimeToUtc(localStart.AddDays(1), cairo);
            query = query.Where(item => item.Schedules.Any(schedule =>
                    schedule.DayOfWeek == date.DayOfWeek
                    && (schedule.WeekPattern == ScheduleWeekPattern.EveryWeek || schedule.WeekPattern == activePattern))
                && !item.DaysOff.Any(dayOff => utcStart < dayOff.EndDateTime && utcEnd > dayOff.StartDateTime));
        }
        query = request.Sort switch
        {
            "fee-low" => query.OrderBy(item => item.ConsultationFee),
            "fee-high" => query.OrderByDescending(item => item.ConsultationFee),
            "location" => query.OrderBy(item => item.Location),
            _ => query.OrderBy(item => item.User != null ? item.User.FullName : item.DoctorId)
        };
        var total = await query.CountAsync(cancellationToken);
        var doctors = await query.Include(item => item.User).Include(item => item.Specialization)
            .Include(item => item.Schedules).Include(item => item.DaysOff)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new DoctorSearchResult(doctors.Select(Map).ToArray(), total, page, pageSize);
    }

    private static DoctorDto Map(Domain.Doctors.Doctor d) =>
        new(
            d.DoctorId,
            d.User?.FullName ?? "Doctor",
            d.User?.Email ?? string.Empty,
            d.User?.PhoneNumber,
            d.SpecializationId,
            d.Specialization?.Name ?? "General",
            d.ConsultationFee,
            d.Location,
            d.IsApproved,
            d.SlotDurationMinutes,
            d.ImagePath,
            d.Schedules.Select(s => new DoctorScheduleDto(s.ScheduleId, s.DayOfWeek, s.StartTime, s.EndTime, s.WeekPattern)).ToList(),
            d.DaysOff.Select(o => new DoctorDayOffDto(o.DayOffId, o.StartDateTime, o.EndDateTime, o.Reason)).ToList());
}
