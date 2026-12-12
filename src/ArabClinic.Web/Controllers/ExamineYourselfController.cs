using System.Security.Claims;

using ArabClinic.Application.ClinicSettings;
using ArabClinic.Application.Triage;
using ArabClinic.Domain.MedicalRecords;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Web.Controllers;

[Authorize(Roles = ClinicRoles.Patient)]
public sealed class ExamineYourselfController(
    ISymptomAssessmentService assessmentService,
    IClinicSettingsService clinicSettingsService,
    ArabClinicDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await clinicSettingsService.GetAsync(cancellationToken);
        return View(new SymptomAssessmentViewModel { AiExaminationAvailable = settings.AiExaminationEnabled });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SymptomAssessmentViewModel model, CancellationToken cancellationToken)
    {
        var settings = await clinicSettingsService.GetAsync(cancellationToken);
        model.AiExaminationAvailable = settings.AiExaminationEnabled;
        if (!ModelState.IsValid) return View(model);
        var culture = HttpContext.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture.Name ?? "en-US";
        model.Result = await assessmentService.AssessAsync(new SymptomAssessmentRequest(
            model.Symptoms.Trim(), model.Duration.Trim(), model.Severity,
            model.ExistingConditions?.Trim(), model.HasEmergencyWarningSigns,
            model.AllowArtificialIntelligence && settings.AiExaminationEnabled, culture), cancellationToken);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var patientId = await db.Patients.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Select(item => (Guid?)item.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (patientId.HasValue)
        {
            db.SymptomAssessmentRecords.Add(new SymptomAssessmentRecord
            {
                PatientId = patientId.Value,
                SuggestedSpecialization = model.Result.SuggestedSpecialization,
                PossibleCondition = model.Result.PossibleCondition,
                Guidance = model.Result.Guidance,
                SeekEmergencyCare = model.Result.SeekEmergencyCare,
                UsedArtificialIntelligence = model.Result.UsedArtificialIntelligence
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        return View(model);
    }
}