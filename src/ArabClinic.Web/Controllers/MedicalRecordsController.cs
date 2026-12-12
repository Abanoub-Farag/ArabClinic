using System.Security.Claims;

using ArabClinic.Application.Appointments;
using ArabClinic.Application.Doctors;
using ArabClinic.Application.MedicalRecords;
using ArabClinic.Application.Patients;
using ArabClinic.Domain.Users;
using ArabClinic.Web.Models.MedicalRecords;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ArabClinic.Web.Controllers;

[Authorize]
public sealed class MedicalRecordsController(
    IMedicalRecordService medicalRecordService,
    IAppointmentService appointmentService,
    IMedicalVisitReadService medicalVisitReadService,
    IMedicalVisitWriteService medicalVisitWriteService,
    IPatientService patientService,
    IDoctorService doctorService) : Controller
{
    [Authorize(Roles = ClinicRoles.ClinicalStaff)]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        IReadOnlyList<PatientDto> patients;
        if (User.IsInRole(ClinicRoles.Doctor))
        {
            var doctorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(doctorId)) return Challenge();
            patients = await patientService.GetAssignedToDoctorAsync(doctorId, cancellationToken);
        }
        else
        {
            patients = await patientService.GetAllAsync(cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(search))
            patients = patients.Where(item => item.FullName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        ViewData["Search"] = search;
        return View(patients);
    }

    public async Task<IActionResult> VisitDetails(int id, CancellationToken cancellationToken)
    {
        var visit = await medicalVisitReadService.GetByIdAsync(id, cancellationToken);
        if (visit is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var allowed = User.IsInRole(ClinicRoles.Admin)
            || (User.IsInRole(ClinicRoles.Doctor) && visit.DoctorId == userId)
            || (User.IsInRole(ClinicRoles.Patient) && visit.PatientId.ToString() == userId);
        return allowed ? View(visit) : Forbid();
    }

    [Authorize(Roles = ClinicRoles.ClinicalStaff)]
    public async Task<IActionResult> CreateVisit(Guid? patientId, CancellationToken cancellationToken)
    {
        var model = new CreateMedicalVisitViewModel
        {
            PatientId = patientId ?? Guid.Empty,
            VisitDate = DateTime.Now
        };
        await PopulateVisitOptionsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.ClinicalStaff)]
    public async Task<IActionResult> CreateVisit(CreateMedicalVisitViewModel model, CancellationToken cancellationToken)
    {
        if (User.IsInRole(ClinicRoles.Doctor)) model.DoctorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        if (!ModelState.IsValid)
        {
            await PopulateVisitOptionsAsync(model, cancellationToken);
            return View(model);
        }

        var result = await medicalVisitWriteService.CreateAsync(
            new CreateMedicalVisitRequest(model.PatientId, model.DoctorId, model.AppointmentId, model.VisitDate,
                model.Summary, model.Diagnosis, model.Symptoms, model.TreatmentNotes, model.FollowUpNotes),
            cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not save visit.");
            await PopulateVisitOptionsAsync(model, cancellationToken);
            return View(model);
        }

        TempData["RecordSuccess"] = "Clinical visit recorded successfully.";
        return RedirectToAction(nameof(VisitDetails), new { id = result.MedicalVisitId });
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var record = await medicalRecordService.GetByIdAsync(id, cancellationToken);
        if (record == null)
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var allowed = User.IsInRole(ClinicRoles.Admin)
            || (User.IsInRole(ClinicRoles.Patient) && record.PatientId.ToString() == userId)
            || (User.IsInRole(ClinicRoles.Doctor) && (await appointmentService.GetByIdAsync(record.AppointmentId, cancellationToken))?.DoctorId == userId);
        if (!allowed) return Forbid();

        return View(record);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.ClinicalStaff)]
    [RequestSizeLimit(10_485_760)]
    public async Task<IActionResult> UploadDocument(int id, IFormFile file, CancellationToken cancellationToken)
    {
        var record = await medicalRecordService.GetByIdAsync(id, cancellationToken);
        if (record is null) return NotFound();
        var appointment = await appointmentService.GetByIdAsync(record.AppointmentId, cancellationToken);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.IsInRole(ClinicRoles.Doctor) && appointment?.DoctorId != userId) return Forbid();
        if (file is null || file.Length == 0 || file.Length > 10_485_760)
        {
            TempData["RecordError"] = "Choose a document smaller than 10 MB.";
            return RedirectToAction(nameof(Details), new { id });
        }
        await using var stream = file.OpenReadStream();
        var result = await medicalRecordService.AddDocumentAsync(
            id, file.FileName, file.ContentType, stream, cancellationToken);
        TempData[result.Success ? "RecordSuccess" : "RecordError"] =
            result.Success ? "Document uploaded." : result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadDocument(int recordId, int documentId, CancellationToken cancellationToken)
    {
        var record = await medicalRecordService.GetByIdAsync(recordId, cancellationToken);
        if (record is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var appointment = await appointmentService.GetByIdAsync(record.AppointmentId, cancellationToken);
        var allowed = User.IsInRole(ClinicRoles.Admin)
            || (User.IsInRole(ClinicRoles.Patient) && record.PatientId.ToString() == userId)
            || (User.IsInRole(ClinicRoles.Doctor) && appointment?.DoctorId == userId);
        if (!allowed) return Forbid();
        var document = record.Documents.FirstOrDefault(item => item.DocumentId == documentId);
        if (document is null) return NotFound();
        var stream = await medicalRecordService.OpenDocumentAsync(document.StorageKey, cancellationToken);
        return stream is null ? NotFound() : File(stream, document.ContentType, document.FileName);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.ClinicalStaff)]
    public async Task<IActionResult> DeleteDocument(int recordId, int documentId, CancellationToken cancellationToken)
    {
        var record = await medicalRecordService.GetByIdAsync(recordId, cancellationToken);
        if (record is null) return NotFound();
        var appointment = await appointmentService.GetByIdAsync(record.AppointmentId, cancellationToken);
        if (User.IsInRole(ClinicRoles.Doctor) && appointment?.DoctorId != User.FindFirstValue(ClaimTypes.NameIdentifier)) return Forbid();
        TempData[await medicalRecordService.DeleteDocumentAsync(recordId, documentId, cancellationToken) ? "RecordSuccess" : "RecordError"] = "Document removal completed.";
        return RedirectToAction(nameof(Details), new { id = recordId });
    }

    public async Task<IActionResult> PrintPrescription(int id, CancellationToken cancellationToken)
    {
        var record = await medicalRecordService.GetByIdAsync(id, cancellationToken);
        if (record is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var appointment = await appointmentService.GetByIdAsync(record.AppointmentId, cancellationToken);
        var allowed = User.IsInRole(ClinicRoles.Admin)
            || (User.IsInRole(ClinicRoles.Patient) && record.PatientId.ToString() == userId)
            || (User.IsInRole(ClinicRoles.Doctor) && appointment?.DoctorId == userId);
        return allowed ? View(record) : Forbid();
    }

    public async Task<IActionResult> ByAppointment(int appointmentId, CancellationToken cancellationToken)
    {
        var appointment = await appointmentService.GetByIdAsync(appointmentId, cancellationToken);
        if (appointment is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var allowed = User.IsInRole(ClinicRoles.Admin)
            || (User.IsInRole(ClinicRoles.Patient) && appointment.PatientId.ToString() == userId)
            || (User.IsInRole(ClinicRoles.Doctor) && appointment.DoctorId == userId);
        if (!allowed) return Forbid();

        var record = await medicalRecordService.GetByAppointmentIdAsync(appointmentId, cancellationToken);
        if (record == null)
        {
            return User.IsInRole(ClinicRoles.ClinicalStaff)
                ? RedirectToAction(nameof(Create), new { appointmentId })
                : NotFound();
        }

        return View(nameof(Details), record);
    }

    [Authorize(Roles = ClinicRoles.ClinicalStaff)]
    public async Task<IActionResult> Create(int appointmentId, CancellationToken cancellationToken)
    {
        var app = await appointmentService.GetByIdAsync(appointmentId, cancellationToken);
        if (app == null)
        {
            return NotFound();
        }
        if (User.IsInRole(ClinicRoles.Doctor) && app.DoctorId != User.FindFirstValue(ClaimTypes.NameIdentifier)) return Forbid();

        ViewBag.Appointment = app;
        return View(new CreateMedicalRecordViewModel { AppointmentId = appointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.ClinicalStaff)]
    public async Task<IActionResult> Create(CreateMedicalRecordViewModel model, CancellationToken cancellationToken)
    {
        var target = await appointmentService.GetByIdAsync(model.AppointmentId, cancellationToken);
        if (target is null) return NotFound();
        if (User.IsInRole(ClinicRoles.Doctor) && target.DoctorId != User.FindFirstValue(ClaimTypes.NameIdentifier)) return Forbid();
        if (!ModelState.IsValid)
        {
            var app = await appointmentService.GetByIdAsync(model.AppointmentId, cancellationToken);
            ViewBag.Appointment = app;
            return View(model);
        }

        var items = model.PrescriptionItems
            .Where(item => !string.IsNullOrWhiteSpace(item.MedicationName))
            .Select(item => new CreatePrescriptionItemRequest(
                item.MedicationName!, item.Dosage ?? "1 tablet", item.Frequency ?? "Daily", item.Duration ?? "30 days"))
            .ToList();

        var request = new CreateMedicalRecordRequest(
            model.AppointmentId,
            model.Diagnosis,
            model.Symptoms,
            model.TreatmentNotes,
            items
        );

        var (success, errorMessage, medicalRecordId) = await medicalRecordService.CreateAsync(request, cancellationToken);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Could not create medical record.");
            var app = await appointmentService.GetByIdAsync(model.AppointmentId, cancellationToken);
            ViewBag.Appointment = app;
            return View(model);
        }

        TempData["RecordSuccess"] = "Medical record and prescription created successfully.";
        return RedirectToAction(nameof(Details), new { id = medicalRecordId });
    }

    private async Task PopulateVisitOptionsAsync(CreateMedicalVisitViewModel model, CancellationToken cancellationToken)
    {
        var patients = await patientService.GetAllAsync(cancellationToken);
        var doctors = await doctorService.GetAllAsync(cancellationToken: cancellationToken);
        model.PatientOptions = patients.Select(patient => new SelectListItem(patient.FullName, patient.Id.ToString())).ToList();
        model.DoctorOptions = doctors.Select(doctor => new SelectListItem(doctor.FullName, doctor.DoctorId)).ToList();
    }
}
