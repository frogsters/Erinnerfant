using System.Net;
using Erinnerfant.Services.Ai;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class HttpAiBackendClientTests
{
    private static readonly Uri Backend = new("https://api.erinnerfant.example/");

    [Fact]
    public async Task WithoutBackendAddress_IsNotConfiguredAndSendsNothing()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var client = CreateClient(handler, new AiBackendOptions());

        Assert.False(client.IsConfigured);
        Assert.False(await client.IsReachableAsync());
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task HealthyBackend_IsReachableViaItsHealthEndpoint()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var client = CreateClient(handler, new AiBackendOptions { BaseAddress = Backend });

        Assert.True(await client.IsReachableAsync());
        Assert.Equal(new Uri(Backend, AiBackendOptions.DefaultHealthPath), Assert.Single(handler.Requests));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task UnhealthyBackend_IsNotReachable(HttpStatusCode statusCode)
    {
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(statusCode)), new AiBackendOptions { BaseAddress = Backend });

        Assert.False(await client.IsReachableAsync());
    }

    [Fact]
    public async Task NetworkErrorsAndTimeouts_AreReportedAsNotReachable()
    {
        var failing = CreateClient(new StubHandler(_ => throw new HttpRequestException("No route")), new AiBackendOptions { BaseAddress = Backend });
        var slow = CreateClient(
            new StubHandler(_ => throw new TaskCanceledException("Timed out")),
            new AiBackendOptions { BaseAddress = Backend, ReachabilityTimeout = TimeSpan.FromMilliseconds(10) });

        Assert.False(await failing.IsReachableAsync());
        Assert.False(await slow.IsReachableAsync());
    }

    [Theory]
    [InlineData("http://api.erinnerfant.example/")]
    [InlineData("ftp://api.erinnerfant.example/")]
    public void BackendAddress_MustUseHttps(string address)
    {
        Assert.Throws<ArgumentException>(() => new AiBackendOptions { BaseAddress = new Uri(address) });
    }

    private static HttpAiBackendClient CreateClient(StubHandler handler, AiBackendOptions options) =>
        new(new HttpClient(handler), options, NullLogger<HttpAiBackendClient>.Instance);

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        public List<Uri> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);
            return Task.FromResult(_respond(request));
        }
    }
}
