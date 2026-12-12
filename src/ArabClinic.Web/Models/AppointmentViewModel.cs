using System.ComponentModel.DataAnnotations;
using System.Globalization;

using ArabClinic.Domain.Common;

using Microsoft.AspNetCore.Mvc.Rendering;

namespace ArabClinic.Web.Models;

public sealed class AppointmentViewModel
{
    public Guid? PatientId { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, Phone]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a doctor")]
    [Display(Name = "Doctor")]
    public string DoctorId { get; set; } = string.Empty;

    [Display(Name = "Specialty")]
    public int? SpecializationId { get; set; }

    [Required(ErrorMessage = "Please select an appointment date")]
    [Display(Name = "Date")]
    [DataType(DataType.Date)]
    public DateOnly? PreferredDate { get; set; }

    [Required(ErrorMessage = "Please select a time slot")]
    [Display(Name = "Time")]
    public TimeSpan? PreferredTime { get; set; }

    [StringLength(500)]
    [Display(Name = "Notes / Symptoms")]
    public string? Notes { get; set; }

    public List<SelectListItem> DoctorOptions { get; set; } = [];
    public List<SelectListItem> SpecializationOptions { get; set; } = [];
    public List<AppointmentDoctorOption> DoctorChoices { get; set; } = [];
    public List<SelectListItem> PatientOptions { get; set; } = [];

    public string MinDateValue { get; set; } = ClinicTime.TodayInCairo().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public sealed record AppointmentDoctorOption(
    string DoctorId,
    string DoctorName,
    string SpecializationName,
    decimal ConsultationFee,
    int SpecializationId,
    bool Selected);

public sealed class RescheduleAppointmentViewModel
{
    public int AppointmentId { get; set; }
    public string DoctorId { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;

    [Required, DataType(DataType.Date)]
    public DateOnly? Date { get; set; }

    [Required]
    public TimeSpan? Time { get; set; }

    public string MinDateValue { get; set; } = ClinicTime.TodayInCairo().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}