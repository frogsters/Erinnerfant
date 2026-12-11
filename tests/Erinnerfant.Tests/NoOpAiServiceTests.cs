using Erinnerfant.Services.Ai;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Network;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class NoOpAiServiceTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly FakeConnectivity _connectivity = new();
    private readonly FakeBackend _backend = new();
    private readonly FeatureFlagService _features;
    private readonly NoOpAiService _service;

    public NoOpAiServiceTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _service = new NoOpAiService(_features, _connectivity, _backend, NullLogger<NoOpAiService>.Instance);
    }

    public static TheoryData<string> Operations => new()
    {
        nameof(IAiService.CheckAvailabilityAsync),
        nameof(IAiService.GenerateRecallQuestionsAsync),
        nameof(IAiService.SimplifyTextAsync),
        nameof(IAiService.ImproveSpeechTranscriptAsync),
        nameof(IAiService.ExtractTextFromImageAsync)
    };

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task ByDefault_EveryOperationIsDisabledWithoutTouchingNetworkOrBackend(string operation)
    {
        _connectivity.Throw = true;
        _backend.Throw = true;

        var (status, message) = await CallAsync(operation);

        Assert.Equal(AiServiceStatus.Disabled, status);
        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.Equal(0, _backend.ReachabilityChecks);
    }

    [Fact]
    public async Task SwitchedOffFeature_IsDisabledWhileOthersOfThePackageRun()
    {
        await _features.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);
        await _features.SetFeatureEnabledAsync(FeatureNames.AiOcr, false);

        Assert.Equal(AiServiceStatus.Disabled, (await _service.ExtractTextFromImageAsync(new byte[] { 1 })).Status);
        Assert.Equal(AiServiceStatus.Unavailable, (await _service.SimplifyTextAsync("Ein Brief")).Status);
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task WithoutInternet_EveryOperationIsOffline(string operation)
    {
        await _features.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);
        _connectivity.HasInternetAccess = false;

        var (status, _) = await CallAsync(operation);

        Assert.Equal(AiServiceStatus.Offline, status);
        Assert.Equal(0, _backend.ReachabilityChecks);
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task WithoutConfiguredBackend_EveryOperationIsUnavailable(string operation)
    {
        await _features.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);
        _backend.IsConfigured = false;

        var (status, _) = await CallAsync(operation);

        Assert.Equal(AiServiceStatus.Unavailable, status);
        Assert.Equal(0, _backend.ReachabilityChecks);
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task WithUnreachableBackend_EveryOperationIsUnavailable(string operation)
    {
        await _features.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);
        _backend.IsReachable = false;

        var (status, message) = await CallAsync(operation);

        Assert.Equal(AiServiceStatus.Unavailable, status);
        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.Equal(1, _backend.ReachabilityChecks);
    }

    [Fact]
    public async Task WithReachableBackend_AvailabilityIsReportedButTheStubProcessesNothing()
    {
        await _features.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);

        var availability = await _service.CheckAvailabilityAsync();
        var simplified = await _service.SimplifyTextAsync("Ein langer Brief");

        Assert.True(availability.IsSuccess);
        Assert.True(availability.Value);
        Assert.Null(availability.ErrorMessage);
        Assert.Equal(AiServiceStatus.Unavailable, simplified.Status);
        Assert.Null(simplified.Value);
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task ThrowingDependencies_AreReportedAsErrorInsteadOfThrown(string operation)
    {
        await _features.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);
        _connectivity.Throw = true;

        var (status, message) = await CallAsync(operation);

        Assert.Equal(AiServiceStatus.Error, status);
        Assert.False(string.IsNullOrWhiteSpace(message));

        _connectivity.Throw = false;
        _backend.Throw = true;
        Assert.Equal(AiServiceStatus.Error, (await CallAsync(operation)).Status);
    }

    [Fact]
    public async Task MissingInput_IsReportedAsErrorInsteadOfThrown()
    {
        await _features.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);

        Assert.Equal(AiServiceStatus.Error, (await _service.SimplifyTextAsync(null!)).Status);
        Assert.Equal(AiServiceStatus.Error, (await _service.ImproveSpeechTranscriptAsync("  ")).Status);
        Assert.Equal(AiServiceStatus.Error, (await _service.ExtractTextFromImageAsync(Array.Empty<byte>())).Status);
        Assert.Equal(AiServiceStatus.Error, (await _service.GenerateRecallQuestionsAsync(string.Empty)).Status);
    }

    [Fact]
    public async Task Cancellation_IsReportedInsteadOfThrown()
    {
        await _features.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await _service.CheckAvailabilityAsync(cts.Token);

        Assert.Equal(AiServiceStatus.Unavailable, result.Status);
    }

    [Fact]
    public void Failure_RejectsSuccessStatus()
    {
        Assert.Throws<ArgumentException>(() => AiResult<string>.Failure(AiServiceStatus.Success, "x"));
    }

    private async Task<(AiServiceStatus Status, string? Message)> CallAsync(string operation)
    {
        switch (operation)
        {
            case nameof(IAiService.CheckAvailabilityAsync):
                var availability = await _service.CheckAvailabilityAsync();
                return (availability.Status, availability.ErrorMessage);
            case nameof(IAiService.GenerateRecallQuestionsAsync):
                var questions = await _service.GenerateRecallQuestionsAsync("Heute beim Arzt gewesen");
                return (questions.Status, questions.ErrorMessage);
            case nameof(IAiService.SimplifyTextAsync):
                var simplified = await _service.SimplifyTextAsync("Ein langer Brief");
                return (simplified.Status, simplified.ErrorMessage);
            case nameof(IAiService.ImproveSpeechTranscriptAsync):
                var improved = await _service.ImproveSpeechTranscriptAsync("äh heute war ich beim arzt");
                return (improved.Status, improved.ErrorMessage);
            case nameof(IAiService.ExtractTextFromImageAsync):
                var text = await _service.ExtractTextFromImageAsync(new byte[] { 0xFF, 0xD8 });
                return (text.Status, text.ErrorMessage);
            default:
                throw new ArgumentOutOfRangeException(nameof(operation), operation, null);
        }
    }

    private sealed class FakeConnectivity : IConnectivityChecker
    {
        private bool _hasInternetAccess = true;

        public bool Throw { get; set; }

        public bool HasInternetAccess
        {
            get => Throw ? throw new InvalidOperationException("Connectivity broken") : _hasInternetAccess;
            set => _hasInternetAccess = value;
        }
    }

    private sealed class FakeBackend : IAiBackendClient
    {
        public bool IsConfigured { get; set; } = true;

        public bool IsReachable { get; set; } = true;

        public bool Throw { get; set; }

        public int ReachabilityChecks { get; private set; }

        public Task<bool> IsReachableAsync(CancellationToken cancellationToken = default)
        {
            ReachabilityChecks++;
            cancellationToken.ThrowIfCancellationRequested();
            return Throw ? throw new InvalidOperationException("Backend client broken") : Task.FromResult(IsReachable);
        }
    }
}
