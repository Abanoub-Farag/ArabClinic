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
            if (!Guid.TryParse(userId, out var patientId)) return Challenge();
            model = new(role,
                await db.Appointments.CountAsync(item => item.PatientId == patientId && item.StartDateTime >= DateTime.UtcNow && item.Status != "Cancelled" && item.Status != "Rejected", cancellationToken),
                await db.Notifications.CountAsync(item => item.UserId == userId && !item.IsRead, cancellationToken),
                await db.MedicalVisits.CountAsync(item => item.PatientId == patientId, cancellationToken),
                await db.Invoices.Where(item => item.Appointment!.PatientId == patientId && item.Status != "Paid" && item.Status != "Cancelled").Select(item => item.TotalAmount - item.Payments.Sum(payment => payment.Amount)).SumAsync(cancellationToken),
                "Upcoming appointments", "Unread notifications", "Medical visits", "Outstanding balance");
        }
        return View(model);
    }
}