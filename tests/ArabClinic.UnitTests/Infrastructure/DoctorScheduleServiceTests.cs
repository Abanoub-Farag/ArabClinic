using ArabClinic.Application.Doctors;
using ArabClinic.Domain.Doctors;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.UnitTests.Infrastructure;

public sealed class DoctorScheduleServiceTests
{
    [Fact]
    public async Task UpdatePersistsWorkingHoursAndLeaveOnlyForSelectedDoctor()
    {
        await using var db = CreateDb();
        db.Doctors.Add(new Doctor { DoctorId = "doctor-1", Location = "Room 1" });
        db.Doctors.Add(new Doctor { DoctorId = "doctor-2", Location = "Room 2" });
        await db.SaveChangesAsync();
        var service = new DoctorScheduleService(db);
        var leaveStart = new DateTime(2027, 1, 1, 9, 0, 0, DateTimeKind.Utc);

        var saved = await service.UpdateAsync("doctor-1", new DoctorScheduleManagement(
            [new DoctorScheduleEntry(DayOfWeek.Monday, TimeSpan.FromHours(9), TimeSpan.FromHours(12))],
            [new DoctorLeaveEntry(leaveStart, leaveStart.AddHours(4), "Vacation")]));

        Assert.True(saved);
        var selected = await service.GetAsync("doctor-1");
        var other = await service.GetAsync("doctor-2");
        Assert.NotNull(selected);
        Assert.Single(selected.Schedules);
        Assert.Single(selected.DaysOff);
        Assert.NotNull(other);
        Assert.Empty(other.Schedules);
        Assert.Empty(other.DaysOff);
    }

    [Fact]
    public async Task UpdateRejectsOverlappingHoursAndInvalidLeaveWithoutChangingStoredSchedule()
    {
        await using var db = CreateDb();
        db.Doctors.Add(new Doctor { DoctorId = "doctor-1", Location = "Room 1" });
        await db.SaveChangesAsync();
        var service = new DoctorScheduleService(db);
        Assert.True(await service.UpdateAsync("doctor-1", new DoctorScheduleManagement(
            [new DoctorScheduleEntry(DayOfWeek.Monday, TimeSpan.FromHours(9), TimeSpan.FromHours(12))], [])));

        var rejected = await service.UpdateAsync("doctor-1", new DoctorScheduleManagement(
            [new DoctorScheduleEntry(DayOfWeek.Monday, TimeSpan.FromHours(9), TimeSpan.FromHours(12)),
             new DoctorScheduleEntry(DayOfWeek.Monday, TimeSpan.FromHours(11), TimeSpan.FromHours(13))], []));

        Assert.False(rejected);
        var persisted = await service.GetAsync("doctor-1");
        Assert.NotNull(persisted);
        Assert.Single(persisted.Schedules);
        Assert.Equal(TimeSpan.FromHours(9), persisted.Schedules[0].StartTime);
        Assert.False(await service.UpdateAsync("doctor-1", new DoctorScheduleManagement([], [
            new DoctorLeaveEntry(DateTime.UtcNow, DateTime.UtcNow.AddHours(-1), null)])));
    }

    [Fact]
    public async Task UpdateStoresCairoLeaveAsUtcAndReturnsItAsCairoLocalTime()
    {
        await using var db = CreateDb();
        db.Doctors.Add(new Doctor { DoctorId = "doctor-1", Location = "Room 1" });
        await db.SaveChangesAsync();
        var service = new DoctorScheduleService(db);
        var cairoStart = new DateTime(2027, 1, 4, 9, 0, 0, DateTimeKind.Unspecified);

        Assert.True(await service.UpdateAsync("doctor-1", new DoctorScheduleManagement([], [
            new DoctorLeaveEntry(cairoStart, cairoStart.AddHours(4), "Vacation")])));

        var stored = await db.DoctorDaysOff.AsNoTracking().SingleAsync();
        var expectedUtc = TimeZoneInfo.ConvertTimeToUtc(
            cairoStart, TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"));
        Assert.Equal(expectedUtc, stored.StartDateTime);

        var displayed = await service.GetAsync("doctor-1");
        Assert.NotNull(displayed);
        Assert.Equal(cairoStart, displayed.DaysOff[0].StartDateTime);
        Assert.Equal(DateTimeKind.Unspecified, displayed.DaysOff[0].StartDateTime.Kind);
    }

    [Fact]
    public async Task UpdateAllowsOppositeAlternatingWeeksOnSameDayAndPersistsWeekPattern()
    {
        await using var db = CreateDb();
        db.Doctors.Add(new Doctor { DoctorId = "doctor-1", Location = "Room 1" });
        await db.SaveChangesAsync();
        var service = new DoctorScheduleService(db);

        var saved = await service.UpdateAsync("doctor-1", new DoctorScheduleManagement(
        [
            new DoctorScheduleEntry(DayOfWeek.Friday, TimeSpan.FromHours(9), TimeSpan.FromHours(13), ScheduleWeekPattern.EvenWeeks),
            new DoctorScheduleEntry(DayOfWeek.Friday, TimeSpan.FromHours(9), TimeSpan.FromHours(13), ScheduleWeekPattern.OddWeeks)
        ], []));

        Assert.True(saved);
        var loaded = await service.GetAsync("doctor-1");
        Assert.NotNull(loaded);
        Assert.Equal(2, loaded.Schedules.Count);
        Assert.Contains(loaded.Schedules, item => item.WeekPattern == ScheduleWeekPattern.EvenWeeks);
        Assert.Contains(loaded.Schedules, item => item.WeekPattern == ScheduleWeekPattern.OddWeeks);
    }

    private static ArabClinicDbContext CreateDb() => new(new DbContextOptionsBuilder<ArabClinicDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}