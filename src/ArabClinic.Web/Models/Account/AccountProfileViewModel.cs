using System.ComponentModel.DataAnnotations;

using ArabClinic.Domain.Doctors;

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ArabClinic.Web.Models.Account;

public sealed class AccountProfileViewModel : IValidatableObject
{
    [Required, StringLength(200)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(50)]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    [BindNever]
    public bool EmailConfirmed { get; set; }

    public PatientProfileViewModel? Patient { get; set; }
    public DoctorProfileViewModel? Doctor { get; set; }

    [BindNever]
    public bool ShowPatientProfile { get; set; }

    [BindNever]
    public bool ShowDoctorProfile { get; set; }

    [BindNever]
    public IReadOnlyList<string> Roles { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> Specializations { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Patient is not null && Patient.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            yield return new ValidationResult("Date of birth cannot be in the future.", ["Patient.DateOfBirth"]);
        }

        if (Doctor is null)
        {
            yield break;
        }

        foreach (var schedule in Doctor.Schedules)
        {
            var hasAnyScheduleValue = schedule.DayOfWeek.HasValue || schedule.StartTime.HasValue || schedule.EndTime.HasValue;
            var hasCompleteSchedule = schedule.DayOfWeek.HasValue && schedule.StartTime.HasValue && schedule.EndTime.HasValue;
            if (hasAnyScheduleValue && !hasCompleteSchedule)
            {
                yield return new ValidationResult("Complete or remove each schedule row.", ["Doctor.Schedules"]);
            }
        }

        foreach (var dayOff in Doctor.DaysOff)
        {
            var hasAnyDayOffValue = dayOff.StartDateTime.HasValue || dayOff.EndDateTime.HasValue || !string.IsNullOrWhiteSpace(dayOff.Reason);
            var hasCompleteDayOff = dayOff.StartDateTime.HasValue && dayOff.EndDateTime.HasValue;
            if (hasAnyDayOffValue && !hasCompleteDayOff)
            {
                yield return new ValidationResult("Add both dates or remove the day-off row.", ["Doctor.DaysOff"]);
            }
        }
    }
}

public sealed class PatientProfileViewModel
{
    [Required, DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Required, StringLength(50)]
    public string Gender { get; set; } = "NotSpecified";

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(1000)]
    [Display(Name = "Known allergies")]
    public string? Allergies { get; set; }

    [StringLength(2000)]
    [Display(Name = "Medical history")]
    public string? MedicalHistory { get; set; }
}

public sealed class DoctorProfileViewModel
{
    [BindNever]
    public string? ImagePath { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Specialization")]
    public int SpecializationId { get; set; }

    [Range(typeof(decimal), "0", "100000")]
    [Display(Name = "Consultation fee")]
    public decimal ConsultationFee { get; set; }

    [BindNever]
    public bool IsApproved { get; set; }

    [Required, StringLength(200)]
    [Display(Name = "Clinic location")]
    public string Location { get; set; } = string.Empty;

    [Range(15, 60)]
    [Display(Name = "Appointment slot duration (minutes)")]
    public int SlotDurationMinutes { get; set; } = 30;

    public List<DoctorScheduleEditViewModel> Schedules { get; set; } = [];
    public List<DoctorDayOffEditViewModel> DaysOff { get; set; } = [];
}

public sealed class DoctorScheduleEditViewModel
{
    public DayOfWeek? DayOfWeek { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public ScheduleWeekPattern WeekPattern { get; set; } = ScheduleWeekPattern.EveryWeek;
}

public sealed class DoctorDayOffEditViewModel
{
    public DateTime? StartDateTime { get; set; }
    public DateTime? EndDateTime { get; set; }
    [StringLength(500)]
    public string? Reason { get; set; }
}