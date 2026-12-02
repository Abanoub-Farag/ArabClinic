using System.Text;

using ArabClinic.Application.Analytics;
using ArabClinic.Web.Controllers;

using Microsoft.AspNetCore.Mvc;

namespace ArabClinic.UnitTests.Application.Analytics;

public sealed class AnalyticsExportTests
{
    private static AnalyticsController CreateController() => new(new StubAnalyticsService());

    private static readonly AdminAnalyticsDto Report = new(
        12,
        4,
        3,
        900m,
        100m,
        [new("Dec", 7m)],
        [new("Dr Test", 5m)],
        [new("Cardiology", 4m)],
        [new("Adult", 12m)],
        [new("Dec", 900m)]);

    [Fact]
    public async Task PdfExportIsACompletePdfDocument()
    {
        var result = Assert.IsType<FileContentResult>(
            await CreateController().Pdf(null, null, null, null, default));

        Assert.Equal("application/pdf", result.ContentType);
        Assert.StartsWith("%PDF-1.4", Encoding.ASCII.GetString(result.FileContents), StringComparison.Ordinal);
        Assert.EndsWith("%%EOF", Encoding.ASCII.GetString(result.FileContents), StringComparison.Ordinal);
        Assert.True(result.FileContents.Length > 500);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SpreadsheetExportsAreRealOpenXmlWorkbooks(bool appointments)
    {
        var controller = CreateController();
        var result = Assert.IsType<FileContentResult>(appointments
            ? await controller.ExportAppointments(null, null, null, null, default)
            : await controller.ExportRevenue(null, null, null, null, default));

        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.ContentType);
        Assert.Equal((byte)'P', result.FileContents[0]);
        Assert.Equal((byte)'K', result.FileContents[1]);
        Assert.True(result.FileContents.Length > 1000);
    }

    [Fact]
    public async Task DashboardPassesTheSelectedFiltersToAnalytics()
    {
        var service = new StubAnalyticsService();
        var from = new DateTime(2026, 1, 1);
        var to = new DateTime(2026, 6, 30);

        var result = await new AnalyticsController(service).Index(from, to, 3, "doctor-7", default);

        Assert.IsType<ViewResult>(result);
        Assert.Equal(new AnalyticsFilter(from, to, 3, "doctor-7"), service.LastFilter);
    }

    private sealed class StubAnalyticsService : IAnalyticsService
    {
        public AnalyticsFilter? LastFilter { get; private set; }

        public Task<AdminAnalyticsDto> GetAdminAsync(AnalyticsFilter? filter = null, CancellationToken cancellationToken = default)
        {
            LastFilter = filter;
            return Task.FromResult(Report);
        }
    }
}