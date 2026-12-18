namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="SetupViewModel"/>, kept apart to keep the rest MAUI-free (issue #129).</summary>
public partial class SetupViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue(ModeQueryKey, out var value) || value is not string mode)
        {
            return;
        }

        if (string.Equals(mode, CapabilitiesOnlyMode, StringComparison.OrdinalIgnoreCase))
        {
            OpenCapabilitiesOnly();
        }
        else if (string.Equals(mode, ReonboardingMode, StringComparison.OrdinalIgnoreCase))
        {
            OpenReonboarding();
        }
    }
}
