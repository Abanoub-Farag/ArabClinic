using System.Globalization;
using System.Security.Claims;

using ArabClinic.Application.Accounts;
using ArabClinic.Application.Doctors;
using ArabClinic.Application.Specializations;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Web.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class AdminDoctorsController(
    IAdminDoctorService admin,
    ISpecializationService specializations,
    IAccountService accounts,
    IDoctorImageStorage doctorImageStorage,
    ArabClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, bool? active, CancellationToken cancellationToken)
    {
        var doctors = await admin.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            doctors = doctors.Where(item => item.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.SpecializationName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
        }
        if (active.HasValue) doctors = doctors.Where(item => item.IsApproved == active.Value).ToArray();
        ViewData["Search"] = search;
        ViewData["Active"] = active;
        return View(doctors);
    }
    public async Task<IActionResult> ChangeRequests(CancellationToken cancellationToken) => View(await db.DoctorProfileChangeRequests.AsNoTracking().Where(x => x.Status == "Pending").OrderBy(x => x.RequestedAt).ToListAsync(cancellationToken));
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> ReviewChange(int id, bool approve, string? notes, CancellationToken ct) { var request = await db.DoctorProfileChangeRequests.FindAsync([id], ct); if (request is null || request.Status != "Pending") return NotFound(); if (approve) { var doctor = await db.Doctors.FindAsync([request.DoctorId], ct); if (doctor is null) return NotFound(); doctor.SpecializationId = request.RequestedSpecializationId; doctor.ConsultationFee = request.RequestedConsultationFee; } request.Status = approve ? "Approved" : "Rejected"; request.ReviewNotes = notes; request.ReviewedAt = DateTime.UtcNow; db.AuditLogs.Add(new ArabClinic.Domain.Common.AuditLog { UserId = User.FindFirstValue(ClaimTypes.NameIdentifier), Action = request.Status, EntityType = "DoctorProfileChangeRequest", EntityId = id.ToString(CultureInfo.InvariantCulture), Details = notes }); await db.SaveChangesAsync(ct); return RedirectToAction(nameof(ChangeRequests)); }
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new DoctorAdminViewModel(); await Populate(model, cancellationToken); return View(model);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DoctorAdminViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await admin.CreateAsync(new CreateDoctorRequest(model.FullName, model.Email, model.PhoneNumber, model.Password,
                model.SpecializationId, model.ConsultationFee, model.Location, model.SlotDurationMinutes), cancellationToken);
            if (result.Success) return RedirectToAction(nameof(Index));
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
        }
        await Populate(model, cancellationToken); return View(model);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(string id, bool active, CancellationToken cancellationToken)
    {
        if (!await admin.SetActiveAsync(id, active, cancellationToken)) return NotFound();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id, string newPassword, CancellationToken cancellationToken)
    {
        if (!await db.Doctors.AsNoTracking().AnyAsync(item => item.DoctorId == id, cancellationToken)) return NotFound();
        var result = await accounts.AdminResetPasswordAsync(id, newPassword);
        TempData[result.Succeeded ? "AdminDoctorSuccess" : "AdminDoctorError"] = result.Succeeded
            ? "The doctor's password was reset and existing sessions were signed out."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(5_242_880)]
    public async Task<IActionResult> UploadImage(string id, IFormFile image, CancellationToken cancellationToken)
    {
        var doctor = await db.Doctors.FindAsync([id], cancellationToken);
        if (doctor is null) return NotFound();
        if (image is null || image.Length is <= 0 or > 5_000_000)
        {
            TempData["AdminDoctorError"] = "Choose an image smaller than 5 MB.";
            return RedirectToAction(nameof(Index));
        }
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
        {
            TempData["AdminDoctorError"] = "Doctor photos must be JPG, PNG, or WebP files.";
            return RedirectToAction(nameof(Index));
        }
        var oldPath = doctor.ImagePath;
        await using var stream = image.OpenReadStream();
        doctor.ImagePath = await doctorImageStorage.SaveAsync(stream, extension, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await doctorImageStorage.DeleteAsync(oldPath, cancellationToken);
        TempData["AdminDoctorSuccess"] = "Doctor photo updated.";
        return RedirectToAction(nameof(Index));
    }
    private async Task Populate(DoctorAdminViewModel model, CancellationToken token) => model.Specializations =
        (await specializations.GetAllAsync(token)).Select(item => new SelectListItem(
            item.Name, item.SpecializationId.ToString(CultureInfo.InvariantCulture))).ToList();
}
