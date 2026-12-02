using System.Security.Claims;

using ArabClinic.Application.Appointments;
using ArabClinic.Application.Doctors;
using ArabClinic.Application.Specializations;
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
    ArabClinic.Application.Patients.IPatientService patientService) : Controller
{
    [HttpGet]
    [Authorize(Roles = ClinicRoles.Patient + "," + ClinicRoles.Admin)]
    public async Task<IActionResult> AvailableSlots(string doctorId, DateOnly date, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(doctorId)) return Json(Array.Empty<AvailableSlotDto>());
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
    public async Task<IActionResult> Create(string? doctorId, CancellationToken cancellationToken)
    {
        var model = new AppointmentViewModel
        {
            DoctorId = doctorId ?? string.Empty,
            PreferredDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            PreferredTime = new TimeSpan(10, 0, 0)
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
        if (User.IsInRole(ClinicRoles.Admin))
        {
            ModelState.Remove(nameof(model.FullName));
            ModelState.Remove(nameof(model.Email));
            ModelState.Remove(nameof(model.Phone));
        }
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, cancellationToken);
            return View(model);
        }

        var timeOnly = TimeOnly.FromTimeSpan(model.PreferredTime!.Value);
        var localStart = DateTime.SpecifyKind(model.PreferredDate!.Value.ToDateTime(timeOnly), DateTimeKind.Unspecified);
        var cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var startDateTime = TimeZoneInfo.ConvertTimeToUtc(localStart, cairo);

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
        var cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var local = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(appointment.StartDateTime, DateTimeKind.Utc), cairo);
        return View(new RescheduleAppointmentViewModel
        {
            AppointmentId = id,
            DoctorId = appointment.DoctorId,
            DoctorName = appointment.DoctorName,
            Date = DateOnly.FromDateTime(local),
            Time = local.TimeOfDay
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
        model.DoctorId = appointment.DoctorId;
        model.DoctorName = appointment.DoctorName;
        if (!ModelState.IsValid) return View(model);
        var local = DateTime.SpecifyKind(
            model.Date!.Value.ToDateTime(TimeOnly.FromTimeSpan(model.Time!.Value)), DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(local, TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"));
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

        model.DepartmentOptions = specializations.Select(s => new SelectListItem
        {
            Value = s.Name,
            Text = s.Name,
            Selected = s.Name == model.Department
        }).ToList();

        if (User.IsInRole(ClinicRoles.Admin))
        {
            var patients = await patientService.GetAllAsync(cancellationToken);
            model.PatientOptions = patients.Select(item => new SelectListItem(
                item.FullName, item.Id.ToString(), item.Id == model.PatientId)).ToList();
        }
    }
}