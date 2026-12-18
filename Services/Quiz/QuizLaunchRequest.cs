using System.Globalization;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The launch parameters of a quiz round with a chosen question source (issues #49, #138), passed as Shell navigation
/// parameters, e.g. <c>source=diary&amp;day=2026-12-12&amp;morning=true</c>.
/// </summary>
/// <param name="Source">The question source.</param>
/// <param name="Day">The day of the round.</param>
/// <param name="IsMorningRoutine">Whether the round finishes the morning routine of <paramref name="Day"/>.</param>
public sealed record QuizLaunchRequest(QuizQuestionSourceKind Source, DateOnly Day, bool IsMorningRoutine = false)
{
    /// <summary>The parameter naming the source.</summary>
    public const string SourceParameter = "source";

    /// <summary>The parameter naming the day as <c>yyyy-MM-dd</c>.</summary>
    public const string DayParameter = "day";

    /// <summary>The parameter marking the morning routine.</summary>
    public const string MorningRoutineParameter = "morning";

    /// <summary>The value of <see cref="SourceParameter"/> for the diary source.</summary>
    public const string DiaryValue = "diary";

    /// <summary>The value of <see cref="SourceParameter"/> for the catalog source.</summary>
    public const string CatalogValue = "catalog";

    /// <summary>The value of <see cref="SourceParameter"/> for the local knowledge database source (issue #139).</summary>
    public const string KnowledgeValue = "knowledge";

    /// <summary>The value of <see cref="SourceParameter"/> for the picture riddle source (issue #141).</summary>
    public const string PictureRiddleValue = "pictureriddle";

    private const string DayFormat = "yyyy-MM-dd";

    /// <summary>Creates the launch of the morning routine's diary quiz.</summary>
    public static QuizLaunchRequest ForMorningRoutine(DateOnly day) => new(QuizQuestionSourceKind.Diary, day, IsMorningRoutine: true);

    /// <summary>Creates the launch of a picture riddle round (issue #142).</summary>
    public static QuizLaunchRequest ForPictureRiddle(DateOnly day) => new(QuizQuestionSourceKind.PictureRiddle, day);

    /// <summary>Creates the launch of a personal knowledge quiz round (issue #139).</summary>
    public static QuizLaunchRequest ForKnowledge(DateOnly day) => new(QuizQuestionSourceKind.Knowledge, day);

    /// <summary>Gets the navigation parameters.</summary>
    public IDictionary<string, object> ToParameters() => new Dictionary<string, object>(StringComparer.Ordinal)
    {
        [SourceParameter] = Source switch
        {
            QuizQuestionSourceKind.Diary => DiaryValue,
            QuizQuestionSourceKind.Knowledge => KnowledgeValue,
            QuizQuestionSourceKind.PictureRiddle => PictureRiddleValue,
            _ => CatalogValue
        },
        [DayParameter] = Day.ToString(DayFormat, CultureInfo.InvariantCulture),
        [MorningRoutineParameter] = IsMorningRoutine ? "true" : "false"
    };

    /// <summary>Reads the launch from navigation parameters; missing or invalid values fall back to the catalog on <paramref name="today"/>.</summary>
    /// <param name="query">The navigation parameters.</param>
    /// <param name="today">The current local day.</param>
    public static QuizLaunchRequest Parse(IDictionary<string, object>? query, DateOnly today)
    {
        string? Read(string key) =>
            query is not null && query.TryGetValue(key, out var value) ? Convert.ToString(value, CultureInfo.InvariantCulture) : null;

        var rawSource = Read(SourceParameter);
        var source = string.Equals(rawSource, DiaryValue, StringComparison.OrdinalIgnoreCase) ? QuizQuestionSourceKind.Diary
            : string.Equals(rawSource, KnowledgeValue, StringComparison.OrdinalIgnoreCase) ? QuizQuestionSourceKind.Knowledge
            : string.Equals(rawSource, PictureRiddleValue, StringComparison.OrdinalIgnoreCase) ? QuizQuestionSourceKind.PictureRiddle
            : QuizQuestionSourceKind.Catalog;
        var day = DateOnly.TryParseExact(Read(DayParameter), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : today;
        var isMorning = bool.TryParse(Read(MorningRoutineParameter), out var flag) && flag;
        return new QuizLaunchRequest(source, day, isMorning);
    }
}
