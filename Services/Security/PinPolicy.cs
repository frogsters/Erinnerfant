namespace Erinnerfant.Services.Security;

/// <summary>
/// Format and attempt rules shared by the admin PIN and the user PIN.
/// </summary>
public static class PinPolicy
{
    /// <summary>Number of digits of every PIN.</summary>
    public const int Length = 4;

    /// <summary>Wrong attempts allowed per PIN before checks are refused for <see cref="LockoutDuration"/>.</summary>
    public const int MaxFailedAttempts = 5;

    /// <summary>Time for which PIN checks are refused after <see cref="MaxFailedAttempts"/> wrong attempts.</summary>
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets a value indicating whether <paramref name="pin"/> consists of exactly <see cref="Length"/>
    /// ASCII digits (<c>^[0-9]{4}$</c>; unlike <c>\d</c>, other Unicode digits are rejected).
    /// </summary>
    public static bool IsWellFormed(string? pin) =>
        pin is { Length: Length } && pin.All(char.IsAsciiDigit);
}
