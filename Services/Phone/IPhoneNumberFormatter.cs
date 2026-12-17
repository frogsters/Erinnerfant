namespace Erinnerfant.Services.Phone;

/// <summary>Formats phone numbers for display, e.g. on the dialpad and in the call screen (issue #97).</summary>
public interface IPhoneNumberFormatter
{
    /// <summary>Formats a number as usual in the device's country; never throws.</summary>
    /// <returns>The formatted number, or the number as entered if it cannot be formatted.</returns>
    string Format(string? phoneNumber);
}

/// <summary><see cref="IPhoneNumberFormatter"/> keeping the number as entered, for platforms without a formatter.</summary>
public sealed class PlainPhoneNumberFormatter : IPhoneNumberFormatter
{
    /// <inheritdoc />
    public string Format(string? phoneNumber) => phoneNumber?.Trim() ?? string.Empty;
}
