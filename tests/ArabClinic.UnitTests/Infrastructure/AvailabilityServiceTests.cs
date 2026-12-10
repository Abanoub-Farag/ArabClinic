using ArabClinic.Domain.Appointments;
using ArabClinic.Domain.Common;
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

    [Fact]
    public async Task AlternatesFridayAvailabilityAcrossConsecutiveWeeksIndependentlyOfDaysOff()
    {
        await using var db = CreateDb();
        var doctorA = new Doctor
        {
            DoctorId = "doc-a",
            IsApproved = true,
            Location = "Room 1",
            SlotDurationMinutes = 60,
            Schedules =
            [
                new DoctorSchedule
                {
                    DayOfWeek = DayOfWeek.Friday,
                    StartTime = TimeSpan.FromHours(9),
                    EndTime = TimeSpan.FromHours(13),
                    WeekPattern = ScheduleWeekPattern.EvenWeeks
                }
            ]
        };
        var doctorB = new Doctor
        {
            DoctorId = "doc-b",
            IsApproved = true,
            Location = "Room 2",
            SlotDurationMinutes = 60,
            Schedules =
            [
                new DoctorSchedule
                {
                    DayOfWeek = DayOfWeek.Friday,
                    StartTime = TimeSpan.FromHours(13),
                    EndTime = TimeSpan.FromHours(17),
                    WeekPattern = ScheduleWeekPattern.OddWeeks
                }
            ]
        };

        var evenFriday = NextWeekday(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DayOfWeek.Friday);
        while (DoctorScheduleRules.GetWeekPattern(evenFriday) != ScheduleWeekPattern.EvenWeeks)
        {
            evenFriday = evenFriday.AddDays(7);
        }
        var oddFriday = evenFriday.AddDays(7);
        var nextEvenFriday = evenFriday.AddDays(14);

        // Normal weekend leave on Saturday does not alter the Friday rotation.
        var saturdayUtc = DateTime.SpecifyKind(evenFriday.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        doctorA.DaysOff.Add(new DoctorDayOff { StartDateTime = saturdayUtc, EndDateTime = saturdayUtc.AddDays(1), Reason = "Weekend off" });

        db.Doctors.AddRange(doctorA, doctorB);
        await db.SaveChangesAsync();
        var service = new AvailabilityService(db);

        Assert.NotEmpty(await service.GetAvailableSlotsAsync("doc-a", evenFriday));
        Assert.Empty(await service.GetAvailableSlotsAsync("doc-b", evenFriday));

        Assert.Empty(await service.GetAvailableSlotsAsync("doc-a", oddFriday));
        Assert.NotEmpty(await service.GetAvailableSlotsAsync("doc-b", oddFriday));

        Assert.NotEmpty(await service.GetAvailableSlotsAsync("doc-a", nextEvenFriday));
        Assert.Empty(await service.GetAvailableSlotsAsync("doc-b", nextEvenFriday));
    }

    [Fact]
    public async Task ReturnsNoSlotsForPastDateEvenWhenDoctorHasSchedule()
    {
        await using var db = CreateDb();
        var fixedNowUtc = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero); // 12:00 Cairo (Wednesday)
        var yesterday = DateOnly.FromDateTime(ClinicTime.UtcToCairoLocal(fixedNowUtc.UtcDateTime)).AddDays(-1);
        var doctor = new Doctor
        {
            DoctorId = "doc-past",
            IsApproved = true,
            Location = "Room 1",
            SlotDurationMinutes = 30,
            Schedules =
            [
                new DoctorSchedule
                {
                    DayOfWeek = yesterday.DayOfWeek,
                    StartTime = TimeSpan.FromHours(9),
                    EndTime = TimeSpan.FromHours(12)
                }
            ]
        };
        db.Doctors.Add(doctor);
        await db.SaveChangesAsync();

        var service = new AvailabilityService(db, new FixedTimeProvider(fixedNowUtc));
        var slots = await service.GetAvailableSlotsAsync(doctor.DoctorId, yesterday);

        Assert.Empty(slots);
    }

    [Fact]
    public async Task SameDayReturnsOnlyFutureUnbookedSlots()
    {
        await using var db = CreateDb();
        var cairoToday = new DateOnly(2026, 12, 9); // Wednesday
        var nowUtc = new DateTimeOffset(ClinicTime.CairoDateAndTimeToUtc(cairoToday, new TimeOnly(10, 15)), TimeSpan.Zero);

        var doctor = new Doctor
        {
            DoctorId = "doc-sameday",
            IsApproved = true,
            Location = "Room 1",
            SlotDurationMinutes = 30,
            Schedules =
            [
                new DoctorSchedule
                {
                    DayOfWeek = cairoToday.DayOfWeek,
                    StartTime = TimeSpan.FromHours(9),
                    EndTime = TimeSpan.FromHours(12)
                }
            ]
        };
        db.Doctors.Add(doctor);
        var bookedStartUtc = ClinicTime.CairoDateAndTimeToUtc(cairoToday, new TimeOnly(10, 30));
        db.Appointments.Add(new Appointment
        {
            DoctorId = doctor.DoctorId,
            PatientId = Guid.NewGuid(),
            StartDateTime = bookedStartUtc,
            EndDateTime = bookedStartUtc.AddMinutes(30),
            Status = "Scheduled"
        });
        await db.SaveChangesAsync();

        var service = new AvailabilityService(db, new FixedTimeProvider(nowUtc));
        var slots = await service.GetAvailableSlotsAsync(doctor.DoctorId, cairoToday);

        Assert.Equal(["11:00", "11:30"], slots.Select(item => item.Value));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private static DateOnly NextWeekday(DateOnly start, DayOfWeek day)
    {
        while (start.DayOfWeek != day) start = start.AddDays(1);
        return start;
    }

    private static ArabClinicDbContext CreateDb() => new(new DbContextOptionsBuilder<ArabClinicDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}