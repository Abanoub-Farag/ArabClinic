using Microsoft.Playwright;

namespace ArabClinic.E2ETests;

public sealed class ClinicBrowserTests : IAsyncLifetime
{
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private readonly string _baseUrl = Environment.GetEnvironmentVariable("E2E_BASE_URL")
        ?? "http://127.0.0.1:5099";

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Headless = true });
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
        _playwright.Dispose();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Doctors")]
    [InlineData("/Home/Services")]
    [InlineData("/Home/Contact")]
    public async Task PublicPagesRenderWithoutBrowserErrors(string path)
    {
        var errors = new List<string>();
        await using var context = await _browser.NewContextAsync();
        var page = await context.NewPageAsync();
        page.Console += (_, message) =>
        {
            if (message.Type == "error") errors.Add(message.Text);
        };
        page.PageError += (_, error) => errors.Add(error);

        var response = await page.GotoAsync(_baseUrl + path, new() { WaitUntil = WaitUntilState.NetworkIdle });

        Assert.NotNull(response);
        Assert.True(response.Ok, $"{path} returned {response.Status}");
        Assert.NotEmpty(await page.TitleAsync());
        Assert.Empty(errors);
    }

    [Fact]
    public async Task ArabicExperienceIsRtlAndLocalized()
    {
        await using var context = await _browser.NewContextAsync(new() { Locale = "ar-EG" });
        var page = await context.NewPageAsync();
        await page.GotoAsync(_baseUrl, new() { WaitUntil = WaitUntilState.NetworkIdle });

        Assert.Equal("rtl", await page.Locator("html").GetAttributeAsync("dir"));
        Assert.Equal("ar", await page.Locator("html").GetAttributeAsync("lang"));
        var text = await page.Locator("body").InnerTextAsync();
        Assert.Contains("الرئيسية", text, StringComparison.Ordinal);
        Assert.Contains("التميّز في", text, StringComparison.Ordinal);
        Assert.Contains("برعاية إنسانية", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Excellence in", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProtectedCalendarRedirectsToLogin()
    {
        var page = await _browser.NewPageAsync();
        await page.GotoAsync(_baseUrl + "/Appointments/Calendar", new() { WaitUntil = WaitUntilState.NetworkIdle });

        Assert.Contains("/Account/Login", page.Url, StringComparison.OrdinalIgnoreCase);
        await page.CloseAsync();
    }

    [Fact]
    public async Task PublicFormsAndImagesHaveAccessibleNames()
    {
        var page = await _browser.NewPageAsync();
        await page.GotoAsync(_baseUrl + "/Home/Contact", new() { WaitUntil = WaitUntilState.NetworkIdle });

        var unnamedControls = await page.Locator("input:not([type=hidden]), textarea, button")
            .EvaluateAllAsync<int>("""
                controls => controls.filter(control => {
                    const id = control.getAttribute('id');
                    const hasLabel = id && document.querySelector(`label[for="${CSS.escape(id)}"]`);
                    const name = control.getAttribute('aria-label')
                        || control.getAttribute('aria-labelledby')
                        || control.getAttribute('title')
                        || control.getAttribute('value')
                        || control.textContent;
                    return !hasLabel && !(name || '').trim();
                }).length
                """);
        var imagesWithoutAlt = await page.Locator("img:not([alt])").CountAsync();

        Assert.Equal(0, unnamedControls);
        Assert.Equal(0, imagesWithoutAlt);
        await page.CloseAsync();
    }

    [Fact]
    public async Task AdminCanReachOperationalAndReportingWorkspaces()
    {
        var email = Environment.GetEnvironmentVariable("E2E_ADMIN_EMAIL") ?? "e2e-admin@arabclinic.test";
        var password = Environment.GetEnvironmentVariable("E2E_ADMIN_PASSWORD") ?? "E2eAdmin!2026";
        var page = await _browser.NewPageAsync();
        await page.GotoAsync(_baseUrl + "/Account/Login", new() { WaitUntil = WaitUntilState.NetworkIdle });
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.DoesNotContain("/Account/Login", page.Url, StringComparison.OrdinalIgnoreCase);
        foreach (var path in new[]
                 {
                     "/Analytics", "/AdminDoctors", "/Operations/Audit", "/Operations/Contacts",
                     "/Operations/Departments", "/Appointments/Calendar"
                 })
        {
            var response = await page.GotoAsync(_baseUrl + path, new() { WaitUntil = WaitUntilState.NetworkIdle });
            Assert.NotNull(response);
            Assert.True(response.Ok, $"{path} returned {response.Status}");
        }

        await page.CloseAsync();
    }
}