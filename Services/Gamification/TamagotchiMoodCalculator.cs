namespace Erinnerfant.Services.Gamification;

/// <summary>
/// Pure rules of the elephant's mood (issue #31): every available activity is filled up to its target, the average is
/// the fulfillment. The elephant is happy from <see cref="TamagotchiOptions.HappyThreshold"/> or with enough fully fed
/// activities, grumpy below <see cref="TamagotchiOptions.SadThreshold"/> and sad in between. Since issue #91 the elephant
/// is only happy with enough conversations: the calls activity must reach <see cref="TamagotchiOptions.HappyCallsFill"/>.
/// Since issue #111 old open tasks cap the mood: from <see cref="TamagotchiOptions.OldOpenTasksForMoodCap"/> of them a
/// cheerful elephant (happy or overjoyed) becomes sad, while sad and angry stay as the activities decided.
/// </summary>
public static class TamagotchiMoodCalculator
{
    /// <summary>Calculates the status of the counted activity.</summary>
    /// <param name="activity">The activity counted within the window.</param>
    /// <param name="availableCategories">The activities that count; the others neither feed nor starve the elephant.</param>
    /// <param name="options">Targets and thresholds.</param>
    /// <param name="allowGrumpyMood">Whether the elephant may become grumpy; otherwise its lowest mood is sad.</param>
    /// <param name="oldOpenTaskCount">The visible tasks still open and older than the window (issue #111).</param>
    public static TamagotchiStatus Calculate(
        TamagotchiActivity activity,
        IReadOnlySet<TamagotchiCategory> availableCategories,
        TamagotchiOptions options,
        bool allowGrumpyMood,
        int oldOpenTaskCount = 0)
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
        var calls = categories.Single(c => c.Category == TamagotchiCategory.Calls);
        var callsGateOpen = !calls.IsAvailable || calls.Fill >= options.HappyCallsFill;
        var fed = available.Count(c => c.IsFed);
        var mood = IsOverjoyed(ratio, fed, available.Count, calls, options)
            ? TamagotchiMood.Overjoyed
            : ResolveMood(ratio, fed, options, allowGrumpyMood, callsGateOpen);
        if (oldOpenTaskCount >= options.OldOpenTasksForMoodCap && mood.IsCheerful())
        {
            mood = TamagotchiMood.Sad;
        }

        return new TamagotchiStatus(mood, ratio, activity, categories, options.Window);
    }

    /// <summary>
    /// Gets whether the elephant is overjoyed (issue #91): the calls activity is fully fed (skipped while it is
    /// unavailable) and either the fulfillment reaches <see cref="TamagotchiOptions.OverjoyedThreshold"/> or enough
    /// activities are fully fed. With fewer available activities than <see cref="TamagotchiOptions.OverjoyedFedCategories"/>
    /// all of them must be fully fed. Without any available activity the elephant stays happy, not overjoyed.
    /// </summary>
    private static bool IsOverjoyed(double ratio, int fed, int availableCount, TamagotchiCategoryStatus calls, TamagotchiOptions options)
    {
        if (availableCount == 0 || (calls.IsAvailable && !calls.IsFed))
        {
            return false;
        }

        if (availableCount < options.OverjoyedFedCategories)
        {
            return fed == availableCount;
        }

        return ratio >= options.OverjoyedThreshold || fed >= options.OverjoyedFedCategories;
    }

    /// <summary>Gets the mood of a fulfillment and the number of fully fed activities.</summary>
    /// <param name="ratio">The average fill of the available activities.</param>
    /// <param name="fedCategories">The number of fully fed activities.</param>
    /// <param name="options">Targets and thresholds.</param>
    /// <param name="allowGrumpyMood">Whether the elephant may become grumpy.</param>
    /// <param name="callsGateOpen">
    /// Whether the conversations suffice for happiness (issue #91); otherwise the lower moods apply as usual.
    /// </param>
    public static TamagotchiMood ResolveMood(double ratio, int fedCategories, TamagotchiOptions options, bool allowGrumpyMood, bool callsGateOpen = true)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (callsGateOpen && (ratio >= options.HappyThreshold || fedCategories >= options.HappyFedCategories))
        {
            return TamagotchiMood.Happy;
        }

        return ratio < options.SadThreshold && allowGrumpyMood ? TamagotchiMood.Angry : TamagotchiMood.Sad;
    }
}
