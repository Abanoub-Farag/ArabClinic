using ArabClinic.Application.Accounts;
using ArabClinic.Domain.Doctors;
using ArabClinic.Domain.Patients;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Infrastructure.Services;

public sealed class AccountService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ArabClinicDbContext dbContext) : IAccountService
{
    public async Task<AccountResult> RegisterAsync(RegisterAccountRequest request)
    {
        var email = request.Email.Trim();
        var requireEmailConfirmation = await dbContext.ClinicSettings.AsNoTracking()
            .Select(item => item.RequireEmailConfirmation)
            .SingleOrDefaultAsync();
        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = request.PhoneNumber?.Trim(),
            EmailConfirmed = !requireEmailConfirmation
        };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return new AccountResult(false, result.Errors.Select(error => error.Description).ToArray());
        }

        var roleResult = await userManager.AddToRoleAsync(user, ClinicRoles.Patient);
        if (!roleResult.Succeeded || !Guid.TryParse(user.Id, out var patientId))
        {
            await userManager.DeleteAsync(user);
            var errors = roleResult.Succeeded
                ? new[] { "The generated account identifier is invalid." }
                : roleResult.Errors.Select(error => error.Description).ToArray();
            return new AccountResult(false, errors);
        }

        try
        {
            await dbContext.Patients.AddAsync(new Patient(patientId, request.FullName, request.DateOfBirth, request.Gender)
            {
                UserId = user.Id
            });
            await dbContext.SaveChangesAsync();
        }
        catch
        {
            await userManager.DeleteAsync(user);
            throw;
        }

        return new AccountResult(true, []);
    }

    public async Task<AccountResult> LoginAsync(LoginAccountRequest request)
    {
        var result = await signInManager.PasswordSignInAsync(
            request.Email.Trim(), request.Password, request.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var requireEmailConfirmation = await dbContext.ClinicSettings.AsNoTracking()
                .Select(item => item.RequireEmailConfirmation)
                .SingleOrDefaultAsync();
            if (requireEmailConfirmation)
            {
                var user = await userManager.FindByEmailAsync(request.Email.Trim());
                if (user is not null && !user.EmailConfirmed)
                {
                    await signInManager.SignOutAsync();
                    return new AccountResult(false,
                        ["Confirm your email address before signing in. You can resend the confirmation from this page."]);
                }
            }
            return new AccountResult(true, []);
        }
        return result.IsLockedOut
            ? new AccountResult(false, ["Your account is locked. Please try again later."], true)
            : result.IsNotAllowed
                ? new AccountResult(false, ["Confirm your email address before signing in. You can resend the confirmation from this page."])
                : new AccountResult(false, ["Invalid email or password."]);
    }

    public async Task LogoutAsync() => await signInManager.SignOutAsync();

    public async Task<AccountProfile?> GetProfileAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }
        var roles = await userManager.GetRolesAsync(user);
        var profileFullName = user.FullName;
        PatientProfile? patientProfile = null;
        DoctorProfile? doctorProfile = null;

        if (roles.Contains(ClinicRoles.Patient))
        {
            var patient = await dbContext.Patients.AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == user.Id);
            if (patient is not null)
            {
                profileFullName = patient.FullName;
                patientProfile = new PatientProfile(patient.DateOfBirth, patient.Gender, patient.Address,
                    patient.Allergies, patient.MedicalHistory);
            }
        }

        if (roles.Contains(ClinicRoles.Doctor))
        {
            var doctor = await dbContext.Doctors.AsNoTracking()
                .Include(item => item.Specialization)
                .Include(item => item.Schedules)
                .Include(item => item.DaysOff)
                .FirstOrDefaultAsync(item => item.DoctorId == user.Id);
            if (doctor is not null)
            {
                doctorProfile = new DoctorProfile(
                    doctor.SpecializationId,
                    doctor.Specialization?.Name ?? "General",
                    doctor.ConsultationFee,
                    doctor.IsApproved,
                    doctor.Location,
                    doctor.SlotDurationMinutes,
                    doctor.ImagePath,
                    doctor.Schedules.OrderBy(item => item.DayOfWeek).ThenBy(item => item.StartTime)
                        .Select(item => new DoctorScheduleProfile(item.DayOfWeek, item.StartTime, item.EndTime, item.WeekPattern)).ToArray(),
                    doctor.DaysOff.OrderBy(item => item.StartDateTime)
                        .Select(item => new DoctorDayOffProfile(
                            ClinicTime.StoredUtcToCairoLocal(item.StartDateTime),
                            ClinicTime.StoredUtcToCairoLocal(item.EndDateTime),
                            item.Reason)).ToArray());
            }
        }

        return new AccountProfile(profileFullName, user.Email ?? string.Empty, user.PhoneNumber, user.EmailConfirmed,
            roles.ToArray(), patientProfile, doctorProfile);
    }

    public async Task<AccountResult> UpdateProfileAsync(string userId, UpdateAccountProfileRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new AccountResult(false, ["Account not found."]);
        }

        var fullName = request.FullName.Trim();
        var email = request.Email.Trim();
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 200)
        {
            return new AccountResult(false, ["Name is required and must be 200 characters or fewer."]);
        }
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
        {
            return new AccountResult(false, ["Enter a valid email address."]);
        }
        if (request.PhoneNumber?.Length > 50)
        {
            return new AccountResult(false, ["Phone number must be 50 characters or fewer."]);
        }
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber) &&
            !new System.ComponentModel.DataAnnotations.PhoneAttribute().IsValid(request.PhoneNumber))
        {
            return new AccountResult(false, ["Enter a valid phone number."]);
        }

        var roles = await userManager.GetRolesAsync(user);
        var patient = roles.Contains(ClinicRoles.Patient) ? await dbContext.Patients
            .FirstOrDefaultAsync(item => item.UserId == user.Id) : null;
        var doctor = roles.Contains(ClinicRoles.Doctor) ? await dbContext.Doctors
            .Include(item => item.Schedules)
            .Include(item => item.DaysOff)
            .FirstOrDefaultAsync(item => item.DoctorId == user.Id) : null;

        if (request.Patient is not null && (!roles.Contains(ClinicRoles.Patient) || patient is null))
        {
            return new AccountResult(false, ["This account cannot update a patient profile."]);
        }
        if (request.Doctor is not null && (!roles.Contains(ClinicRoles.Doctor) || doctor is null))
        {
            return new AccountResult(false, ["This account cannot update a doctor profile."]);
        }
        if (patient is not null && request.Patient is null)
        {
            return new AccountResult(false, ["Patient profile details are required for this update."]);
        }
        if (doctor is not null && request.Doctor is null)
        {
            return new AccountResult(false, ["Doctor profile details are required for this update."]);
        }

        if (request.Patient is not null)
        {
            if (request.Patient.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
            {
                return new AccountResult(false, ["Date of birth cannot be in the future."]);
            }
            if (string.IsNullOrWhiteSpace(request.Patient.Gender) || request.Patient.Gender.Trim().Length > 50 ||
                request.Patient.Address?.Length > 500 || request.Patient.Allergies?.Length > 1000 ||
                request.Patient.MedicalHistory?.Length > 2000)
            {
                return new AccountResult(false, ["Patient profile values exceed the allowed limits."]);
            }
            patient!.UpdateFullDetails(fullName, request.Patient.DateOfBirth, request.Patient.Gender,
                request.Patient.Address, request.Patient.Allergies, request.Patient.MedicalHistory);
        }

        if (request.Doctor is not null)
        {
            var doctorRequest = request.Doctor;
            if (!await dbContext.Specializations.AnyAsync(item => item.SpecializationId == doctorRequest.SpecializationId))
            {
                return new AccountResult(false, ["Choose a valid specialization."]);
            }
            if (doctorRequest.ConsultationFee is < 0 or > 100000)
            {
                return new AccountResult(false, ["Consultation fee must be between 0 and 100000."]);
            }
            if (string.IsNullOrWhiteSpace(doctorRequest.Location) || doctorRequest.Location.Trim().Length > 200)
            {
                return new AccountResult(false, ["Clinic location is required and must be 200 characters or fewer."]);
            }
            if (doctorRequest.SlotDurationMinutes is not (15 or 20 or 30 or 45 or 60))
            {
                return new AccountResult(false, ["Slot duration must be 15, 20, 30, 45 or 60 minutes."]);
            }

            if (doctorRequest.Schedules is null || doctorRequest.DaysOff is null)
            {
                return new AccountResult(false, ["Doctor schedules and days off must be provided."]);
            }
            var schedules = doctorRequest.Schedules;
            if (schedules.Any(item => !Enum.IsDefined(item.DayOfWeek) || !Enum.IsDefined(item.WeekPattern) ||
                    item.StartTime < TimeSpan.Zero || item.StartTime >= TimeSpan.FromHours(24) ||
                    item.EndTime > TimeSpan.FromHours(24) || item.EndTime <= item.StartTime))
            {
                return new AccountResult(false, ["Each schedule must have a valid day and an end time after its start time."]);
            }
            if (DoctorScheduleRules.HasOverlappingIntervals(
                    schedules.Select(item => (item.DayOfWeek, item.StartTime, item.EndTime, item.WeekPattern))))
            {
                return new AccountResult(false, ["Doctor schedule times cannot overlap on the same day."]);
            }
            if (doctorRequest.DaysOff.Any(item => item.EndDateTime <= item.StartDateTime || item.Reason?.Length > 500))
            {
                return new AccountResult(false, ["Each day off must have a valid date range and a reason of 500 characters or fewer."]);
            }

            if (doctor!.SpecializationId != doctorRequest.SpecializationId || doctor.ConsultationFee != doctorRequest.ConsultationFee)
            {
                var pending = await dbContext.DoctorProfileChangeRequests.FirstOrDefaultAsync(item => item.DoctorId == doctor.DoctorId && item.Status == "Pending");
                if (pending is null) { pending = new Domain.Common.DoctorProfileChangeRequest { DoctorId = doctor.DoctorId }; dbContext.DoctorProfileChangeRequests.Add(pending); }
                pending.RequestedSpecializationId = doctorRequest.SpecializationId;
                pending.RequestedConsultationFee = doctorRequest.ConsultationFee;
                pending.RequestedAt = DateTime.UtcNow;
            }
            doctor.Location = doctorRequest.Location.Trim();
            doctor.SlotDurationMinutes = doctorRequest.SlotDurationMinutes;
            dbContext.DoctorSchedules.RemoveRange(doctor.Schedules);
            doctor.Schedules = doctorRequest.Schedules.Select(item => new DoctorSchedule
            {
                DoctorId = doctor.DoctorId,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                WeekPattern = item.WeekPattern
            }).ToList();
            dbContext.DoctorDaysOff.RemoveRange(doctor.DaysOff);
            doctor.DaysOff = doctorRequest.DaysOff.Select(item => new DoctorDayOff
            {
                DoctorId = doctor.DoctorId,
                StartDateTime = ClinicTime.CairoLocalToUtc(item.StartDateTime),
                EndDateTime = ClinicTime.CairoLocalToUtc(item.EndDateTime),
                Reason = item.Reason?.Trim()
            }).ToList();
        }

        var emailChanged = !string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase);
        user.FullName = fullName;
        user.Email = email;
        user.UserName = email;
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        if (emailChanged)
        {
            var requireEmailConfirmation = await dbContext.ClinicSettings.AsNoTracking()
                .Select(item => item.RequireEmailConfirmation)
                .SingleOrDefaultAsync();
            user.EmailConfirmed = !requireEmailConfirmation;
        }

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return new AccountResult(false, result.Errors.Select(error => error.Description).ToArray());
        }

        await signInManager.RefreshSignInAsync(user);
        return new AccountResult(true, []);
    }

    public async Task<AccountResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new AccountResult(false, ["Account not found."]);
        }

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            return new AccountResult(false, result.Errors.Select(error => error.Description).ToArray());
        }

        await signInManager.RefreshSignInAsync(user);
        return new AccountResult(true, []);
    }

    public async Task<(string UserId, string Token)?> CreateEmailConfirmationTokenAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null || user.EmailConfirmed) return null;
        return (user.Id, await userManager.GenerateEmailConfirmationTokenAsync(user));
    }

    public async Task<AccountResult> ConfirmEmailAsync(string userId, string token)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return new AccountResult(false, ["Account not found."]);
        var result = await userManager.ConfirmEmailAsync(user, token);
        return new AccountResult(result.Succeeded, result.Errors.Select(item => item.Description).ToArray());
    }

    public async Task<string?> CreatePasswordResetTokenAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null) return null;
        var requireEmailConfirmation = await dbContext.ClinicSettings.AsNoTracking()
            .Select(item => item.RequireEmailConfirmation)
            .SingleOrDefaultAsync();
        return requireEmailConfirmation && !user.EmailConfirmed
            ? null
            : await userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<AccountResult> ResetPasswordAsync(string email, string token, string newPassword)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null) return new AccountResult(false, ["Invalid password-reset request."]);
        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        return new AccountResult(result.Succeeded, result.Errors.Select(item => item.Description).ToArray());
    }

    public async Task<AccountResult> AdminResetPasswordAsync(string userId, string newPassword)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return new AccountResult(false, ["Account not found."]);

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded)
        {
            // Invalidate every existing cookie/session after an administrative reset.
            result = await userManager.UpdateSecurityStampAsync(user);
        }

        return new AccountResult(result.Succeeded, result.Errors.Select(item => item.Description).ToArray());
    }

    public async Task<AccountResult> SetAccountEnabledAsync(string userId, bool enabled)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return new AccountResult(false, ["Account not found."]);
        var result = await userManager.SetLockoutEndDateAsync(user,
            enabled ? null : DateTimeOffset.MaxValue);
        if (result.Succeeded && !enabled)
        {
            result = await userManager.UpdateSecurityStampAsync(user);
        }
        return new AccountResult(result.Succeeded, result.Errors.Select(item => item.Description).ToArray());
    }
}