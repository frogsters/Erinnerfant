using Erinnerfant.Services.Calls;

namespace Erinnerfant.Tests;

/// <summary>Callback suggestions that do nothing, for tests that only exercise the call log service.</summary>
internal sealed class NoCallbackSuggestions : ICallbackSuggestionService
{
    public Task RefreshAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
