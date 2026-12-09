using System.Security.Claims;

using ArabClinic.Application.Doctors;
using ArabClinic.Application.Specializations;
using ArabClinic.Domain.Users;
using ArabClinic.Web.Models.Doctors;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArabClinic.Web.Controllers;

public sealed class DoctorsController(
    IDoctorService doctorService,
    ISpecializationService specializationService,
    IDoctorScheduleService scheduleService) : Controller
{
    public async Task<IActionResult> Index(string? search, int? specializationId, string? location,
        DateOnly? availableDate, string sort = "name", int page = 1, CancellationToken cancellationToken = default)
    {
        var specializations = await specializationService.GetAllAsync(cancellationToken);
        var result = await doctorService.SearchAsync(new DoctorSearchRequest(
            search, specializationId, location, availableDate, sort, page, 9), cancellationToken);
        return View(new DoctorSearchViewModel
        {
            Search = search,
            SpecializationId = specializationId,
            Location = location,
            AvailableDate = availableDate,
            Sort = sort,
            Page = page,
            Result = result,
            Specializations = specializations
        });
    }

    public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
    {
        var doctor = await doctorService.GetByIdAsync(id, cancellationToken);
        if (doctor == null)
        {
            return NotFound();
        }

        return View(doctor);
    }

    [Authorize(Roles = ClinicRoles.Doctor)]
    [HttpGet]
    public async Task<IActionResult> Schedule(CancellationToken cancellationToken)
    {
        var doctorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(doctorId)) return Challenge();
        var schedule = await scheduleService.GetAsync(doctorId, cancellationToken);
        if (schedule is null) return NotFound();
        return View(new DoctorScheduleViewModel
        {
            Schedules = schedule.Schedules.Select(item => new DoctorScheduleRowViewModel
            { DayOfWeek = item.DayOfWeek, StartTime = item.StartTime, EndTime = item.EndTime, WeekPattern = item.WeekPattern }).ToList(),
            DaysOff = schedule.DaysOff.Select(item => new DoctorLeaveRowViewModel
            { StartDateTime = item.StartDateTime, EndDateTime = item.EndDateTime, Reason = item.Reason }).ToList()
        });
    }

    [Authorize(Roles = ClinicRoles.Doctor)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(DoctorScheduleViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var doctorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(doctorId)) return Challenge();
        var schedule = new DoctorScheduleManagement(
            model.Schedules.Where(item => item.DayOfWeek.HasValue && item.StartTime.HasValue && item.EndTime.HasValue)
                .Select(item => new DoctorScheduleEntry(item.DayOfWeek!.Value, item.StartTime!.Value, item.EndTime!.Value, item.WeekPattern)).ToArray(),
            model.DaysOff.Where(item => item.StartDateTime.HasValue && item.EndDateTime.HasValue)
                .Select(item => new DoctorLeaveEntry(item.StartDateTime!.Value, item.EndDateTime!.Value, item.Reason)).ToArray());
        if (!await scheduleService.UpdateAsync(doctorId, schedule, cancellationToken))
        {
            ModelState.AddModelError(string.Empty, "The schedule could not be saved. Check the times and try again.");
            return View(model);
        }

        TempData["ScheduleMessage"] = "Your working schedule has been updated.";
        return RedirectToAction(nameof(Schedule));
    }
}