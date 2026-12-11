namespace Erinnerfant.Services.Security;

/// <summary>
/// Format rules shared by the admin PIN and the user PIN.
/// </summary>
public static class PinPolicy
{
    /// <summary>Number of digits of every PIN.</summary>
    public const int Length = 4;

    /// <summary>
    /// Gets a value indicating whether <paramref name="pin"/> consists of exactly <see cref="Length"/>
    /// ASCII digits (<c>^[0-9]{4}$</c>; unlike <c>\d</c>, other Unicode digits are rejected).
    /// </summary>
    public static bool IsWellFormed(string? pin) =>
        pin is { Length: Length } && pin.All(char.IsAsciiDigit);
}
