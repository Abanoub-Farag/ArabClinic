using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Mvc.Rendering;

namespace ArabClinic.Web.Models;

public sealed class SpecializationAdminViewModel
{
    public int SpecializationId { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    public IReadOnlyList<SelectListItem> Departments { get; set; } = [];
}