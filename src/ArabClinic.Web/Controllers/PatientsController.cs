using System.Security.Claims;

using ArabClinic.Application.Accounts;
using ArabClinic.Application.Appointments;
using ArabClinic.Application.MedicalRecords;
using ArabClinic.Application.Patients;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Web.Models.Patients;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Web.Controllers;

[Authorize]
public sealed class PatientsController(
    IPatientService patientService,
    IAppointmentService appointmentService,
    IMedicalVisitReadService medicalVisitReadService,
    IAccountService accountService,
    ArabClinicDbContext db) : Controller
{
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var patients = await patientService.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
            patients = patients.Where(patient => patient.FullName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        ViewData["Search"] = search;
        return View(patients.Select(patient => new PatientListItemViewModel(
            patient.Id, patient.FullName, patient.DateOfBirth, patient.Gender, patient.Address, patient.Allergies)).ToArray());
    }

    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<IActionResult> Assigned(string? search, CancellationToken cancellationToken)
    {
        var doctorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(doctorId)) return Challenge();
        var patients = await patientService.GetAssignedToDoctorAsync(doctorId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
            patients = patients.Where(patient => patient.FullName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        ViewData["AssignedPatients"] = true;
        ViewData["Search"] = search;
        return View("Index", patients.Select(patient => new PatientListItemViewModel(
            patient.Id, patient.FullName, patient.DateOfBirth, patient.Gender, patient.Address, patient.Allergies)).ToArray());
    }

    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> Archived(CancellationToken cancellationToken)
    {
        var patients = await patientService.GetArchivedAsync(cancellationToken);
        return View(patients.Select(patient => new PatientListItemViewModel(
            patient.Id, patient.FullName, patient.DateOfBirth, patient.Gender, patient.Address, patient.Allergies)).ToArray());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> ResetPassword(Guid id, string newPassword, CancellationToken cancellationToken)
    {
        var userId = await db.Patients.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => item.UserId)
            .FirstOrDefaultAsync(cancellationToken);
        if (userId is null)
        {
            TempData["PatientError"] = "This patient does not have a linked login account.";
            return RedirectToAction(nameof(Index));
        }

        var result = await accountService.AdminResetPasswordAsync(userId, newPassword);
        TempData[result.Succeeded ? "PatientMessage" : "PatientError"] = result.Succeeded
            ? "The patient's password was reset and existing sessions were signed out."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var patient = await patientService.GetByIdAsync(id, cancellationToken);
        if (patient is null)
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.IsInRole(ClinicRoles.Patient) && id.ToString() != userId) return Forbid();
        if (User.IsInRole(ClinicRoles.Doctor))
        {
            var linked = await appointmentService.GetAllAsync(doctorId: userId, patientId: id, cancellationToken: cancellationToken);
            if (linked.Count == 0) return Forbid();
        }

        var appointments = await appointmentService.GetAllAsync(patientId: id, cancellationToken: cancellationToken);
        var visits = await medicalVisitReadService.GetPatientHistoryAsync(id, cancellationToken);

        return View(new PatientDetailsViewModel(
            patient.Id,
            patient.FullName,
            patient.DateOfBirth,
            patient.Gender,
            patient.Address,
            patient.Allergies,
            patient.MedicalHistory,
            appointments,
            visits));
    }

    public IActionResult MyProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out var id) ? RedirectToAction(nameof(Details), new { id }) : Challenge();
    }

    [Authorize(Roles = ClinicRoles.Admin)]
    public IActionResult Create() => View(new PatientFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> Create(PatientFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var id = await patientService.CreateAsync(
                new CreatePatientRequest(
                    model.FullName,
                    model.DateOfBirth!.Value,
                    model.Gender,
                    model.Address,
                    model.Allergies,
                    model.MedicalHistory),
                cancellationToken);

            TempData["PatientMessage"] = "Patient created successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(nameof(model.FullName), exception.Message);
            return View(model);
        }
    }

    [Authorize(Roles = ClinicRoles.Admin + "," + ClinicRoles.Patient)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        if (User.IsInRole(ClinicRoles.Patient)) return RedirectToAction("Profile", "Account");
        var patient = await patientService.GetByIdAsync(id, cancellationToken);
        if (patient is null)
        {
            return NotFound();
        }

        return View(new PatientFormViewModel
        {
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender,
            Address = patient.Address,
            Allergies = patient.Allergies,
            MedicalHistory = patient.MedicalHistory
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Admin + "," + ClinicRoles.Patient)]
    public async Task<IActionResult> Edit(Guid id, PatientFormViewModel model, CancellationToken cancellationToken)
    {
        if (User.IsInRole(ClinicRoles.Patient)) return RedirectToAction("Profile", "Account");
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var updated = await patientService.UpdateAsync(
                id,
                new UpdatePatientRequest(
                    model.FullName,
                    model.DateOfBirth!.Value,
                    model.Gender,
                    model.Address,
                    model.Allergies,
                    model.MedicalHistory),
                cancellationToken);

            if (!updated)
            {
                return NotFound();
            }

            TempData["PatientMessage"] = "Patient updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(nameof(model.FullName), exception.Message);
            return View(model);
        }
    }

    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var patient = await patientService.GetByIdAsync(id, cancellationToken);
        return patient is null
            ? NotFound()
            : View(new PatientDetailsViewModel(patient.Id, patient.FullName, patient.DateOfBirth, patient.Gender, patient.Address, patient.Allergies, patient.MedicalHistory));
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken)
    {
        var archived = await patientService.DeleteAsync(id, cancellationToken);
        if (!archived) return NotFound();
        await accountService.SetAccountEnabledAsync(id.ToString(), false);
        TempData["PatientMessage"] = "Patient archived successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        var restored = await patientService.RestoreAsync(id, cancellationToken);
        if (!restored)
        {
            return NotFound();
        }

        await accountService.SetAccountEnabledAsync(id.ToString(), true);

        TempData["PatientMessage"] = "Patient restored successfully.";
        return RedirectToAction(nameof(Archived));
    }
}
