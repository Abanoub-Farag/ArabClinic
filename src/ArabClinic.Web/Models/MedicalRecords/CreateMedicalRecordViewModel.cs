namespace ArabClinic.Web.Models.MedicalRecords;

public sealed class CreateMedicalRecordViewModel
{
    public int AppointmentId { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public string? Symptoms { get; set; }
    public string? TreatmentNotes { get; set; }

    public List<PrescriptionItemViewModel> PrescriptionItems { get; set; } = [new()];
}

public sealed class PrescriptionItemViewModel
{
    public string? MedicationName { get; set; }
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
}