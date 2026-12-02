using System.Globalization;
using System.Text;

using ArabClinic.Application.Analytics;
using ArabClinic.Application.Doctors;
using ArabClinic.Application.Specializations;
using ArabClinic.Domain.Users;

using ClosedXML.Excel;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArabClinic.Web.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class AnalyticsController(
    IAnalyticsService analyticsService,
    IAdminDoctorService? doctorService = null,
    ISpecializationService? specializationService = null) : Controller
{
    public async Task<IActionResult> Index(
        DateTime? from, DateTime? to, int? specializationId, string? doctorId,
        CancellationToken cancellationToken)
    {
        await PopulateFilters(from, to, specializationId, doctorId, cancellationToken);
        return View(await analyticsService.GetAdminAsync(
            new(from, to, specializationId, doctorId), cancellationToken));
    }

    public async Task<IActionResult> ExportAppointments(DateTime? from, DateTime? to, int? specializationId, string? doctorId, CancellationToken cancellationToken)
    {
        var data = await analyticsService.GetAdminAsync(new(from, to, specializationId, doctorId), cancellationToken);
        return Excel("Appointments", "Month", "Appointments", data.MonthlyAppointments, "appointment-report.xlsx");
    }

    public async Task<IActionResult> ExportRevenue(DateTime? from, DateTime? to, int? specializationId, string? doctorId, CancellationToken cancellationToken)
    {
        var data = await analyticsService.GetAdminAsync(new(from, to, specializationId, doctorId), cancellationToken);
        return Excel("Revenue", "Month", "Revenue", data.MonthlyRevenue, "revenue-report.xlsx");
    }

    public async Task<IActionResult> Print(DateTime? from, DateTime? to, int? specializationId, string? doctorId, CancellationToken cancellationToken) =>
        View(await analyticsService.GetAdminAsync(new(from, to, specializationId, doctorId), cancellationToken));

    public async Task<IActionResult> Pdf(DateTime? from, DateTime? to, int? specializationId, string? doctorId, CancellationToken cancellationToken)
    {
        var data = await analyticsService.GetAdminAsync(new(from, to, specializationId, doctorId), cancellationToken);
        var lines = new[] { "ArabClinic analytics report", $"Patients: {data.PatientCount}", $"Doctors: {data.DoctorCount}", $"Upcoming appointments: {data.UpcomingAppointments}", $"Collected revenue: {data.TotalRevenue:C}", $"Outstanding revenue: {data.OutstandingRevenue:C}" };
        return File(CreateSimplePdf(lines), "application/pdf", "arabclinic-analytics.pdf");
    }

    private async Task PopulateFilters(DateTime? from, DateTime? to, int? specializationId, string? doctorId, CancellationToken cancellationToken)
    {
        ViewBag.From = from?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ViewBag.To = to?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ViewBag.SpecializationId = specializationId;
        ViewBag.DoctorId = doctorId;
        ViewBag.Specializations = specializationService is null
            ? Array.Empty<SpecializationDto>()
            : await specializationService.GetAllAsync(cancellationToken);
        ViewBag.Doctors = doctorService is null
            ? Array.Empty<DoctorDto>()
            : await doctorService.GetAllAsync(cancellationToken);
    }

    private FileContentResult Excel(string sheet, string firstHeader, string secondHeader, IReadOnlyList<ChartPoint> points, string fileName) { using var book = new XLWorkbook(); var ws = book.Worksheets.Add(sheet); ws.Cell(1, 1).Value = firstHeader; ws.Cell(1, 2).Value = secondHeader; for (var i = 0; i < points.Count; i++) { ws.Cell(i + 2, 1).Value = points[i].Label; ws.Cell(i + 2, 2).Value = points[i].Value; } var range = ws.RangeUsed(); if (range is not null) range.CreateTable(); ws.Columns().AdjustToContents(); using var stream = new MemoryStream(); book.SaveAs(stream); return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName); }

    private static byte[] CreateSimplePdf(IEnumerable<string> lines)
    {
        static string Escape(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("(", "\\(", StringComparison.Ordinal).Replace(")", "\\)", StringComparison.Ordinal);
        var content = new StringBuilder("BT /F1 18 Tf 50 790 Td "); var first = true; foreach (var line in lines) { if (!first) content.Append("0 -28 Td "); content.Append('(').Append(Escape(line)).Append(") Tj "); first = false; }
        content.Append("ET"); var body = content.ToString(); var objects = new[] { "<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [3 0 R] /Count 1 >>", "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>", $"<< /Length {Encoding.ASCII.GetByteCount(body)} >>\nstream\n{body}\nendstream", "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>" }; using var stream = new MemoryStream(); using var writer = new StreamWriter(stream, Encoding.ASCII, 1024, true) { NewLine = "\n" }; writer.Write("%PDF-1.4\n"); writer.Flush(); var offsets = new List<long> { 0 }; for (var i = 0; i < objects.Length; i++) { offsets.Add(stream.Position); writer.Write($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); writer.Flush(); }
        var xref = stream.Position; writer.Write($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n"); for (var i = 1; i < offsets.Count; i++) writer.Write($"{offsets[i]:D10} 00000 n \n"); writer.Write($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF"); writer.Flush(); return stream.ToArray();
    }
}