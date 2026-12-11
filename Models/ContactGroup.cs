namespace Erinnerfant.Models;

/// <summary>Social group of a <see cref="SocialContact"/>.</summary>
/// <remarks>
/// Stored as an integer: new members are appended only. Functional groups such as doctors or garages
/// are a planned extension and deliberately not part of this enum yet.
/// </remarks>
public enum ContactGroup
{
    /// <summary>Family ("Familie").</summary>
    Family = 0,

    /// <summary>Friends ("Freunde").</summary>
    Friends = 1,

    /// <summary>Acquaintances ("Bekannte").</summary>
    Acquaintances = 2
}
