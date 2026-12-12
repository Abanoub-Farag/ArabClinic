namespace ArabClinic.Web.Models;

public sealed record DashboardViewModel(
    string Role,
    int PrimaryCount,
    int SecondaryCount,
    int TertiaryCount,
    decimal FinancialValue,
    string PrimaryLabel,
    string SecondaryLabel,
    string TertiaryLabel,
    string FinancialLabel,
    PatientDashboardInsights? PatientInsights = null);

public sealed record PatientDashboardInsights(
    DateTime? LastCheckupDate,
    int? DaysSinceLastCheckup,
    DateTime? UpcomingAppointmentDate,
    string? UpcomingDoctorName,
    string? RecentExaminationResult,
    DateTime? RecentExaminationDate);