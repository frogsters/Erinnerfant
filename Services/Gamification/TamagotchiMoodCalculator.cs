namespace Erinnerfant.Services.Gamification;

/// <summary>
/// Pure rules of the elephant's mood (issue #31): every available activity is filled up to its target, the average is
/// the fulfillment. The elephant is happy from <see cref="TamagotchiOptions.HappyThreshold"/> or with enough fully fed
/// activities, grumpy below <see cref="TamagotchiOptions.SadThreshold"/> and sad in between.
/// </summary>
public static class TamagotchiMoodCalculator
{
    /// <summary>Calculates the status of the counted activity.</summary>
    /// <param name="activity">The activity counted within the window.</param>
    /// <param name="availableCategories">The activities that count; the others neither feed nor starve the elephant.</param>
    /// <param name="options">Targets and thresholds.</param>
    /// <param name="allowGrumpyMood">Whether the elephant may become grumpy; otherwise its lowest mood is sad.</param>
    public static TamagotchiStatus Calculate(
        TamagotchiActivity activity,
        IReadOnlySet<TamagotchiCategory> availableCategories,
        TamagotchiOptions options,
        bool allowGrumpyMood)
    {
        ArgumentNullException.ThrowIfNull(activity);
        ArgumentNullException.ThrowIfNull(availableCategories);
        ArgumentNullException.ThrowIfNull(options);

        var categories = Enum.GetValues<TamagotchiCategory>()
            .Select(c => new TamagotchiCategoryStatus(c, availableCategories.Contains(c), activity.AmountOf(c), options.TargetOf(c)))
            .ToList();
        var available = categories.Where(c => c.IsAvailable).ToList();

        // Without any activity to count there is nothing to miss.
        var ratio = available.Count == 0 ? 1 : available.Average(c => c.Fill);
        var mood = ResolveMood(ratio, available.Count(c => c.IsFed), options, allowGrumpyMood);
        return new TamagotchiStatus(mood, ratio, activity, categories, options.Window);
    }

    /// <summary>Gets the mood of a fulfillment and the number of fully fed activities.</summary>
    public static TamagotchiMood ResolveMood(double ratio, int fedCategories, TamagotchiOptions options, bool allowGrumpyMood)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (ratio >= options.HappyThreshold || fedCategories >= options.HappyFedCategories)
        {
            return TamagotchiMood.Happy;
        }

        return ratio < options.SadThreshold && allowGrumpyMood ? TamagotchiMood.Angry : TamagotchiMood.Sad;
    }
}
