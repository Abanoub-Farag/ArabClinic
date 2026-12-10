using ArabClinic.Application.Appointments;
using ArabClinic.Domain.Appointments;
using ArabClinic.Domain.Invoices;
using ArabClinic.Domain.Notifications;
using ArabClinic.Domain.Patients;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using ClinicClock = ArabClinic.Domain.Common.ClinicTime;

namespace ArabClinic.Infrastructure.Services;

public sealed class AppointmentService(ArabClinicDbContext dbContext, TimeProvider? timeProvider = null) : IAppointmentService
{
    private static readonly int[] AllowedDurations = [15, 20, 30, 45, 60];
    public async Task<IReadOnlyList<AppointmentDto>> GetAllAsync(
        string? status = null,
        string? doctorId = null,
        Guid? patientId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
                .ThenInclude(d => d!.User)
            .Include(a => a.Doctor)
                .ThenInclude(d => d!.Specialization)
            .Include(a => a.MedicalRecord)
            .Include(a => a.Invoice)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var trimmedStatus = status.Trim();
            query = query.Where(a => a.Status == trimmedStatus);
        }

        if (!string.IsNullOrWhiteSpace(doctorId))
        {
            query = query.Where(a => a.DoctorId == doctorId);
        }

        if (patientId.HasValue && patientId.Value != Guid.Empty)
        {
            query = query.Where(a => a.PatientId == patientId.Value);
        }

        var appointments = await query
            .OrderByDescending(a => a.StartDateTime)
            .ToListAsync(cancellationToken);

