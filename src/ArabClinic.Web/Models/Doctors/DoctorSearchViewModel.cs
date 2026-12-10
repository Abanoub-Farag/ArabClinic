using System.Globalization;

using ArabClinic.Application.Doctors;
using ArabClinic.Application.Specializations;
using ArabClinic.Domain.Common;

namespace ArabClinic.Web.Models.Doctors;

public sealed class DoctorSearchViewModel
{
    public string? Search { get; set; }
    public int? SpecializationId { get; set; }
    public string? Location { get; set; }
    public DateOnly? AvailableDate { get; set; }
    public string Sort { get; set; } = "name";
    public int Page { get; set; } = 1;
    public DoctorSearchResult Result { get; set; } = new([], 0, 1, 9);
    public IReadOnlyList<SpecializationDto> Specializations { get; set; } = [];
    public string MinBookingDateValue { get; set; } = ClinicTime.TodayInCairo().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}