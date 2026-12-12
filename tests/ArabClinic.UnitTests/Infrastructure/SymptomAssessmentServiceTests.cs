using ArabClinic.Application.Triage;
using ArabClinic.Domain.Specializations;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArabClinic.UnitTests.Infrastructure;

public sealed class SymptomAssessmentServiceTests
{
    [Fact]
    public async Task UsesStaticRulesAndMatchesAnExistingSpecializationWhenGeminiIsDisabled()
    {
        await using var db = CreateDb();
        db.Specializations.Add(new Specialization { Name = "Dermatology" });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.AssessAsync(new SymptomAssessmentRequest(
            "itchy skin rash", "two days", "Moderate", null, false, false, "en-US"));

        Assert.Equal("Dermatology", result.SuggestedSpecialization);
        Assert.NotNull(result.SpecializationId);
        Assert.False(result.UsedArtificialIntelligence);
        Assert.False(result.SeekEmergencyCare);
    }

    [Fact]
    public async Task EmergencyWarningSignsBypassAiAndRecommendUrgentCare()
    {
        await using var db = CreateDb();
        var service = CreateService(db);

        var result = await service.AssessAsync(new SymptomAssessmentRequest(
            "severe chest pain", "now", "Severe", null, true, true, "en-US"));

        Assert.True(result.SeekEmergencyCare);
        Assert.False(result.UsedArtificialIntelligence);
        Assert.Contains("emergency", result.Guidance, StringComparison.OrdinalIgnoreCase);
    }

    private static SymptomAssessmentService CreateService(ArabClinicDbContext db) => new(
        new UnusedHttpClientFactory(),
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Gemini:Enabled"] = "false"
        }).Build(),
        db,
        NullLogger<SymptomAssessmentService>.Instance);

    private static ArabClinicDbContext CreateDb() => new(new DbContextOptionsBuilder<ArabClinicDbContext>()
        .UseInMemoryDatabase($"triage-{Guid.NewGuid():N}").Options);

    private sealed class UnusedHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}