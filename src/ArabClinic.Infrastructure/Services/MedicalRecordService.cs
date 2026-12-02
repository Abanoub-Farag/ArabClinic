using ArabClinic.Application.MedicalRecords;
using ArabClinic.Domain.Appointments;
using ArabClinic.Domain.MedicalRecords;
using ArabClinic.Domain.Notifications;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Infrastructure.Services;

public sealed class MedicalRecordService(
    ArabClinicDbContext dbContext,
    IMedicalDocumentStorage documentStorage) : IMedicalRecordService
{
    public async Task<MedicalRecordDetailsDto?> GetByAppointmentIdAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.MedicalRecords
            .AsNoTracking()
            .Include(m => m.Appointment)
                .ThenInclude(a => a!.Patient)
            .Include(m => m.Appointment)
                .ThenInclude(a => a!.Doctor)
                    .ThenInclude(d => d!.User)
            .Include(m => m.Prescriptions)
                .ThenInclude(p => p.Items)
            .Include(m => m.Documents)
            .FirstOrDefaultAsync(m => m.AppointmentId == appointmentId, cancellationToken);

        return record == null ? null : Map(record);
    }

    public async Task<MedicalRecordDetailsDto?> GetByIdAsync(int medicalRecordId, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.MedicalRecords
            .AsNoTracking()
            .Include(m => m.Appointment)
                .ThenInclude(a => a!.Patient)
            .Include(m => m.Appointment)
                .ThenInclude(a => a!.Doctor)
                    .ThenInclude(d => d!.User)
            .Include(m => m.Prescriptions)
                .ThenInclude(p => p.Items)
            .Include(m => m.Documents)
            .FirstOrDefaultAsync(m => m.MedicalRecordId == medicalRecordId, cancellationToken);

        return record == null ? null : Map(record);
    }

    public async Task<(bool Success, string? ErrorMessage, int MedicalRecordId)> CreateAsync(
        CreateMedicalRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var app = await dbContext.Appointments
            .Include(a => a.MedicalRecord)
            .Include(a => a.StatusHistories)
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
                .ThenInclude(d => d!.User)
            .FirstOrDefaultAsync(a => a.AppointmentId == request.AppointmentId, cancellationToken);

        if (app == null)
        {
            return (false, "Appointment not found.", 0);
        }

        if (app.MedicalRecord != null)
        {
            return (false, "A medical record already exists for this appointment.", app.MedicalRecord.MedicalRecordId);
        }

        var record = new MedicalRecord
        {
            AppointmentId = request.AppointmentId,
            Diagnosis = request.Diagnosis.Trim(),
            Symptoms = request.Symptoms?.Trim(),
            TreatmentNotes = request.TreatmentNotes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        if (request.PrescriptionItems != null && request.PrescriptionItems.Count > 0)
        {
            var prescription = new Prescription
            {
                IssuedAt = DateTime.UtcNow
            };

            foreach (var item in request.PrescriptionItems)
            {
                prescription.Items.Add(new PrescriptionItem
                {
                    MedicationName = item.MedicationName.Trim(),
                    Dosage = item.Dosage.Trim(),
                    Frequency = item.Frequency.Trim(),
                    Duration = item.Duration.Trim()
                });
            }

            record.Prescriptions.Add(prescription);
        }

        var previousStatus = app.Status;
        app.Status = "Completed";
        app.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = previousStatus,
            NewStatus = "Completed",
            ChangedByUserId = app.DoctorId,
            ChangedAt = DateTime.UtcNow
        });

        await dbContext.MedicalRecords.AddAsync(record, cancellationToken);

        // Notify patient
        await dbContext.Notifications.AddAsync(new Notification
        {
            UserId = app.PatientId.ToString(),
            Message = $"Doctor {app.Doctor?.User?.FullName ?? "Physician"} has completed your medical record for appointment #{app.AppointmentId}.",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return (true, null, record.MedicalRecordId);
    }

    public async Task<(bool Success, string? ErrorMessage, MedicalDocumentDto? Document)> AddDocumentAsync(
        int medicalRecordId,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var record = await dbContext.MedicalRecords.FindAsync([medicalRecordId], cancellationToken);
        if (record is null) return (false, "Medical record not found.", null);
        var extension = Path.GetExtension(fileName);
        var allowed = new[] { ".pdf", ".png", ".jpg", ".jpeg" };
        if (!allowed.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return (false, "Only PDF, PNG, and JPEG documents are supported.", null);
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        var validSignature = extension.ToLowerInvariant() switch
        {
            ".pdf" => bytes.Length >= 5 && bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
            ".png" => bytes.Length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            _ => bytes.Length >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff
        };
        if (!validSignature) return (false, "The file contents do not match the selected document type.", null);
        buffer.Position = 0;
        var storageKey = await documentStorage.SaveAsync(buffer, extension, cancellationToken);
        var safeContentType = extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg"
        };
        var document = new MedicalDocument
        {
            MedicalRecordId = medicalRecordId,
            FileName = Path.GetFileName(fileName),
            StorageKey = storageKey,
            ContentType = safeContentType,
            UploadedAt = DateTime.UtcNow
        };
        dbContext.MedicalDocuments.Add(document);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await documentStorage.DeleteAsync(storageKey, cancellationToken);
            throw;
        }
        return (true, null, new MedicalDocumentDto(document.DocumentId, document.FileName,
            document.StorageKey, document.ContentType, document.UploadedAt));
    }

    public Task<Stream?> OpenDocumentAsync(string storageKey, CancellationToken cancellationToken = default) =>
        documentStorage.OpenReadAsync(storageKey, cancellationToken);

    public async Task<bool> DeleteDocumentAsync(int medicalRecordId, int documentId, CancellationToken cancellationToken = default)
    {
        var document = await dbContext.MedicalDocuments.FirstOrDefaultAsync(item => item.MedicalRecordId == medicalRecordId && item.DocumentId == documentId, cancellationToken);
        if (document is null) return false;
        dbContext.MedicalDocuments.Remove(document);
        await dbContext.SaveChangesAsync(cancellationToken);
        await documentStorage.DeleteAsync(document.StorageKey, cancellationToken);
        return true;
    }

    private static MedicalRecordDetailsDto Map(MedicalRecord m) =>
        new(
            m.MedicalRecordId,
            m.AppointmentId,
            m.Appointment?.PatientId ?? Guid.Empty,
            m.Appointment?.Patient?.FullName ?? "Patient",
            m.Appointment?.Doctor?.User?.FullName ?? "Doctor",
            m.Appointment?.StartDateTime ?? m.CreatedAt,
            m.Diagnosis,
            m.Symptoms,
            m.TreatmentNotes,
            m.CreatedAt,
            m.Prescriptions.Select(p => new PrescriptionDto(
                p.PrescriptionId,
                p.IssuedAt,
                p.Items.Select(i => new PrescriptionItemDto(i.ItemId, i.MedicationName, i.Dosage, i.Frequency, i.Duration)).ToList()
            )).ToList(),
            m.Documents.Select(d => new MedicalDocumentDto(d.DocumentId, d.FileName, d.StorageKey, d.ContentType, d.UploadedAt)).ToList()
        );
}