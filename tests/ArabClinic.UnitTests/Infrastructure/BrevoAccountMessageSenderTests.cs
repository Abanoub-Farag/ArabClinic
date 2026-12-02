using System.Net;
using System.Text.Json;

using ArabClinic.Infrastructure.Services;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArabClinic.UnitTests.Infrastructure;

public sealed class BrevoAccountMessageSenderTests
{
    [Fact]
    public async Task SendAsyncPostsTransactionalEmailToBrevo()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedJson = null;
        var handler = new StubHandler(async request =>
        {
            capturedRequest = request;
            capturedJson = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("{\"messageId\":\"brevo-message-1\"}")
            };
        });
        var sender = CreateSender(handler, new Dictionary<string, string?>
        {
            ["Email:Brevo:ApiKey"] = "test-api-key",
            ["Email:From"] = "verified@arabclinic.test",
            ["Email:FromName"] = "ArabClinic"
        });

        await sender.SendAsync("patient@example.com", "Confirm email", "<p>Welcome</p>");

        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Post, capturedRequest.Method);
        Assert.Equal("https://api.brevo.com/v3/smtp/email", capturedRequest.RequestUri!.ToString());
        Assert.Equal("test-api-key", capturedRequest.Headers.GetValues("api-key").Single());
        using var body = JsonDocument.Parse(capturedJson!);
        Assert.Equal("verified@arabclinic.test", body.RootElement.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("patient@example.com", body.RootElement.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Equal("Confirm email", body.RootElement.GetProperty("subject").GetString());
        Assert.Equal("<p>Welcome</p>", body.RootElement.GetProperty("htmlContent").GetString());
    }

    [Fact]
    public async Task SendAsyncRejectsMissingConfigurationWithoutCallingBrevo()
    {
        var called = false;
        var handler = new StubHandler(request =>
        {
            called = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created));
        });
        var sender = CreateSender(handler, new Dictionary<string, string?>());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sender.SendAsync("patient@example.com", "Subject", "<p>Body</p>"));

        Assert.Contains("not configured", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(called);
    }

    [Fact]
    public async Task SendAsyncConvertsBrevoFailureToDeliveryError()
    {
        var handler = new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)));
        var sender = CreateSender(handler, new Dictionary<string, string?>
        {
            ["Email:Brevo:ApiKey"] = "invalid-key",
            ["Email:From"] = "verified@arabclinic.test"
        });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sender.SendAsync("patient@example.com", "Subject", "<p>Body</p>"));

        Assert.Contains("401", exception.Message, StringComparison.Ordinal);
    }

    private static BrevoAccountMessageSender CreateSender(
        HttpMessageHandler handler,
        IDictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.brevo.com/v3/") };
        return new BrevoAccountMessageSender(
            new StubHttpClientFactory(client), configuration, NullLogger<BrevoAccountMessageSender>.Instance);
    }

    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => response(request);
    }
}
