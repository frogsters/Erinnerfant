using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Rules of the raw trip retention: trips older than 12, 24 or 36 months (default 24) are deleted once a day.
/// </summary>
public static class RawDataRetentionPolicy
{
    /// <summary>The retention of a new installation.</summary>
    public const RawDataRetention Default = RawDataRetention.TwentyFourMonths;

    /// <summary>How often expired trips are purged.</summary>
    public static readonly TimeSpan PurgeInterval = TimeSpan.FromDays(1);

    /// <summary>Gets the retention choices offered to the admin, shortest first.</summary>
    public static IReadOnlyList<RawDataRetention> Choices { get; } = Enum.GetValues<RawDataRetention>().Order().ToArray();

    /// <summary>Gets <paramref name="retention"/>, or <see cref="Default"/> for undefined stored values.</summary>
    public static RawDataRetention Normalize(RawDataRetention retention) => Enum.IsDefined(retention) ? retention : Default;

    /// <summary>Gets the time before which ended trips are expired.</summary>
    public static DateTime GetCutoffUtc(DateTime nowUtc, RawDataRetention retention) => nowUtc.AddMonths(-(int)Normalize(retention));

    /// <summary>Gets a value indicating whether a purge is due after the last one at <paramref name="lastPurgeUtc"/>.</summary>
    public static bool IsPurgeDue(DateTime? lastPurgeUtc, DateTime nowUtc) =>
        lastPurgeUtc is not { } last || nowUtc - last >= PurgeInterval || last > nowUtc;
}
