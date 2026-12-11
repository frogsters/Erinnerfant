using System.Net;
using System.Text.Json;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class HttpEmergencyPushClientTests
{
    private static readonly Uri Backend = new("https://api.erinnerfant.example/");

    private static readonly EmergencyPushMessage Message = new(
        Guid.Parse("8d7f2a51-6b7e-4b8e-9c1d-0e2f3a4b5c6d"),
        new DateTimeOffset(2026, 12, 11, 14, 0, 0, TimeSpan.Zero),
        "Maria",
        [new EmergencyPushRecipient(Guid.Parse("11111111-2222-3333-4444-555555555555"), "Anna")],
        FakeEmergencyLocationProvider.Vienna,
        "Maria braucht Hilfe.");

    [Fact]
    public async Task WithoutBackendAddress_IsNotConfiguredAndSendsNothing()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var client = CreateClient(handler, new EmergencyPushOptions());

        Assert.False(client.IsConfigured);
        Assert.Equal(EmergencyPushResult.NotConfigured, await client.SendAsync(Message));
        Assert.Empty(handler.Bodies);
    }

    [Fact]
    public async Task Send_PostsTheRequestWithRecipientsAndLocation()
    {
        var handler = new RecordingHandler(HttpStatusCode.Accepted);
        var client = CreateClient(handler, new EmergencyPushOptions { BaseAddress = Backend });

        Assert.Equal(EmergencyPushResult.Accepted, await client.SendAsync(Message));

        Assert.Equal(new Uri(Backend, EmergencyPushOptions.DefaultAlertPath), handler.Uri);
        using var json = JsonDocument.Parse(Assert.Single(handler.Bodies));
        var root = json.RootElement;
        Assert.Equal(Message.AlertId, root.GetProperty("alertId").GetGuid());
        Assert.Equal("Anna", root.GetProperty("recipients")[0].GetProperty("name").GetString());
        Assert.Equal(48.2082, root.GetProperty("location").GetProperty("latitude").GetDouble());
        Assert.Equal("https://maps.google.com/?q=48.2082,16.3738", root.GetProperty("location").GetProperty("mapUrl").GetString());
        Assert.Equal("Maria braucht Hilfe.", root.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Send_WithoutLocation_SendsANullLocation()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var client = CreateClient(handler, new EmergencyPushOptions { BaseAddress = Backend });

        await client.SendAsync(Message with { Location = null });

        using var json = JsonDocument.Parse(Assert.Single(handler.Bodies));
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("location").ValueKind);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, EmergencyPushResult.Unreachable)]
    [InlineData(HttpStatusCode.TooManyRequests, EmergencyPushResult.Unreachable)]
    [InlineData(HttpStatusCode.BadRequest, EmergencyPushResult.Rejected)]
    [InlineData(HttpStatusCode.Unauthorized, EmergencyPushResult.Rejected)]
    public async Task ErrorAnswers_AreMapped(HttpStatusCode statusCode, EmergencyPushResult expected)
    {
        var client = CreateClient(new RecordingHandler(statusCode), new EmergencyPushOptions { BaseAddress = Backend });

        Assert.Equal(expected, await client.SendAsync(Message));
    }

    [Fact]
    public async Task NetworkErrorsAndTimeouts_AreReportedAsUnreachable()
    {
        var failing = CreateClient(new RecordingHandler(new HttpRequestException("No route")), new EmergencyPushOptions { BaseAddress = Backend });
        var slow = CreateClient(new RecordingHandler(new TaskCanceledException("Timed out")), new EmergencyPushOptions { BaseAddress = Backend });

        Assert.Equal(EmergencyPushResult.Unreachable, await failing.SendAsync(Message));
        Assert.Equal(EmergencyPushResult.Unreachable, await slow.SendAsync(Message));
    }

    [Theory]
    [InlineData("http://api.erinnerfant.example/")]
    [InlineData("ftp://api.erinnerfant.example/")]
    public void BackendAddress_MustUseHttps(string address)
    {
        Assert.Throws<ArgumentException>(() => new EmergencyPushOptions { BaseAddress = new Uri(address) });
    }

    private static HttpEmergencyPushClient CreateClient(HttpMessageHandler handler, EmergencyPushOptions options) =>
        new(new HttpClient(handler), options, NullLogger<HttpEmergencyPushClient>.Instance);

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly Exception? _failure;

        public RecordingHandler(HttpStatusCode statusCode) => _statusCode = statusCode;

        public RecordingHandler(Exception failure) => _failure = failure;

        public Uri? Uri { get; private set; }

        public List<string> Bodies { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_failure is not null)
            {
                throw _failure;
            }

            Uri = request.RequestUri;
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(_statusCode);
        }
    }
}
