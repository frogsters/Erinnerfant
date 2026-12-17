namespace Erinnerfant.Services.Phone;

/// <summary>
/// The changes that turn an address book contact into the edited version (issue #97). Only what changed is written, so a
/// kept number keeps its type and label, and the photo, e-mail addresses and other details are never touched.
/// </summary>
/// <param name="NewDisplayName">The new name, or <c>null</c> if the name stays.</param>
/// <param name="Updated">Existing numbers with a changed text.</param>
/// <param name="Removed">Rows of the numbers that were removed.</param>
/// <param name="Added">New numbers.</param>
public sealed record PhonebookEditPlan(
    string? NewDisplayName,
    IReadOnlyList<PhonebookNumber> Updated,
    IReadOnlyList<long> Removed,
    IReadOnlyList<string> Added)
{
    /// <summary>Gets a value indicating whether nothing changed.</summary>
    public bool IsEmpty => NewDisplayName is null && Updated.Count == 0 && Removed.Count == 0 && Added.Count == 0;

    /// <summary>Compares the stored contact with the edited one.</summary>
    /// <param name="original">The contact as stored.</param>
    /// <param name="draft">The contact as edited; empty number fields are ignored.</param>
    public static PhonebookEditPlan Create(PhonebookContactDetails original, PhonebookContactDraft draft)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(draft);

        var name = PhonebookValidation.NormalizeName(draft.DisplayName);
        var newName = string.Equals(name, original.DisplayName, StringComparison.Ordinal) ? null : name;

        var stored = original.Numbers.ToDictionary(n => n.DataId);
        var kept = new HashSet<long>();
        var updated = new List<PhonebookNumber>();
        var added = new List<string>();
        foreach (var number in draft.Numbers)
        {
            var text = PhonebookValidation.NormalizeNumber(number.Number);
            if (text.Length == 0)
            {
                continue;
            }

            if (number.DataId is { } dataId && stored.TryGetValue(dataId, out var before) && kept.Add(dataId))
            {
                if (!string.Equals(before.Number, text, StringComparison.Ordinal))
                {
                    updated.Add(new PhonebookNumber(dataId, text));
                }
            }
            else
            {
                added.Add(text);
            }
        }

        var removed = original.Numbers.Where(n => !kept.Contains(n.DataId)).Select(n => n.DataId).ToList();
        return new PhonebookEditPlan(newName, updated, removed, added);
    }
}
