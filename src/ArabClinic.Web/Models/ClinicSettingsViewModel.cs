using System.ComponentModel.DataAnnotations;

namespace ArabClinic.Web.Models;

public sealed class ClinicSettingsViewModel
{
    [Required, StringLength(100)] public string ClinicName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(256)] public string ContactEmail { get; set; } = string.Empty;
    [Required, StringLength(50)] public string Phone { get; set; } = string.Empty;
    [Required, StringLength(500)] public string Address { get; set; } = string.Empty;
    [Required, StringLength(200)] public string OpeningHours { get; set; } = string.Empty;
    [Display(Name = "Require email confirmation for new accounts")]
    public bool RequireEmailConfirmation { get; set; }
    [Display(Name = "Enable AI-assisted examination")]
    public bool AiExaminationEnabled { get; set; }
}