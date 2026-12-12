namespace ArabClinic.Domain.Common;

public sealed class ClinicSettings
{
    public int ClinicSettingsId { get; set; }
    public string ClinicName { get; set; } = "ArabClinic";
    public string ContactEmail { get; set; } = "care@arabclinic.com";
    public string Phone { get; set; } = "+20 100 000 0000";
    public string Address { get; set; } = "Cairo, Egypt";
    public string OpeningHours { get; set; } = "Open daily, 8:00 AM–10:00 PM";
    public bool RequireEmailConfirmation { get; set; }
    public bool AiExaminationEnabled { get; set; }
}