using ArabClinic.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArabClinic.UnitTests.Integration;

public sealed class RouteTests : IClassFixture<ArabClinicWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly ArabClinicWebApplicationFactory _factory;

    public RouteTests(ArabClinicWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AccountProfileRequiresAuthentication()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync("/Account/Profile");

        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/Account/Login", response.Headers.Location.AbsolutePath);
    }

    [Fact]
    public async Task ChangePasswordRequiresAuthentication()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync("/Account/ChangePassword");

        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/Account/Login", response.Headers.Location.AbsolutePath);
    }

    [Fact]
    public async Task DoctorScheduleRequiresDoctorRole()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync("/Doctors/Schedule");

        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/Account/Login", response.Headers.Location.AbsolutePath);
    }

    [Fact]
    public async Task ExamineYourselfRequiresAuthentication()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync("/ExamineYourself");

        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task DoctorsPageDoesNotRenderTheChooseDoctorHeaderButton()
    {
        using var response = await _client.GetAsync("/Doctors");
        var html = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, html);
        Assert.DoesNotContain(">Choose a doctor</a>", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Doctors")]
    [InlineData("/Departments")]
    [InlineData("/Appointments")]
    [InlineData("/Appointments/Create")]
    [InlineData("/Patients")]
    [InlineData("/Patients/Create")]
    [InlineData("/Account/Profile")]
    [InlineData("/Account/ChangePassword")]
    [InlineData("/MedicalRecords/CreateVisit")]
    [InlineData("/Invoices")]
    [InlineData("/Notifications")]
    [InlineData("/Home/About")]
    [InlineData("/Home/Services")]
    [InlineData("/Home/Contact")]
    [InlineData("/health")]
    [InlineData("/health/live")]
    public async Task ExistingRoutesReturnSuccess(string route)
    {
        using var response = await _client.GetAsync(route);

        Assert.True(
            response.IsSuccessStatusCode,
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ArabicCultureRendersRtlDocumentAndLocalizationBundle()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/"); request.Headers.AcceptLanguage.ParseAdd("ar-EG"); using var response = await _client.SendAsync(request); var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("lang=\"ar\"", html, StringComparison.Ordinal); Assert.Contains("dir=\"rtl\"", html, StringComparison.Ordinal); Assert.Contains("ar-localization.js", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CalendarRequiresAuthentication()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); using var response = await client.GetAsync("/Appointments/Calendar"); Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
    }

    [Theory]
    [InlineData("/Analytics/ExportAppointments")]
    [InlineData("/Analytics/ExportRevenue")]
    [InlineData("/Analytics/Pdf")]
    public async Task AnalyticsDownloadsRequireAdmin(string route)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); using var response = await client.GetAsync(route); Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
    }
}

public sealed class ArabClinicWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Program registers the production provider before this factory can replace it.
        // Supply a syntactically valid bootstrap value so CI can construct the host;
        // no SQL connection is opened because the provider is replaced below.
        builder.UseSetting(
            "ConnectionStrings:ArabClinic",
            "Server=localhost;Database=ArabClinicTests;Integrated Security=True;TrustServerCertificate=True");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ArabClinicDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ArabClinicDbContext>>();
            services.RemoveAll<ArabClinicDbContext>();
            services.AddDbContext<ArabClinicDbContext>(options =>
                options.UseInMemoryDatabase($"ArabClinicTests-{Guid.NewGuid()}"));
        });
    }
}