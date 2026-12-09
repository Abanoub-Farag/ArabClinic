using ArabClinic.Application.Appointments;
using ArabClinic.Domain.Appointments;
using ArabClinic.Domain.Common;
using ArabClinic.Domain.Doctors;
using ArabClinic.Domain.Patients;
using ArabClinic.Domain.Specializations;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.UnitTests.Application.Appointments;

public sealed class AppointmentServiceTests
{
    private static ArabClinicDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ArabClinicDbContext>()
            .UseInMemoryDatabase(databaseName: $"ArabClinicApptTests-{Guid.NewGuid()}")
            .Options;

        return new ArabClinicDbContext(options);
    }

    [Fact]
    public async Task BookAppointmentFailsWhenEndTimeIsBeforeStartTime()
    {
        using var db = CreateDbContext();
        var service = new AppointmentService(db);

        var start = DateTime.UtcNow.AddDays(1);
        var end = start.AddMinutes(-10); // End before start

        var request = new BookAppointmentRequest(
            null,
            "John Doe",
            "john@example.com",
            "+201000000000",
            "doc-1",
            start,
            end,
            "Regular visit");

        var result = await service.BookAppointmentAsync(request);

        Assert.False(result.Success);
        Assert.Contains("end time must be after start time", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BookAppointmentPreventsOverlappingAppointmentsForSameDoctor()
    {
        using var db = CreateDbContext();

        var doctorUser = new ApplicationUser { Id = "doc-101", FullName = "Dr. Test Specialist", Email = "specialist@test.com" };
        var spec = new Specialization { Name = "Cardiology" };
        var doctor = new Doctor { DoctorId = doctorUser.Id, Specialization = spec, ConsultationFee = 300, Location = "Room 1" };
        var patient = new Patient("Sara Test", new DateOnly(1995, 1, 1));

        await db.Users.AddAsync(doctorUser);
        await db.Specializations.AddAsync(spec);
        await db.Doctors.AddAsync(doctor);
        await db.Patients.AddAsync(patient);

        var existingStart = DateTime.UtcNow.Date.AddDays(1).AddHours(10);
        var existingEnd = existingStart.AddMinutes(30);

        var existingApp = new Appointment
        {
            PatientId = patient.Id,
            DoctorId = doctor.DoctorId,
            StartDateTime = existingStart,
            EndDateTime = existingEnd,
            Status = "Scheduled"
        };
        await db.Appointments.AddAsync(existingApp);
        await db.SaveChangesAsync();

        var service = new AppointmentService(db);

        // Attempt to book an overlapping appointment: 10:15 - 10:45
        var overlapRequest = new BookAppointmentRequest(
            patient.Id,
            patient.FullName,
            "sara@test.com",
            "+2011111111",
            doctor.DoctorId,
            existingStart.AddMinutes(15),
            existingEnd.AddMinutes(15),
            "Second checkup");

        var result = await service.BookAppointmentAsync(overlapRequest);

        Assert.False(result.Success);
        Assert.Contains("already has an appointment booked", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BookAppointmentFailsWhenDoctorHasScheduledDayOff()
    {
        using var db = CreateDbContext();

        var doctorUser = new ApplicationUser { Id = "doc-102", FullName = "Dr. DayOff Specialist", Email = "dayoff@test.com" };
        var spec = new Specialization { Name = "Neurology" };
        var doctor = new Doctor { DoctorId = doctorUser.Id, Specialization = spec, ConsultationFee = 400, Location = "Room 2" };

        var dayOffStart = DateTime.UtcNow.Date.AddDays(2).AddHours(8);
        var dayOffEnd = dayOffStart.AddDays(2);
        doctor.DaysOff.Add(new DoctorDayOff { DoctorId = doctor.DoctorId, StartDateTime = dayOffStart, EndDateTime = dayOffEnd, Reason = "Vacation" });

        await db.Users.AddAsync(doctorUser);
        await db.Specializations.AddAsync(spec);
        await db.Doctors.AddAsync(doctor);
        await db.SaveChangesAsync();

        var service = new AppointmentService(db);

        var request = new BookAppointmentRequest(
            null,
            "Guest Patient",
            "guest@test.com",
            "+201000000000",
            doctor.DoctorId,
            dayOffStart.AddHours(2),
            dayOffStart.AddHours(2).AddMinutes(30),
            "Emergency consultation");

        var result = await service.BookAppointmentAsync(request);

        Assert.False(result.Success);
        Assert.Contains("scheduled day off", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BookAppointmentAcceptsASecondWorkingIntervalOnTheSameDay()
    {
        using var db = CreateDbContext();
        var doctorUser = new ApplicationUser
        {
            Id = "doc-split-hours",
            FullName = "Dr. Split Hours",
            Email = "split-hours@test.com"
        };
        var doctor = new Doctor
        {
            DoctorId = doctorUser.Id,
            User = doctorUser,
            IsApproved = true,
            ConsultationFee = 300,
            Location = "Room 4",
            SlotDurationMinutes = 30
        };
        doctor.Schedules.Add(new DoctorSchedule
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(12)
        });
        doctor.Schedules.Add(new DoctorSchedule
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = TimeSpan.FromHours(17),
            EndTime = TimeSpan.FromHours(20)
        });
        var patient = new Patient("Evening Patient", new DateOnly(1990, 1, 1));
        db.Doctors.Add(doctor);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();
        var cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var monday = NextWeekday(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DayOfWeek.Monday);
        var eveningStartLocal = DateTime.SpecifyKind(
            monday.ToDateTime(new TimeOnly(18, 0)), DateTimeKind.Unspecified);
        var eveningStartUtc = TimeZoneInfo.ConvertTimeToUtc(eveningStartLocal, cairo);
        var service = new AppointmentService(db);

        var result = await service.BookAppointmentAsync(new BookAppointmentRequest(
            patient.Id,
            patient.FullName,
            "evening@test.com",
            "+201000000000",
            doctor.DoctorId,
            eveningStartUtc,
            eveningStartUtc.AddMinutes(30),
            "Evening consultation"));

        Assert.True(result.Success, result.ErrorMessage);
    }

    [Fact]
    public async Task RescheduleMovesAppointmentToAnotherAvailableSlot()
    {
        using var db = CreateDbContext();
        var doctorUser = new ApplicationUser { Id = "doc-reschedule", FullName = "Dr. Reschedule", Email = "reschedule@test.com" };
        var doctor = new Doctor { DoctorId = doctorUser.Id, User = doctorUser, IsApproved = true, Location = "Room 5", SlotDurationMinutes = 30 };
        var monday = NextWeekday(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DayOfWeek.Monday);
        doctor.Schedules.Add(new DoctorSchedule { DayOfWeek = DayOfWeek.Monday, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(18) });
        var patient = new Patient("Reschedule Patient", new DateOnly(1990, 1, 1));
        var cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var original = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(monday.ToDateTime(new TimeOnly(10, 0)), DateTimeKind.Unspecified), cairo);
        var replacement = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(monday.ToDateTime(new TimeOnly(15, 0)), DateTimeKind.Unspecified), cairo);
        var appointment = new Appointment { Doctor = doctor, DoctorId = doctor.DoctorId, Patient = patient, PatientId = patient.Id, StartDateTime = original, EndDateTime = original.AddMinutes(30), Status = "Confirmed" };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        var service = new AppointmentService(db);

        var result = await service.RescheduleAsync(new RescheduleAppointmentRequest(appointment.AppointmentId, replacement, patient.Id.ToString()));

        Assert.True(result.Success, result.ErrorMessage);
        var saved = await db.Appointments.AsNoTracking().SingleAsync();
        Assert.Equal(replacement, saved.StartDateTime);
        Assert.Equal(replacement.AddMinutes(30), saved.EndDateTime);
    }

    [Fact]
    public async Task BookAppointmentCreatesAppointmentAndAutoGeneratesInvoice()
    {
        using var db = CreateDbContext();

        var doctorUser = new ApplicationUser { Id = "doc-103", FullName = "Dr. Booking Success", Email = "success@test.com" };
        var spec = new Specialization { Name = "Orthopedics" };
        var doctor = new Doctor { DoctorId = doctorUser.Id, Specialization = spec, ConsultationFee = 550, Location = "Room 3" };

        await db.Users.AddAsync(doctorUser);
        await db.Specializations.AddAsync(spec);
        await db.Doctors.AddAsync(doctor);
        await db.SaveChangesAsync();

        var service = new AppointmentService(db);

        var start = DateTime.UtcNow.Date.AddDays(5).AddHours(14);
        var end = start.AddMinutes(30);

        var request = new BookAppointmentRequest(
            null,
            "New Patient",
            "newpatient@test.com",
            "+201234567890",
            doctor.DoctorId,
            start,
            end,
            "Knee consultation");

        var result = await service.BookAppointmentAsync(request);

        Assert.True(result.Success);
        Assert.True(result.AppointmentId > 0);

        var appInDb = await db.Appointments
            .Include(a => a.Invoice)
            .Include(a => a.StatusHistories)
            .FirstOrDefaultAsync(a => a.AppointmentId == result.AppointmentId);

        Assert.NotNull(appInDb);
        Assert.Equal("Scheduled", appInDb.Status);
        Assert.NotNull(appInDb.Invoice);
        Assert.Equal(550, appInDb.Invoice.TotalAmount);
        Assert.Equal("Unpaid", appInDb.Invoice.Status);
        Assert.Single(appInDb.StatusHistories);
    }

    [Fact]
    public async Task BookAppointmentRejectsPastDay()
    {
        using var db = CreateDbContext();
        var cairoToday = new DateOnly(2026, 12, 9);
        var nowUtc = new DateTimeOffset(ClinicTime.CairoDateAndTimeToUtc(cairoToday, new TimeOnly(10, 0)), TimeSpan.Zero);
        var doctorUser = new ApplicationUser { Id = "doc-past-day", FullName = "Dr. Past Day", Email = "pastday@test.com" };
        var doctor = new Doctor { DoctorId = doctorUser.Id, User = doctorUser, IsApproved = true, Location = "Room 1", SlotDurationMinutes = 30 };
        doctor.Schedules.Add(new DoctorSchedule
        {
            DayOfWeek = cairoToday.AddDays(-1).DayOfWeek,
            StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(17)
        });
        db.Doctors.Add(doctor);
        await db.SaveChangesAsync();

        var service = new AppointmentService(db, new FixedTimeProvider(nowUtc));
        var yesterdayStartUtc = ClinicTime.CairoDateAndTimeToUtc(cairoToday.AddDays(-1), new TimeOnly(11, 0));

        var result = await service.BookAppointmentAsync(new BookAppointmentRequest(
            null, "Guest", "guest@test.com", "+201000000000", doctor.DoctorId, yesterdayStartUtc, null, null));

        Assert.False(result.Success);
        Assert.Contains("already passed", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BookAppointmentRejectsPastTimeOnSameDayAndAllowsUpcomingSlotOnSameDay()
    {
        using var db = CreateDbContext();
        var cairoToday = new DateOnly(2026, 12, 9);
        var nowUtc = new DateTimeOffset(ClinicTime.CairoDateAndTimeToUtc(cairoToday, new TimeOnly(10, 15)), TimeSpan.Zero);
        var doctorUser = new ApplicationUser { Id = "doc-same-day", FullName = "Dr. Same Day", Email = "sameday@test.com" };
        var doctor = new Doctor { DoctorId = doctorUser.Id, User = doctorUser, IsApproved = true, Location = "Room 1", SlotDurationMinutes = 30 };
        doctor.Schedules.Add(new DoctorSchedule
        {
            DayOfWeek = cairoToday.DayOfWeek,
            StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(17)
        });
        db.Doctors.Add(doctor);
        await db.SaveChangesAsync();

        var service = new AppointmentService(db, new FixedTimeProvider(nowUtc));
        var passedSlotUtc = ClinicTime.CairoDateAndTimeToUtc(cairoToday, new TimeOnly(10, 0));
        var futureSlotUtc = ClinicTime.CairoDateAndTimeToUtc(cairoToday, new TimeOnly(10, 30));

        var pastResult = await service.BookAppointmentAsync(new BookAppointmentRequest(
            null, "Guest One", "guest1@test.com", "+201000000001", doctor.DoctorId, passedSlotUtc, null, null));
        Assert.False(pastResult.Success);
        Assert.Contains("already passed", pastResult.ErrorMessage, StringComparison.OrdinalIgnoreCase);

        var validResult = await service.BookAppointmentAsync(new BookAppointmentRequest(
            null, "Guest Two", "guest2@test.com", "+201000000002", doctor.DoctorId, futureSlotUtc, null, null));
        Assert.True(validResult.Success, validResult.ErrorMessage);
    }

    [Fact]
    public async Task RescheduleRejectsPastDay()
    {
        using var db = CreateDbContext();
        var cairoToday = new DateOnly(2026, 12, 9);
        var nowUtc = new DateTimeOffset(ClinicTime.CairoDateAndTimeToUtc(cairoToday, new TimeOnly(10, 0)), TimeSpan.Zero);
        var doctorUser = new ApplicationUser { Id = "doc-resched-past", FullName = "Dr. Resched", Email = "reschedpast@test.com" };
        var doctor = new Doctor { DoctorId = doctorUser.Id, User = doctorUser, IsApproved = true, Location = "Room 1", SlotDurationMinutes = 30 };
        var patient = new Patient("Resched Patient", new DateOnly(1990, 1, 1));
        var futureStart = ClinicTime.CairoDateAndTimeToUtc(cairoToday.AddDays(2), new TimeOnly(10, 0));
        var appointment = new Appointment { Doctor = doctor, DoctorId = doctor.DoctorId, Patient = patient, PatientId = patient.Id, StartDateTime = futureStart, EndDateTime = futureStart.AddMinutes(30), Status = "Scheduled" };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();

        var service = new AppointmentService(db, new FixedTimeProvider(nowUtc));
        var pastTargetUtc = ClinicTime.CairoDateAndTimeToUtc(cairoToday.AddDays(-1), new TimeOnly(11, 0));

        var result = await service.RescheduleAsync(new RescheduleAppointmentRequest(appointment.AppointmentId, pastTargetUtc, patient.Id.ToString()));

        Assert.False(result.Success);
        Assert.Contains("already passed", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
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
}