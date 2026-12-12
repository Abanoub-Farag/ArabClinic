using System.Security.Claims;

using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Web.Controllers;

[Authorize]
public sealed class DashboardController(ArabClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var role = User.IsInRole(ClinicRoles.Admin)
            ? ClinicRoles.Admin
            : User.IsInRole(ClinicRoles.Doctor) ? ClinicRoles.Doctor : ClinicRoles.Patient;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var today = DateTime.UtcNow.Date;
        DashboardViewModel model;
        if (role == ClinicRoles.Admin)
        {
            model = new(role,
                await db.Patients.CountAsync(item => !item.IsArchived, cancellationToken),
                await db.Doctors.CountAsync(item => item.IsApproved, cancellationToken),
                await db.Appointments.CountAsync(item => item.StartDateTime >= today && item.StartDateTime < today.AddDays(1) && item.Status != "Cancelled" && item.Status != "Rejected", cancellationToken),
                await db.Invoices.Where(item => item.Status != "Paid" && item.Status != "Cancelled").Select(item => item.TotalAmount - item.Payments.Sum(payment => payment.Amount)).SumAsync(cancellationToken),
                "Active patients", "Active doctors", "Appointments today", "Outstanding billing");
        }
        else if (role == ClinicRoles.Doctor)
        {
            model = new(role,
                await db.Appointments.CountAsync(item => item.DoctorId == userId && item.StartDateTime >= today && item.StartDateTime < today.AddDays(1) && item.Status != "Cancelled" && item.Status != "Rejected", cancellationToken),
                await db.Appointments.CountAsync(item => item.DoctorId == userId && item.Status == "Pending", cancellationToken),
                await db.Appointments.Where(item => item.DoctorId == userId && item.Status != "Cancelled" && item.Status != "Rejected").Select(item => item.PatientId).Distinct().CountAsync(cancellationToken),
                0,
                "Appointments today", "Awaiting confirmation", "Assigned patients", "Clinical workspace");
        }
        else
        {
            var patientId = await db.Patients.AsNoTracking()
                .Where(item => item.UserId == userId)
                .Select(item => (Guid?)item.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (!patientId.HasValue) return Challenge();
            var lastVisit = await db.MedicalVisits.AsNoTracking()
                .Where(item => item.PatientId == patientId.Value)
                .OrderByDescending(item => item.VisitDate)
                .Select(item => new { item.VisitDate, item.Diagnosis, item.Summary })
                .FirstOrDefaultAsync(cancellationToken);
            var lastMedicalRecord = await db.MedicalRecords.AsNoTracking()
                .Where(item => item.Appointment!.PatientId == patientId.Value)
                .OrderByDescending(item => item.Appointment!.StartDateTime)
                .Select(item => new { Date = item.Appointment!.StartDateTime, item.Diagnosis })
                .FirstOrDefaultAsync(cancellationToken);
            var lastCompletedAppointment = await db.Appointments.AsNoTracking()
                .Where(item => item.PatientId == patientId.Value && item.Status == "Completed")
                .OrderByDescending(item => item.StartDateTime)
                .Select(item => (DateTime?)item.StartDateTime)
                .FirstOrDefaultAsync(cancellationToken);
            var upcoming = await db.Appointments.AsNoTracking()
                .Where(item => item.PatientId == patientId.Value && item.StartDateTime >= DateTime.UtcNow &&
                    item.Status != "Cancelled" && item.Status != "Rejected")
                .OrderBy(item => item.StartDateTime)
                .Select(item => new { item.StartDateTime, DoctorName = item.Doctor!.User!.FullName })
                .FirstOrDefaultAsync(cancellationToken);
            var recentAssessment = await db.SymptomAssessmentRecords.AsNoTracking()
                .Where(item => item.PatientId == patientId.Value)
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => new { item.SuggestedSpecialization, item.PossibleCondition, item.CreatedAt })
                .FirstOrDefaultAsync(cancellationToken);
            var lastCheckupDate = new DateTime?[]
            {
                lastVisit?.VisitDate,
                lastMedicalRecord?.Date,
                lastCompletedAppointment
            }.Where(item => item.HasValue).Max();
            var patientInsights = new PatientDashboardInsights(
                lastCheckupDate,
                lastCheckupDate.HasValue ? Math.Max(0, (DateTime.UtcNow.Date - lastCheckupDate.Value.Date).Days) : null,
                upcoming?.StartDateTime,
                upcoming?.DoctorName,
                recentAssessment is null ? null : $"{recentAssessment.SuggestedSpecialization}: {recentAssessment.PossibleCondition}",
                recentAssessment?.CreatedAt);
            model = new(role,
                await db.Appointments.CountAsync(item => item.PatientId == patientId.Value && item.StartDateTime >= DateTime.UtcNow && item.Status != "Cancelled" && item.Status != "Rejected", cancellationToken),
                await db.Notifications.CountAsync(item => item.UserId == userId && !item.IsRead, cancellationToken),
                await db.MedicalVisits.CountAsync(item => item.PatientId == patientId.Value, cancellationToken),
                await db.Invoices.Where(item => item.Appointment!.PatientId == patientId.Value && item.Status != "Paid" && item.Status != "Cancelled").Select(item => item.TotalAmount - item.Payments.Sum(payment => payment.Amount)).SumAsync(cancellationToken),
                "Upcoming appointments", "Unread notifications", "Medical visits", "Outstanding balance", patientInsights);
        }
        return View(model);
    }
}