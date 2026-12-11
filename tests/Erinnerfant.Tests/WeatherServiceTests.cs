using System.Net;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Weather;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class WeatherServiceTests
{
    private const string Response = """{"current":{"time":"2026-12-11T19:00","temperature_2m":3.4,"weather_code":61,"is_day":0}}""";

    private static readonly DateTimeOffset Now = new(2026, 12, 11, 18, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, WeatherCondition.Clear)]
    [InlineData(2, WeatherCondition.PartlyCloudy)]
    [InlineData(3, WeatherCondition.Cloudy)]
    [InlineData(48, WeatherCondition.Fog)]
    [InlineData(53, WeatherCondition.Drizzle)]
    [InlineData(81, WeatherCondition.Rain)]
    [InlineData(73, WeatherCondition.Snow)]
    [InlineData(95, WeatherCondition.Thunderstorm)]
    [InlineData(1234, WeatherCondition.Cloudy)]
    public void WmoCodes_MapToConditions(int code, WeatherCondition expected)
    {
        Assert.Equal(expected, WeatherCodes.ToCondition(code));
    }

    [Fact]
    public async Task Weather_IsParsedFromTheCurrentBlock()
    {
        var (service, _) = Create();

        var weather = await service.GetCurrentAsync();

        Assert.Equal(new WeatherSnapshot(3.4, WeatherCondition.Rain, IsDay: false, Now), weather);
    }

    [Fact]
    public async Task WithoutAnyPosition_NoRequestIsMade()
    {
        var handler = new StubHandler();
        var service = new OpenMeteoWeatherService(
            new HttpClient(handler),
            new WeatherOptions(),
            new StubLocation(null),
            new FakeLocationPermissionService(),
            new FixedTimeProvider(Now),
            NullLogger<OpenMeteoWeatherService>.Instance);

        Assert.Null(await service.GetCurrentAsync());
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task OnlyACoarsePositionLeavesTheDevice()
    {
        var (service, handler) = Create();

        await service.GetCurrentAsync();

        var query = Assert.Single(handler.Requests).Query;
        Assert.Contains("latitude=48.2&", query);
        Assert.Contains("longitude=16.4&", query);
    }

    [Fact]
    public async Task CachedWeather_IsReusedWithoutANewRequest()
    {
        var (service, handler) = Create();

        await service.GetCurrentAsync();
        await service.GetCurrentAsync();

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task ExpiredCache_FetchesAgain()
    {
        var time = new FixedTimeProvider(Now);
        var (service, handler) = Create(time: time);

        await service.GetCurrentAsync();
        time.Now = Now.AddMinutes(31);
        await service.GetCurrentAsync();

        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task FailedRequest_KeepsShowingTheLastWeatherForAWhile()
    {
        var time = new FixedTimeProvider(Now);
        var (service, handler) = Create(time: time);
        var first = await service.GetCurrentAsync();

        handler.Status = HttpStatusCode.ServiceUnavailable;
        time.Now = Now.AddHours(1);
        var stale = await service.GetCurrentAsync();
        time.Now = Now.AddHours(4);
        var gone = await service.GetCurrentAsync();

        Assert.Equal(first, stale);
        Assert.Null(gone);
    }

    [Fact]
    public async Task WithoutLocationPermission_NoRequestIsMadeAndNothingIsAsked()
    {
        var permissions = new FakeLocationPermissionService { State = LocationPermissionState.Denied };
        var (service, handler) = Create(permissions: permissions);

        var weather = await service.GetCurrentAsync();

        Assert.Null(weather);
        Assert.Empty(handler.Requests);
        Assert.Equal(LocationPermissionState.Denied, permissions.State);
    }

    [Fact]
    public async Task UnreadableResponse_YieldsNoWeather()
    {
        var (service, handler) = Create();
        handler.Body = "not json";

        Assert.Null(await service.GetCurrentAsync());
    }

    private static (OpenMeteoWeatherService Service, StubHandler Handler) Create(
        FixedTimeProvider? time = null,
        FakeLocationPermissionService? permissions = null)
    {
        var handler = new StubHandler();
        var service = new OpenMeteoWeatherService(
            new HttpClient(handler),
            new WeatherOptions(),
            new StubLocation(new GeoCoordinate(48.2082, 16.3738)),
            permissions ?? new FakeLocationPermissionService(),
            time ?? new FixedTimeProvider(Now),
            NullLogger<OpenMeteoWeatherService>.Instance);
        return (service, handler);
    }

    private sealed class StubLocation(GeoCoordinate? position) : ICurrentLocationProvider
    {
        public Task<GeoCoordinate?> GetCurrentLocationAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("The weather must not wait for an exact fix.");

        public Task<GeoCoordinate?> GetApproximateLocationAsync(CancellationToken cancellationToken = default) => Task.FromResult(position);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = new();

        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public string Body { get; set; } = Response;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(Body) });
        }
    }
}
