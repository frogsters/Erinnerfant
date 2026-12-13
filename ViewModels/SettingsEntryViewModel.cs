using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One row of a One UI style settings card (issue #74): a colored round icon, a bold title and a gray subtitle,
/// opening a settings group or an existing settings area.
/// </summary>
public partial class SettingsEntryViewModel
{
    /// <summary>Separator between the keywords of a group subtitle.</summary>
    public const string KeywordSeparator = " • ";

    private readonly Func<Task> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsEntryViewModel"/> class.
    /// </summary>
    public SettingsEntryViewModel(string title, string subtitle, string glyph, Func<Task> open, bool showsDivider)
    {
        Title = title;
        Subtitle = subtitle;
        Glyph = glyph;
        ShowsDivider = showsDivider;
        _open = open;
    }

    /// <summary>Gets the bold title.</summary>
    public string Title { get; }

    /// <summary>Gets the gray subtitle beneath the title.</summary>
    public string Subtitle { get; }

    /// <summary>Gets the icon glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets a value indicating whether a thin divider follows this row inside its card.</summary>
    public bool ShowsDivider { get; }

    /// <summary>Gets the name read by screen readers.</summary>
    public string AccessibleName =>
        string.Format(CultureInfo.CurrentCulture, AppResources.SettingsTileAccessibleNameFormat, Title, Subtitle);

    [RelayCommand]
    private Task OpenAsync() => _open();

    /// <summary>Joins keywords into a subtitle separated by " • ".</summary>
    public static string JoinKeywords(IEnumerable<string> keywords) => string.Join(KeywordSeparator, keywords);
}
