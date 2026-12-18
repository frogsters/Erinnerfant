namespace Erinnerfant.Services.Home;

/// <summary>
/// Remembers which Android launch intents have already been handled, so one press of the home button resets the app only
/// once (issue #147).
/// </summary>
/// <remarks>
/// Android keeps the launch intent of an activity. When the activity is recreated with a saved state, e.g. after the
/// system ended the process, <c>OnCreate</c> receives that same intent again. The identity of the intent object survives
/// the recreation within the process only partly, so the tracker is saved with the activity state and restored before the
/// intent is evaluated again. A new home press always arrives as a new intent and is handled.
/// </remarks>
public sealed class HomeIntentTracker
{
    private readonly HashSet<string> _handled = new(StringComparer.Ordinal);

    /// <summary>
    /// Marks <paramref name="intentKey"/> as handled.
    /// </summary>
    /// <param name="intentKey">Identity of the intent, see <see cref="KeyOf"/>.</param>
    /// <returns><c>true</c> if the intent had not been handled before and should be acted on now.</returns>
    public bool TryMarkHandled(string intentKey) => _handled.Add(intentKey);

    /// <summary>Gets the handled intents, to save them with the activity state.</summary>
    public string[] Save() => [.. _handled];

    /// <summary>Restores the handled intents saved by <see cref="Save"/>.</summary>
    /// <param name="saved">The saved keys, or <c>null</c> if nothing was saved.</param>
    public void Restore(IEnumerable<string>? saved)
    {
        if (saved is null)
        {
            return;
        }

        foreach (var key in saved)
        {
            _handled.Add(key);
        }
    }

    /// <summary>Builds a key that identifies one intent object.</summary>
    /// <param name="identityHash">The identity hash code of the intent object.</param>
    /// <param name="action">The action of the intent.</param>
    public static string KeyOf(int identityHash, string? action) =>
        identityHash.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + action;
}
