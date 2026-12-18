using Erinnerfant.Services.Phone;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Creates the default phone app hint for tests that construct pages' view models.</summary>
internal static class TestDialerHint
{
    public static DefaultDialerHintViewModel Create() =>
        new(new UnsupportedDefaultDialerService(), NullLogger<DefaultDialerHintViewModel>.Instance);
}
