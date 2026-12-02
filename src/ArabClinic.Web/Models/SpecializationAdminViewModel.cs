using System.ComponentModel.DataAnnotations;

namespace ArabClinic.Web.Models;

public sealed class SpecializationAdminViewModel
{
    public int SpecializationId { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }
}