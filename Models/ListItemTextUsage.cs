namespace Erinnerfant.Models;

/// <summary>
/// How often an entry text has been used in lists of one <see cref="ListType"/>, across active and
/// finished lists. Basis for entry suggestions while typing.
/// </summary>
/// <param name="Text">Entry text without surrounding whitespace, in its stored casing.</param>
/// <param name="ListType">Type of the lists the text was used in.</param>
/// <param name="UseCount">Number of entries with exactly this text.</param>
/// <param name="LastUsedAt">
/// Most recent use in UTC: when an entry was checked off, otherwise when its list was created.
/// </param>
public sealed record ListItemTextUsage(string Text, ListType ListType, int UseCount, DateTime LastUsedAt);
