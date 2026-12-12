using System.Globalization;
using System.Security.Claims;

using ArabClinic.Application.Accounts;
using ArabClinic.Application.ClinicSettings;
using ArabClinic.Application.Doctors;
using ArabClinic.Application.Specializations;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Web.Models.Account;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArabClinic.Web.Controllers;

public sealed class AccountController(
    IAccountService accountService,
    ISpecializationService specializationService,
    IAccountMessageSender messageSender,
    IClinicSettingsService clinicSettingsService,
    IDoctorImageStorage doctorImageStorage,
    ArabClinicDbContext dbContext) : Controller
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
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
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

        var clinicSettings = await clinicSettingsService.GetAsync(cancellationToken);
        if (!clinicSettings.RequireEmailConfirmation)
        {
            TempData["LoginMessage"] = "Your account was created. You can sign in now.";
            return RedirectToAction(nameof(Login));
        }

        var confirmation = await accountService.CreateEmailConfirmationTokenAsync(model.Email);
        if (confirmation is not null)
        {
            var link = Url.Action(nameof(ConfirmEmail), "Account",
                new { userId = confirmation.Value.UserId, token = confirmation.Value.Token }, Request.Scheme)!;
            try
            {
                await messageSender.SendAsync(model.Email, "Confirm your ArabClinic email",
                    $"<p>Welcome to ArabClinic.</p><p><a href=\"{link}\">Confirm email address</a></p>", cancellationToken);
            }
            catch (InvalidOperationException)
            {
                TempData["EmailDeliveryError"] = "Your account was created, but email delivery is temporarily unavailable. Contact the clinic to activate your account.";
            }
        }
        return View("RegisterConfirmation", model.Email);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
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

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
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
            EmailConfirmed = profile.EmailConfirmed,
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
                ImagePath = profile.Doctor.ImagePath,
                Schedules = profile.Doctor.Schedules.Select(item => new DoctorScheduleEditViewModel
                {
                    DayOfWeek = item.DayOfWeek,
                    StartTime = item.StartTime,
                    EndTime = item.EndTime,
                    WeekPattern = item.WeekPattern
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
                    .Select(item => new DoctorScheduleUpdate(item.DayOfWeek!.Value, item.StartTime!.Value, item.EndTime!.Value, item.WeekPattern))
                    .ToArray(),
                model.Doctor.DaysOff
                    .Where(item => item.StartDateTime.HasValue && item.EndDateTime.HasValue)
                    .Select(item => new DoctorDayOffUpdate(item.StartDateTime!.Value, item.EndDateTime!.Value, item.Reason))
                    .ToArray());

            var result = await accountService.UpdateProfileAsync(userId,
                new UpdateAccountProfileRequest(model.FullName, model.Email, model.PhoneNumber, patient, doctor));
            if (result.Succeeded)
            {
                TempData["ProfileMessage"] = string.Equals(profile.Email, model.Email, StringComparison.OrdinalIgnoreCase)
                    ? "Your profile has been updated."
                    : "Your profile has been updated. Confirm the new email address before your next sign-in.";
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

    [Authorize(Roles = ClinicRoles.Doctor)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(5_242_880)]
    public async Task<IActionResult> UploadDoctorImage(IFormFile image, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (image is null || image.Length is <= 0 or > 5_000_000)
        {
            TempData["ProfileError"] = "Choose an image smaller than 5 MB.";
            return RedirectToAction(nameof(Profile));
        }
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
        {
            TempData["ProfileError"] = "Doctor photos must be JPG, PNG, or WebP files.";
            return RedirectToAction(nameof(Profile));
        }
        var doctor = await dbContext.Doctors.FindAsync([userId], cancellationToken);
        if (doctor is null) return NotFound();
        var oldPath = doctor.ImagePath;
        await using var stream = image.OpenReadStream();
        doctor.ImagePath = await doctorImageStorage.SaveAsync(stream, extension, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await doctorImageStorage.DeleteAsync(oldPath, cancellationToken);
        TempData["ProfileMessage"] = "Your profile photo has been updated.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize(Roles = ClinicRoles.Doctor)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDoctorImage(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var doctor = await dbContext.Doctors.FindAsync([userId], cancellationToken);
        if (doctor is null) return NotFound();
        var oldPath = doctor.ImagePath;
        doctor.ImagePath = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        await doctorImageStorage.DeleteAsync(oldPath, cancellationToken);
        TempData["ProfileMessage"] = "Your profile photo has been removed.";
        return RedirectToAction(nameof(Profile));
    }

    private async Task PopulateProfileOptionsAsync(AccountProfileViewModel model, AccountProfile profile)
    {
        model.ShowPatientProfile = profile.Patient is not null;
        model.ShowDoctorProfile = profile.Doctor is not null;
        model.Roles = profile.Roles;
        model.EmailConfirmed = profile.EmailConfirmed;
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
                ImagePath = profile.Doctor.ImagePath,
                Schedules = profile.Doctor.Schedules.Select(item => new DoctorScheduleEditViewModel
                {
                    DayOfWeek = item.DayOfWeek,
                    StartTime = item.StartTime,
                    EndTime = item.EndTime,
                    WeekPattern = item.WeekPattern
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
            model.Doctor.ImagePath = profile.Doctor?.ImagePath;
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

    [AllowAnonymous, HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public IActionResult ForgotPassword(ForgotPasswordViewModel model)
    {
        return RedirectToAction("Contact", "Home", new { subject = "Password reset request" });
    }

    [AllowAnonymous, HttpGet]
    public IActionResult ResetPassword(string email, string token) =>
        View(new ResetPasswordViewModel { Email = email, Token = token });

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await accountService.ResetPasswordAsync(model.Email, model.Token, model.NewPassword);
        if (result.Succeeded) return View("ResetPasswordConfirmation");
        foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
        return View(model);
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> ConfirmEmail(string userId, string token)
    {
        var result = await accountService.ConfirmEmailAsync(userId, token);
        return View(result.Succeeded ? "ConfirmEmailSuccess" : "ConfirmEmailFailure", result.Errors);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendEmailConfirmation(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var profile = string.IsNullOrWhiteSpace(userId) ? null : await accountService.GetProfileAsync(userId);
        if (profile is null) return Challenge();
        var confirmation = await accountService.CreateEmailConfirmationTokenAsync(profile.Email);
        if (confirmation is not null)
        {
            var link = Url.Action(nameof(ConfirmEmail), "Account",
                new { userId = confirmation.Value.UserId, token = confirmation.Value.Token }, Request.Scheme)!;
            try
            {
                await messageSender.SendAsync(profile.Email, "Confirm your ArabClinic email",
                    $"<p><a href=\"{link}\">Confirm email address</a></p>", cancellationToken);
            }
            catch (InvalidOperationException)
            {
                TempData["ProfileMessage"] = "Email delivery is temporarily unavailable. Contact the clinic for help.";
                return RedirectToAction(nameof(Profile));
            }
        }
        TempData["ProfileMessage"] = "If confirmation is required, an email has been sent.";
        return RedirectToAction(nameof(Profile));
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
