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
    string FinancialLabel);