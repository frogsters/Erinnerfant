using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Home.Maui;

/// <summary>
/// Adds the icon-only "Start" action to the header of the settings pages, so the caregiver always has a visible way back
/// to the start page; the settings are not in the bottom navigation (issue #147).
/// </summary>
/// <remarks>
/// The action follows <c>docs/DESIGN.md</c> §7: the same home icon as the start tab, always in the same place on the
/// right of the header, with a semantic description. It calls <see cref="IHomeNavigationService.GoHomeAsync"/>, so every
/// stack is emptied. Pages that hide the shell navigation bar or bring their own title view are left unchanged, and a
/// page gets the action only once.
/// </remarks>
public static class SettingsHomeHeader
{
    private static readonly BindableProperty IsAddedProperty = BindableProperty.CreateAttached(
        "IsAdded",
        typeof(bool),
        typeof(SettingsHomeHeader),
        false);

    /// <summary>Adds the "Start" action to <paramref name="page"/> if it is not there yet.</summary>
    /// <param name="page">The visible settings page.</param>
    /// <param name="home">The home navigation.</param>
    public static void Attach(Page page, IHomeNavigationService home)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(home);

        if ((bool)page.GetValue(IsAddedProperty)
            || !Shell.GetNavBarIsVisible(page)
            || Shell.GetTitleView(page) is not null)
        {
            return;
        }

        page.SetValue(IsAddedProperty, true);

        var title = new Label
        {
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            FontSize = 20
        };
        title.SetBinding(Label.TextProperty, new Binding(nameof(Page.Title), source: page));
        title.SetDynamicResource(Label.TextColorProperty, "TextPrimary");

        var start = new ImageButton
        {
            Source = new FontImageSource
            {
                FontFamily = Icons.FontAlias,
                Glyph = Icons.Home,
                Size = 28
            },
            BackgroundColor = Colors.Transparent,
            WidthRequest = 48,
            HeightRequest = 48,
            Padding = 8,
            VerticalOptions = LayoutOptions.Center
        };
        SemanticProperties.SetDescription(start, AppResources.SettingsHomeButtonDescription);
        ToolTipProperties.SetText(start, AppResources.SettingsHomeButtonDescription);
        start.Clicked += (_, _) => _ = home.GoHomeAsync();

        var header = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
            ColumnSpacing = 8
        };
        header.Add(title, 0);
        header.Add(start, 1);
        Shell.SetTitleView(page, header);

        // The glyph follows the theme and contrast setting, which replace the color resources.
        if (Application.Current is { } app)
        {
            app.RequestedThemeChanged += (_, _) =>
            {
                if (start.Source is FontImageSource glyph)
                {
                    glyph.Color = GetTextColor();
                }
            };
        }
    }

    private static Color GetTextColor() =>
        Application.Current?.Resources.TryGetValue("TextPrimary", out var value) == true && value is Color color
            ? color
            : Colors.Black;
}
