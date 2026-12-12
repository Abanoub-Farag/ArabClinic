using ArabClinic.Application.ClinicSettings;
using ArabClinic.Domain.Users;
using ArabClinic.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArabClinic.Web.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class ClinicSettingsController(IClinicSettingsService service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var item = await service.GetAsync(cancellationToken);
        return View(new ClinicSettingsViewModel { ClinicName = item.ClinicName, ContactEmail = item.ContactEmail, Phone = item.Phone, Address = item.Address, OpeningHours = item.OpeningHours, RequireEmailConfirmation = item.RequireEmailConfirmation, AiExaminationEnabled = item.AiExaminationEnabled });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ClinicSettingsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        await service.UpdateAsync(new ClinicSettingsDto(model.ClinicName, model.ContactEmail, model.Phone, model.Address, model.OpeningHours, model.RequireEmailConfirmation, model.AiExaminationEnabled), cancellationToken);
        TempData["SettingsMessage"] = "Clinic settings saved.";
        return RedirectToAction(nameof(Index));
    }
}