        return appointments.Select(a => new AppointmentDto(
            a.AppointmentId,
            a.PatientId,
            a.Patient?.FullName ?? "Unknown Patient",
            a.DoctorId,
            a.Doctor?.User?.FullName ?? "Doctor",
            a.Doctor?.Specialization?.Name ?? "General",
            a.StartDateTime,
            a.EndDateTime,
            a.Status,
            a.Notes,
            a.CreatedAt,
            a.Doctor?.ConsultationFee ?? 0,
            a.MedicalRecord != null,
            a.Invoice != null,
            a.Invoice?.Status,
            a.Invoice?.TotalAmount
        )).ToList();
    }

    public async Task<AppointmentDetailsDto?> GetByIdAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var a = await dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Patient)
                .ThenInclude(p => p!.User)
            .Include(x => x.Doctor)
                .ThenInclude(d => d!.User)
            .Include(x => x.Doctor)
                .ThenInclude(d => d!.Specialization)
            .Include(x => x.StatusHistories)
                .ThenInclude(h => h.ChangedByUser)
            .Include(x => x.MedicalRecord)
                .ThenInclude(m => m!.Prescriptions)
            .Include(x => x.MedicalRecord)
                .ThenInclude(m => m!.Documents)
            .Include(x => x.Invoice)
                .ThenInclude(i => i!.Payments)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        if (a == null)
        {
            return null;
        }

        var medSummary = a.MedicalRecord == null ? null : new MedicalRecordSummaryDto(
            a.MedicalRecord.MedicalRecordId,
            a.MedicalRecord.Diagnosis,
            a.MedicalRecord.Symptoms,
            a.MedicalRecord.TreatmentNotes,
            a.MedicalRecord.CreatedAt,
            a.MedicalRecord.Prescriptions.Count,
            a.MedicalRecord.Documents.Count
        );

        var invSummary = a.Invoice == null ? null : new InvoiceSummaryDto(
            a.Invoice.InvoiceId,
            a.Invoice.TotalAmount,
            a.Invoice.Status,
            a.Invoice.IssuedAt,
            a.Invoice.Payments.Sum(p => p.Amount)
        );

        return new AppointmentDetailsDto(
            a.AppointmentId,
            a.PatientId,
            a.Patient?.FullName ?? "Unknown",
            a.Patient?.User?.Email,
            a.Patient?.User?.PhoneNumber,
            a.DoctorId,
            a.Doctor?.User?.FullName ?? "Doctor",
            a.Doctor?.Specialization?.Name ?? "General",
            a.Doctor?.Location ?? "Clinic",
            a.Doctor?.ConsultationFee ?? 0,
            a.StartDateTime,
            a.EndDateTime,
            a.Status,
            a.Notes,
            a.CreatedAt,
            a.StatusHistories
                .OrderBy(h => h.ChangedAt)
                .Select(h => new StatusHistoryDto(h.HistoryId, h.OldStatus, h.NewStatus, h.ChangedByUser?.FullName ?? "System", h.ChangedAt))
                .ToList(),
            medSummary,
            invSummary
        );
    }

    public async Task<(bool Success, string? ErrorMessage, int AppointmentId)> BookAppointmentAsync(
        BookAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var utcNow = ClinicClock.UtcNow(timeProvider);
        var start = request.StartDateTime.Kind == DateTimeKind.Utc
            ? request.StartDateTime
            : request.StartDateTime.ToUniversalTime();
        if (request.EndDateTime.HasValue && request.EndDateTime.Value <= request.StartDateTime)
            return (false, "Appointment end time must be after start time.", 0);

        var cairo = ClinicClock.CairoTimeZone;
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(start, cairo);
        var appointmentDate = DateOnly.FromDateTime(localStart);
        var todayInCairo = ClinicClock.TodayInCairo(timeProvider);
        if (appointmentDate < todayInCairo)
            return (false, "Appointments cannot be booked on a day that has already passed. Please choose today or an upcoming day.", 0);
        if (start <= utcNow)
            return (false, "Appointments cannot be booked for a time that has already passed. Please select an upcoming available slot.", 0);

        var doctor = await dbContext.Doctors
            .Include(d => d.User)
            .Include(d => d.Schedules)
            .Include(d => d.DaysOff)
            .FirstOrDefaultAsync(d => d.DoctorId == request.DoctorId, cancellationToken);

        if (doctor == null || !doctor.IsApproved)
        {
            return (false, "Selected doctor was not found.", 0);
        }

        var duration = AllowedDurations.Contains(doctor.SlotDurationMinutes) ? doctor.SlotDurationMinutes : 30;
        var end = start.AddMinutes(duration);
        var localEnd = TimeZoneInfo.ConvertTimeFromUtc(end, cairo);
        // Check Doctor Days Off
        var isDayOff = doctor.DaysOff.Any(d =>
            start < d.EndDateTime && end > d.StartDateTime);

        if (isDayOff)
        {
            return (false, $"{doctor.User?.FullName ?? "The doctor"} is unavailable during this time (scheduled day off).", 0);
        }

        if (doctor.Schedules.Count > 0)
        {
            var isWithinWorkingHours = doctor.Schedules.Any(item =>
                item.AppliesTo(appointmentDate) &&
                localStart.TimeOfDay >= item.StartTime &&
                localEnd.TimeOfDay <= item.EndTime);
            if (!isWithinWorkingHours)
                return (false, "The selected time is outside the doctor's working hours.", 0);
        }

        // Check for overlapping appointments (including concurrent requests)
        var hasOverlap = await dbContext.Appointments
            .AnyAsync(a =>
                a.DoctorId == request.DoctorId &&
                a.Status != "Cancelled" && a.Status != "Rejected" &&
                start < a.EndDateTime &&
                end > a.StartDateTime,
                cancellationToken);

        if (hasOverlap)
        {
            return (false, $"{doctor.User?.FullName ?? "The doctor"} already has an appointment booked in that time window. Please select another slot.", 0);
        }

        // Patient resolution: existing or create from booking form
        Guid patientId;
        if (request.PatientId.HasValue && request.PatientId.Value != Guid.Empty)
        {
            patientId = request.PatientId.Value;
            if (!await dbContext.Patients.AnyAsync(patient => patient.Id == patientId && !patient.IsArchived, cancellationToken))
                return (false, "Patient profile was not found.", 0);
        }
        else
        {
            var pName = string.IsNullOrWhiteSpace(request.PatientName) ? "Patient Guest" : request.PatientName.Trim();
            var patient = new Patient(pName, DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-25)));

            var user = new ApplicationUser
            {
                Id = patient.Id.ToString(),
                FullName = pName,
                Email = string.IsNullOrWhiteSpace(request.PatientEmail) ? $"{patient.Id}@guest.arabclinic.com" : request.PatientEmail.Trim(),
                PhoneNumber = request.PatientPhone?.Trim(),
                UserName = string.IsNullOrWhiteSpace(request.PatientEmail) ? patient.Id.ToString() : request.PatientEmail.Trim()
            };

            patient.UserId = user.Id;
            await dbContext.Users.AddAsync(user, cancellationToken);
            await dbContext.Patients.AddAsync(patient, cancellationToken);
            patientId = patient.Id;
        }

        var appointment = new Appointment
        {
            PatientId = patientId,
            DoctorId = request.DoctorId,
            StartDateTime = start,
            EndDateTime = end,
            Status = "Scheduled",
            Notes = request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        appointment.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = null,
            NewStatus = "Scheduled",
            ChangedByUserId = string.IsNullOrWhiteSpace(request.ChangedByUserId)
                ? request.DoctorId
                : request.ChangedByUserId,
            ChangedAt = DateTime.UtcNow
        });

        // Automatically create Invoice with Doctor Consultation Fee
        appointment.Invoice = new Invoice
        {
            TotalAmount = doctor.ConsultationFee,
            Status = "Unpaid",
            IssuedAt = DateTime.UtcNow
        };

        await dbContext.Appointments.AddAsync(appointment, cancellationToken);

        // Notification for patient
        await dbContext.Notifications.AddAsync(new Notification
        {
            UserId = patientId.ToString(),
            Message = $"Your appointment with {doctor.User?.FullName ?? "Doctor"} has been scheduled for {start:MMM dd, yyyy HH:mm}.",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await dbContext.Notifications.AddAsync(new Notification
        {
            UserId = doctor.DoctorId,
            Message = $"A new appointment has been scheduled for {localStart:MMM dd, yyyy hh:mm tt}.",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return (false, "This slot was just booked. Please select another available time.", 0);
        }

        return (true, null, appointment.AppointmentId);
    }

    public async Task<bool> UpdateStatusAsync(int appointmentId, string newStatus, string changedByUserId, CancellationToken cancellationToken = default)
    {
        var app = await dbContext.Appointments
            .Include(a => a.StatusHistories)
            .Include(a => a.Invoice)
            .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId, cancellationToken);

        if (app == null)
        {
            return false;
        }

        var allowed = app.Status switch
        {
            "Pending" => new[] { "Confirmed", "Rejected", "Cancelled" },
            "Scheduled" => new[] { "Confirmed", "Completed", "Rejected", "Cancelled" },
            "Confirmed" => new[] { "Completed", "Cancelled" },
            _ => Array.Empty<string>()
        };
        if (!allowed.Contains(newStatus, StringComparer.Ordinal)) return false;
        if (!await dbContext.Users.AnyAsync(user => user.Id == changedByUserId, cancellationToken)) return false;

        var old = app.Status;
        app.Status = newStatus;
        if (newStatus is "Cancelled" or "Rejected" && app.Invoice is not null && app.Invoice.Status != "Paid")
            app.Invoice.Status = "Cancelled";

        app.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = old,
            NewStatus = newStatus,
            ChangedByUserId = string.IsNullOrWhiteSpace(changedByUserId) ? app.DoctorId : changedByUserId,
            ChangedAt = DateTime.UtcNow
        });

        dbContext.Notifications.Add(new Notification
        {
            UserId = app.PatientId.ToString(),
            Message = $"Appointment #{app.AppointmentId} status changed from {old} to {newStatus}.",
            CreatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<(bool Success, string? ErrorMessage)> RescheduleAsync(
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await dbContext.Appointments
            .Include(item => item.Doctor).ThenInclude(item => item!.Schedules)
            .Include(item => item.Doctor).ThenInclude(item => item!.DaysOff)
            .Include(item => item.StatusHistories)
            .FirstOrDefaultAsync(item => item.AppointmentId == request.AppointmentId, cancellationToken);
        if (appointment is null) return (false, "Appointment not found.");
        if (appointment.Status is "Cancelled" or "Completed" or "Rejected")
            return (false, "This appointment can no longer be rescheduled.");

        var utcNow = ClinicClock.UtcNow(timeProvider);
        var start = request.StartDateTime.Kind == DateTimeKind.Utc
            ? request.StartDateTime
            : request.StartDateTime.ToUniversalTime();
        var cairo = ClinicClock.CairoTimeZone;
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(start, cairo);
        var appointmentDate = DateOnly.FromDateTime(localStart);
        var todayInCairo = ClinicClock.TodayInCairo(timeProvider);
        if (appointmentDate < todayInCairo)
            return (false, "Appointments cannot be rescheduled to a day that has already passed. Please choose today or an upcoming day.");
        if (start <= utcNow)
            return (false, "Appointments cannot be rescheduled to a time that has already passed. Please select an upcoming available slot.");
        var doctor = appointment.Doctor;
        if (doctor is null || !doctor.IsApproved) return (false, "The selected doctor is unavailable.");
        var duration = AllowedDurations.Contains(doctor.SlotDurationMinutes)
            ? doctor.SlotDurationMinutes : 30;
        var end = start.AddMinutes(duration);
        var localEnd = TimeZoneInfo.ConvertTimeFromUtc(end, cairo);
        if (doctor.DaysOff.Any(item => start < item.EndDateTime && end > item.StartDateTime))
            return (false, "The doctor is unavailable during that time.");
        if (doctor.Schedules.Count > 0 && !doctor.Schedules.Any(item =>
                item.AppliesTo(appointmentDate) &&
                localStart.TimeOfDay >= item.StartTime &&
                localEnd.TimeOfDay <= item.EndTime))
            return (false, "The selected time is outside the doctor's working hours.");
        if (await dbContext.Appointments.AnyAsync(item =>
                item.AppointmentId != appointment.AppointmentId &&
                item.DoctorId == appointment.DoctorId &&
                item.Status != "Cancelled" && item.Status != "Rejected" &&
                start < item.EndDateTime && end > item.StartDateTime, cancellationToken))
            return (false, "That time was just booked. Choose another available slot.");

        var oldStart = appointment.StartDateTime;
        appointment.StartDateTime = start;
        appointment.EndDateTime = end;
        appointment.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = appointment.Status,
            NewStatus = appointment.Status,
            ChangedByUserId = request.ChangedByUserId,
            ChangedAt = DateTime.UtcNow
        });
        dbContext.Notifications.Add(new Notification
        {
            UserId = appointment.PatientId.ToString(),
            Message = $"Appointment #{appointment.AppointmentId} was rescheduled from {oldStart:u} to {start:u}.",
            CreatedAt = DateTime.UtcNow
        });
        dbContext.Notifications.Add(new Notification
        {
            UserId = appointment.DoctorId,
            Message = $"Appointment #{appointment.AppointmentId} was rescheduled from {oldStart:u} to {start:u}.",
            CreatedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, null);
    }

    public async Task<bool> CancelAsync(int appointmentId, string changedByUserId, CancellationToken cancellationToken = default)
    {
        return await UpdateStatusAsync(appointmentId, "Cancelled", changedByUserId, cancellationToken);
    }
}