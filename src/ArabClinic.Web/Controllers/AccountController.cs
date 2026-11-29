using System.Globalization;
using System.Security.Claims;

using ArabClinic.Application.Accounts;
using ArabClinic.Application.Specializations;
using ArabClinic.Web.Models.Account;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArabClinic.Web.Controllers;

public sealed class AccountController(
    IAccountService accountService,
    ISpecializationService specializationService) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!model.AcceptTerms)
        {
            ModelState.AddModelError(nameof(model.AcceptTerms), "You must accept the terms and privacy policy.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var request = new RegisterAccountRequest(
            model.FullName,
            model.Email,
            model.PhoneNumber,
            model.DateOfBirth!.Value,
            model.Gender,
            model.Password);

        var result = await accountService.RegisterAsync(request);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View(model);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var request = new LoginAccountRequest(
            model.Email,
            model.Password,
            model.RememberMe);

        var result = await accountService.LoginAsync(request);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View(model);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var profile = await accountService.GetProfileAsync(userId);

        if (profile is null)
        {
            return NotFound();
        }

        var model = new AccountProfileViewModel
        {
            FullName = profile.FullName,
            Email = profile.Email,
            PhoneNumber = profile.PhoneNumber,
            Patient = profile.Patient is null ? null : new PatientProfileViewModel
            {
                DateOfBirth = profile.Patient.DateOfBirth,
                Gender = profile.Patient.Gender,
                Address = profile.Patient.Address,
                Allergies = profile.Patient.Allergies,
                MedicalHistory = profile.Patient.MedicalHistory
            },
            Doctor = profile.Doctor is null ? null : new DoctorProfileViewModel
            {
                SpecializationId = profile.Doctor.SpecializationId,
                ConsultationFee = profile.Doctor.ConsultationFee,
                IsApproved = profile.Doctor.IsApproved,
                Location = profile.Doctor.Location,
                SlotDurationMinutes = profile.Doctor.SlotDurationMinutes,
                Schedules = profile.Doctor.Schedules.Select(item => new DoctorScheduleEditViewModel
                {
                    DayOfWeek = item.DayOfWeek,
                    StartTime = item.StartTime,
                    EndTime = item.EndTime
                }).ToList(),
                DaysOff = profile.Doctor.DaysOff.Select(item => new DoctorDayOffEditViewModel
                {
                    StartDateTime = item.StartDateTime,
                    EndDateTime = item.EndDateTime,
                    Reason = item.Reason
                }).ToList()
            }
        };
        await PopulateProfileOptionsAsync(model, profile);
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(AccountProfileViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var profile = await accountService.GetProfileAsync(userId);
        if (profile is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var patient = model.Patient is null ? null : new PatientProfileUpdate(
                model.Patient.DateOfBirth!.Value,
                model.Patient.Gender,
                model.Patient.Address,
                model.Patient.Allergies,
                model.Patient.MedicalHistory);
            var doctor = model.Doctor is null ? null : new DoctorProfileUpdate(
                model.Doctor.SpecializationId,
                model.Doctor.ConsultationFee,
                model.Doctor.Location,
                model.Doctor.SlotDurationMinutes,
                model.Doctor.Schedules
                    .Where(item => item.DayOfWeek.HasValue && item.StartTime.HasValue && item.EndTime.HasValue)
                    .Select(item => new DoctorScheduleUpdate(item.DayOfWeek!.Value, item.StartTime!.Value, item.EndTime!.Value))
                    .ToArray(),
                model.Doctor.DaysOff
                    .Where(item => item.StartDateTime.HasValue && item.EndDateTime.HasValue)
                    .Select(item => new DoctorDayOffUpdate(item.StartDateTime!.Value, item.EndDateTime!.Value, item.Reason))
                    .ToArray());

            var result = await accountService.UpdateProfileAsync(userId,
                new UpdateAccountProfileRequest(model.FullName, model.Email, model.PhoneNumber, patient, doctor));
            if (result.Succeeded)
            {
                TempData["ProfileMessage"] = "Your profile has been updated.";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        await PopulateProfileOptionsAsync(model, profile);
        return View(model);
    }

    private async Task PopulateProfileOptionsAsync(AccountProfileViewModel model, AccountProfile profile)
    {
        model.ShowPatientProfile = profile.Patient is not null;
        model.ShowDoctorProfile = profile.Doctor is not null;
        model.Roles = profile.Roles;
        model.Specializations = model.ShowDoctorProfile
            ? (await specializationService.GetAllAsync())
                .Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(item.Name, item.SpecializationId.ToString(CultureInfo.InvariantCulture)))
                .ToArray()
            : [];

        if (model.Patient is null && profile.Patient is not null)
        {
            model.Patient = new PatientProfileViewModel
            {
                DateOfBirth = profile.Patient.DateOfBirth,
                Gender = profile.Patient.Gender,
                Address = profile.Patient.Address,
                Allergies = profile.Patient.Allergies,
                MedicalHistory = profile.Patient.MedicalHistory
            };
        }

        if (model.Doctor is null && profile.Doctor is not null)
        {
            model.Doctor = new DoctorProfileViewModel
            {
                SpecializationId = profile.Doctor.SpecializationId,
                ConsultationFee = profile.Doctor.ConsultationFee,
                IsApproved = profile.Doctor.IsApproved,
                Location = profile.Doctor.Location,
                SlotDurationMinutes = profile.Doctor.SlotDurationMinutes,
                Schedules = profile.Doctor.Schedules.Select(item => new DoctorScheduleEditViewModel
                {
                    DayOfWeek = item.DayOfWeek,
                    StartTime = item.StartTime,
                    EndTime = item.EndTime
                }).ToList(),
                DaysOff = profile.Doctor.DaysOff.Select(item => new DoctorDayOffEditViewModel
                {
                    StartDateTime = item.StartDateTime,
                    EndDateTime = item.EndDateTime,
                    Reason = item.Reason
                }).ToList()
            };
        }

        if (model.Doctor is not null)
        {
            model.Doctor.IsApproved = profile.Doctor?.IsApproved ?? false;
            if (model.Doctor.Schedules.Count == 0) model.Doctor.Schedules.Add(new DoctorScheduleEditViewModel());
            if (model.Doctor.DaysOff.Count == 0) model.Doctor.DaysOff.Add(new DoctorDayOffEditViewModel());
        }
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var result = await accountService.ChangePasswordAsync(userId, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View(model);
        }

        TempData["PasswordMessage"] = "Your password has been changed.";
        return RedirectToAction(nameof(ChangePassword));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await accountService.LogoutAsync();

        return RedirectToAction("Index", "Home");
    }
}