using ArabClinic.Domain.Doctors;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.UnitTests.Infrastructure;

public sealed class AvailabilityServiceTests
{
    [Fact]
    public async Task ReturnsSlotsFromEveryWorkingIntervalOnTheSameDay()
    {
        await using var db = CreateDb();
        var doctor = new Doctor
        {
            DoctorId = "doctor-1",
            IsApproved = true,
            Location = "Room 1",
            SlotDurationMinutes = 30
        };
        doctor.Schedules.Add(new DoctorSchedule
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(10)
        });
        doctor.Schedules.Add(new DoctorSchedule
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = TimeSpan.FromHours(17),
            EndTime = TimeSpan.FromHours(18)
        });
        db.Doctors.Add(doctor);
        await db.SaveChangesAsync();
        var service = new AvailabilityService(db);
        var futureMonday = NextWeekday(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DayOfWeek.Monday);

        var slots = await service.GetAvailableSlotsAsync(doctor.DoctorId, futureMonday);

        Assert.Equal(["09:00", "09:30", "17:00", "17:30"], slots.Select(item => item.Value));
    }

    private static DateOnly NextWeekday(DateOnly start, DayOfWeek day)
    {
        while (start.DayOfWeek != day) start = start.AddDays(1);
        return start;
    }

    private static ArabClinicDbContext CreateDb() => new(new DbContextOptionsBuilder<ArabClinicDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}