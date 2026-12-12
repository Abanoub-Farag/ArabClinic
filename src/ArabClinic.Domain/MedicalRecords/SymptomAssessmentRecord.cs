using ArabClinic.Domain.Patients;

namespace ArabClinic.Domain.MedicalRecords;

public sealed class SymptomAssessmentRecord
{
    public int SymptomAssessmentRecordId { get; set; }
    public Guid PatientId { get; set; }
    public string SuggestedSpecialization { get; set; } = string.Empty;
    public string PossibleCondition { get; set; } = string.Empty;
    public string Guidance { get; set; } = string.Empty;
    public bool SeekEmergencyCare { get; set; }
    public bool UsedArtificialIntelligence { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Patient? Patient { get; set; }
}