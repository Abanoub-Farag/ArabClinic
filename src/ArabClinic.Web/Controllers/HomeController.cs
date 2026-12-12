using System.Diagnostics;

using ArabClinic.Application.Doctors;
using ArabClinic.Application.Specializations;
using ArabClinic.Domain.Common;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Web.Models;

using Microsoft.AspNetCore.Mvc;

namespace ArabClinic.Web.Controllers;

public sealed class HomeController(
    IDoctorService doctorService,
    ISpecializationService specializationService,
    ArabClinicDbContext dbContext) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var specializations = await specializationService.GetAllAsync(cancellationToken);
        var doctors = await doctorService.GetAllAsync(cancellationToken: cancellationToken);

        ViewBag.Specializations = specializations;
        ViewBag.Doctors = doctors.Take(4).ToList();

        return View();
    }

    public IActionResult About()
    {
        return View();
    }

    public IActionResult Services()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Contact(string? subject = null) => View(new ContactViewModel { Subject = subject?.Trim() ?? string.Empty });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        dbContext.ContactSubmissions.Add(new ContactSubmission { Name = model.Name.Trim(), Email = model.Email.Trim(), Subject = model.Subject.Trim(), Message = model.Message.Trim() });
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["ContactSuccess"] = "Your message was received. The clinic team will follow up.";
        return RedirectToAction(nameof(Contact));
    }

    public IActionResult Terms() => View();

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
