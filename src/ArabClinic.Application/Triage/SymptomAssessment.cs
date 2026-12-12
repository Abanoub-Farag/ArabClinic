namespace ArabClinic.Application.Triage;

public sealed record SymptomAssessmentRequest(
    string Symptoms,
    string Duration,
    string Severity,
    string? ExistingConditions,
    bool HasEmergencyWarningSigns,
    bool AllowArtificialIntelligence,
    string Language);

public sealed record SymptomAssessmentResult(
    string SuggestedSpecialization,
    string PossibleCondition,
    string Guidance,
    bool SeekEmergencyCare,
    bool UsedArtificialIntelligence,
    int? SpecializationId = null,
    string Status = "SUCCESS",
    bool RequiresClarification = false,
    string? ClarificationQuestion = null);

public interface ISymptomAssessmentService
{
    Task<SymptomAssessmentResult> AssessAsync(
        SymptomAssessmentRequest request,
        CancellationToken cancellationToken = default);
}
