using System.Globalization;
using System.Security.Claims;

using ArabClinic.Application.Accounts;
using ArabClinic.Application.Appointments;
using ArabClinic.Application.Doctors;
using ArabClinic.Application.Specializations;
using ArabClinic.Domain.Common;
using ArabClinic.Domain.Users;
using ArabClinic.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ArabClinic.Web.Controllers;

[Authorize]
public sealed class AppointmentsController(
    IAppointmentService appointmentService,
    IAvailabilityService availabilityService,
    IDoctorService doctorService,
    ISpecializationService specializationService,
    ArabClinic.Application.Patients.IPatientService patientService,
    IAccountService accountService,
    TimeProvider? timeProvider = null) : Controller
{
    [HttpGet]
    [Authorize(Roles = ClinicRoles.Patient + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> AvailableSlots(string doctorId, DateOnly date, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(doctorId) || date < ClinicTime.TodayInCairo(timeProvider))
            return Json(Array.Empty<AvailableSlotDto>());
        return Json(await availabilityService.GetAvailableSlotsAsync(doctorId, date, cancellationToken));
    }

    public async Task<IActionResult> Index(string? status, CancellationToken cancellationToken)
    {
        ViewData["CurrentStatus"] = status ?? "All";
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? patientId = User.IsInRole(ClinicRoles.Patient) && Guid.TryParse(userId, out var parsed) ? parsed : null;
        var doctorId = User.IsInRole(ClinicRoles.Doctor) ? userId : null;
        var appointments = await appointmentService.GetAllAsync(status, doctorId, patientId, cancellationToken);
        return View(appointments);
    }

    public async Task<IActionResult> Calendar(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? patientId = User.IsInRole(ClinicRoles.Patient) && Guid.TryParse(userId, out var parsed) ? parsed : null;
        var doctorId = User.IsInRole(ClinicRoles.Doctor) ? userId : null;
        return View(await appointmentService.GetAllAsync(doctorId: doctorId, patientId: patientId, cancellationToken: cancellationToken));
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var appointment = await appointmentService.GetByIdAsync(id, cancellationToken);
        if (appointment == null)
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var ownsAppointment = User.IsInRole(ClinicRoles.Admin)
            || (User.IsInRole(ClinicRoles.Doctor) && appointment.DoctorId == userId)
            || (User.IsInRole(ClinicRoles.Patient) && appointment.PatientId.ToString() == userId);
        if (!ownsAppointment) return Forbid();

        return View(appointment);
    }

    [Authorize(Roles = ClinicRoles.Patient + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> Create(string? doctorId, int? specializationId, CancellationToken cancellationToken)
    {
        var today = ClinicTime.TodayInCairo(timeProvider);
        var model = new AppointmentViewModel
        {
            DoctorId = doctorId ?? string.Empty,
            PreferredDate = today,
            SpecializationId = specializationId,
            PreferredTime = new TimeSpan(10, 0, 0),
            MinDateValue = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        if (User.IsInRole(ClinicRoles.Patient))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userId, out var patientId))
            {
                var patient = await patientService.GetByIdAsync(patientId, cancellationToken);
                if (patient is not null)
                {
                    model.PatientId = patient.Id;
                    model.FullName = patient.FullName;
                }
                var account = string.IsNullOrWhiteSpace(userId) ? null : await accountService.GetProfileAsync(userId);
                if (account is not null)
                {
                    model.FullName = account.FullName;
                    model.Email = account.Email;
                    model.Phone = account.PhoneNumber ?? string.Empty;
                }
            }
        }

        await PopulateDropdownsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Patient + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> Create(AppointmentViewModel model, CancellationToken cancellationToken)
    {
        var today = ClinicTime.TodayInCairo(timeProvider);
        var utcNow = ClinicTime.UtcNow(timeProvider);
        model.MinDateValue = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (User.IsInRole(ClinicRoles.Admin))
        {
            ModelState.Remove(nameof(model.FullName));
            ModelState.Remove(nameof(model.Email));
            ModelState.Remove(nameof(model.Phone));
        }

        if (model.PreferredDate.HasValue && model.PreferredDate.Value < today)
        {
            ModelState.AddModelError(nameof(model.PreferredDate),
                "Appointments cannot be booked on a day that has already passed. Please choose today or an upcoming day.");
        }

        DateTime startDateTime = default;
        if (model.PreferredDate.HasValue && model.PreferredTime.HasValue)
        {
            var timeOnly = TimeOnly.FromTimeSpan(model.PreferredTime.Value);
            startDateTime = ClinicTime.CairoDateAndTimeToUtc(model.PreferredDate.Value, timeOnly);
            if (model.PreferredDate.Value >= today && startDateTime <= utcNow)
            {
                ModelState.AddModelError(nameof(model.PreferredTime),
                    "Appointments cannot be booked for a time that has already passed. Please select an upcoming available slot.");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, cancellationToken);
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid patientId;
        if (User.IsInRole(ClinicRoles.Admin))
        {
            if (!model.PatientId.HasValue || model.PatientId == Guid.Empty)
            {
                ModelState.AddModelError(nameof(model.PatientId), "Choose a patient.");
                await PopulateDropdownsAsync(model, cancellationToken);
                return View(model);
            }
            patientId = model.PatientId.Value;
        }
        else if (!Guid.TryParse(userId, out patientId)) return Challenge();

        var request = new BookAppointmentRequest(
            patientId,
            model.FullName,
            model.Email,
            model.Phone,
            model.DoctorId,
            startDateTime,
            null,
            model.Notes,
            userId
        );

        var (success, errorMessage, appointmentId) = await appointmentService.BookAppointmentAsync(request, cancellationToken);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Could not schedule appointment.");
            await PopulateDropdownsAsync(model, cancellationToken);
            return View(model);
        }

        TempData["AppointmentSuccess"] = "Your appointment has been successfully scheduled! You can view details below.";
        return RedirectToAction(nameof(Details), new { id = appointmentId });
    }

    [HttpGet]
    [Authorize(Roles = ClinicRoles.Patient + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> Reschedule(int id, CancellationToken cancellationToken)
    {
        var appointment = await appointmentService.GetByIdAsync(id, cancellationToken);
        if (appointment is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.IsInRole(ClinicRoles.Patient) && appointment.PatientId.ToString() != userId) return Forbid();
        if (User.IsInRole(ClinicRoles.Patient) && appointment.StartDateTime <= DateTime.UtcNow.AddHours(24))
        {
            TempData["AppointmentError"] = "Appointments can only be rescheduled at least 24 hours in advance.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (appointment.Status is "Cancelled" or "Completed" or "Rejected") return BadRequest();
        var local = ClinicTime.UtcToCairoLocal(appointment.StartDateTime);
        var today = ClinicTime.TodayInCairo(timeProvider);
        return View(new RescheduleAppointmentViewModel
        {
            AppointmentId = id,
            DoctorId = appointment.DoctorId,
            DoctorName = appointment.DoctorName,
            Date = DateOnly.FromDateTime(local),
            Time = local.TimeOfDay,
            MinDateValue = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Patient + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> Reschedule(RescheduleAppointmentViewModel model, CancellationToken cancellationToken)
    {
        var appointment = await appointmentService.GetByIdAsync(model.AppointmentId, cancellationToken);
        if (appointment is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (User.IsInRole(ClinicRoles.Patient) && appointment.PatientId.ToString() != userId) return Forbid();
        var today = ClinicTime.TodayInCairo(timeProvider);
        var utcNow = ClinicTime.UtcNow(timeProvider);
        model.DoctorId = appointment.DoctorId;
        model.DoctorName = appointment.DoctorName;
        model.MinDateValue = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (model.Date.HasValue && model.Date.Value < today)
        {
            ModelState.AddModelError(nameof(model.Date),
                "Appointments cannot be rescheduled to a day that has already passed. Please choose today or an upcoming day.");
        }

        DateTime utc = default;
        if (model.Date.HasValue && model.Time.HasValue)
        {
            utc = ClinicTime.CairoDateAndTimeToUtc(model.Date.Value, TimeOnly.FromTimeSpan(model.Time.Value));
            if (model.Date.Value >= today && utc <= utcNow)
            {
                ModelState.AddModelError(nameof(model.Time),
                    "Appointments cannot be rescheduled to a time that has already passed. Please select an upcoming available slot.");
            }
        }

        if (!ModelState.IsValid) return View(model);
        var result = await appointmentService.RescheduleAsync(
            new RescheduleAppointmentRequest(model.AppointmentId, utc, userId), cancellationToken);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Unable to reschedule appointment.");
            return View(model);
        }
        TempData["AppointmentSuccess"] = "Appointment rescheduled successfully.";
        return RedirectToAction(nameof(Details), new { id = model.AppointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Patient + "," + ClinicRoles.Doctor + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var appointment = await appointmentService.GetByIdAsync(id, cancellationToken);
        if (appointment is null) return NotFound();
        if (User.IsInRole(ClinicRoles.Patient) && appointment.PatientId.ToString() != userId) return Forbid();
        if (User.IsInRole(ClinicRoles.Doctor) && appointment.DoctorId != userId) return Forbid();
        if (User.IsInRole(ClinicRoles.Patient) && appointment.StartDateTime <= DateTime.UtcNow.AddHours(24))
        {
            TempData["AppointmentError"] = "Appointments can only be cancelled at least 24 hours in advance.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var success = await appointmentService.CancelAsync(id, userId, cancellationToken);
        if (!success)
        {
            TempData["AppointmentError"] = "Unable to cancel appointment.";
        }
        else
        {
            TempData["AppointmentSuccess"] = "Appointment has been cancelled.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Doctor + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var appointment = await appointmentService.GetByIdAsync(id, cancellationToken);
        if (appointment is null) return NotFound();
        if (User.IsInRole(ClinicRoles.Doctor) && appointment.DoctorId != userId) return Forbid();
        var success = await appointmentService.UpdateStatusAsync(id, "Completed", userId, cancellationToken);
        if (!success)
        {
            TempData["AppointmentError"] = "Unable to update status.";
        }
        else
        {
            TempData["AppointmentSuccess"] = "Appointment marked as completed.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Doctor + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> ChangeStatus(int id, string status, CancellationToken cancellationToken)
    {
        if (status is not ("Confirmed" or "Rejected")) return BadRequest();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var appointment = await appointmentService.GetByIdAsync(id, cancellationToken);
        if (appointment is null) return NotFound();
        if (User.IsInRole(ClinicRoles.Doctor) && appointment.DoctorId != userId) return Forbid();
        var success = await appointmentService.UpdateStatusAsync(id, status, userId, cancellationToken);
        TempData[success ? "AppointmentSuccess" : "AppointmentError"] = success
            ? $"Appointment {status.ToLowerInvariant()}." : "That status change is not allowed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateDropdownsAsync(AppointmentViewModel model, CancellationToken cancellationToken)
    {
        var doctors = await doctorService.GetAllAsync(cancellationToken: cancellationToken);
        var specializations = await specializationService.GetAllAsync(cancellationToken);

        model.DoctorOptions = doctors.Select(d => new SelectListItem
        {
            Value = d.DoctorId,
            Text = $"{d.FullName} - {d.SpecializationName} ({d.ConsultationFee:C0})",
            Selected = d.DoctorId == model.DoctorId
        }).ToList();

        model.DoctorChoices = doctors.Select(d => new AppointmentDoctorOption(
            d.DoctorId,
            d.FullName,
            d.SpecializationName,
            d.ConsultationFee,
            d.SpecializationId,
            d.DoctorId == model.DoctorId)).ToList();

        model.SpecializationOptions = specializations.Select(s => new SelectListItem
        {
            Value = s.SpecializationId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Text = s.Name,
            Selected = s.SpecializationId == model.SpecializationId
        }).ToList();

        if (User.IsInRole(ClinicRoles.Admin))
        {
            var patients = await patientService.GetAllAsync(cancellationToken);
            model.PatientOptions = patients.Select(item => new SelectListItem(
                item.FullName, item.Id.ToString(), item.Id == model.PatientId)).ToList();
        }
    }
}
