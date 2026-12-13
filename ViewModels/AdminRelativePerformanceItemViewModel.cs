using System.Globalization;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Metrics;

namespace Erinnerfant.ViewModels;

/// <summary>One game's mean relative values on the admin dashboard (issue #57).</summary>
public sealed class AdminRelativePerformanceItemViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AdminRelativePerformanceItemViewModel"/> class.
    /// </summary>
    /// <param name="performance">The game's summary.</param>
    public AdminRelativePerformanceItemViewModel(GameRelativePerformance performance)
    {
        ArgumentNullException.ThrowIfNull(performance);
        Title = QuizPresentation.GetTitle(performance.QuizType);
        var parts = new List<string>();
        Add(parts, AppResources.AdminRelativeTimeFormat, performance.Time);
        Add(parts, AppResources.AdminRelativeMovesFormat, performance.Moves);
        Add(parts, AppResources.AdminRelativeDeviationFormat, performance.Deviation);
        Values = string.Join(" · ", parts);
        RoundsText = performance.Rounds == 1
            ? AppResources.AdminRelativeRoundsOne
            : string.Format(CultureInfo.CurrentCulture, AppResources.AdminRelativeRoundsFormat, performance.Rounds);
    }

    /// <summary>Gets the name of the game.</summary>
    public string Title { get; }

    /// <summary>Gets the relative values, e.g. "Zeit 1,2× · Züge 1,4×".</summary>
    public string Values { get; }

    /// <summary>Gets the number of rounds the values are based on.</summary>
    public string RoundsText { get; }

    /// <summary>Gets the text announced by screen readers.</summary>
    public string AccessibleName => string.Join(", ", Title, Values, RoundsText);

    private static void Add(List<string> parts, string format, double? value)
    {
        if (value is { } ratio)
        {
            parts.Add(string.Format(CultureInfo.CurrentCulture, format, ratio.ToString("0.0#", CultureInfo.CurrentCulture)));
        }
    }
}
