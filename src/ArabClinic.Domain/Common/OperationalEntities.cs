namespace ArabClinic.Domain.Common;

public sealed class Department
{
    public int DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Specializations.Specialization> Specializations { get; set; } = [];
}

public sealed class AuditLog
{
    public long AuditLogId { get; set; }
    public string? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ContactSubmission
{
    public int ContactSubmissionId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "New";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class DoctorProfileChangeRequest
{
    public int DoctorProfileChangeRequestId { get; set; }
    public string DoctorId { get; set; } = string.Empty;
    public int RequestedSpecializationId { get; set; }
    public decimal RequestedConsultationFee { get; set; }
    public string Status { get; set; } = "Pending";
    public string? ReviewNotes { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
}