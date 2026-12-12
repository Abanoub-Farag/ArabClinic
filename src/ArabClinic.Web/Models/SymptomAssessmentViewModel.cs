using System.ComponentModel.DataAnnotations;

using ArabClinic.Application.Triage;

namespace ArabClinic.Web.Models;

public sealed class SymptomAssessmentViewModel
{
    [Required, StringLength(1500, MinimumLength = 5)]
    [Display(Name = "What symptoms are you experiencing?")]
    public string Symptoms { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "How long have you had these symptoms?")]
    public string Duration { get; set; } = string.Empty;

    [Required]
    public string Severity { get; set; } = "Moderate";

    [StringLength(500)]
    [Display(Name = "Existing conditions or medicines (optional)")]
    public string? ExistingConditions { get; set; }

    [Display(Name = "I have severe chest pain, major breathing difficulty, fainting, heavy bleeding, or sudden weakness")]
    public bool HasEmergencyWarningSigns { get; set; }

    [Display(Name = "I agree to send only the symptom answers above to the configured Gemini service")]
    public bool AllowArtificialIntelligence { get; set; }

    public bool AiExaminationAvailable { get; set; }

    public SymptomAssessmentResult? Result { get; set; }
}