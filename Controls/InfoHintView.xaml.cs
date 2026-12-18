using System.Globalization;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;

namespace Erinnerfant.Controls;

/// <summary>
/// A discreet "?" button that shows the detailed explanation of a setting or section in a dialog on demand (issue #131).
/// </summary>
public partial class InfoHintView : ContentView
{
    /// <summary>Identifies the <see cref="Title"/> bindable property.</summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(InfoHintView), string.Empty, propertyChanged: OnTextChanged);

    /// <summary>Identifies the <see cref="Text"/> bindable property.</summary>
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(InfoHintView), string.Empty, propertyChanged: OnTextChanged);

    /// <summary>
    /// Initializes a new instance of the <see cref="InfoHintView"/> class.
    /// </summary>
    public InfoHintView()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the name of the setting or section, used as the dialog title and in the accessible name.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the detailed explanation shown in the dialog.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets the accessible name, e.g. "Erklärung: App fixieren".</summary>
    public string AccessibleName => string.Format(CultureInfo.CurrentCulture, AppResources.InfoHintDescriptionFormat, Title);

    private static void OnTextChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((InfoHintView)bindable).OnPropertyChanged(nameof(AccessibleName));

    private async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            return;
        }

        var dialogs = Handler?.MauiContext?.Services.GetService<IDialogService>()
            ?? IPlatformApplication.Current?.Services.GetService<IDialogService>();
        if (dialogs is null)
        {
            return;
        }

        SemanticScreenReader.Default.Announce(Text);
        await dialogs.AlertAsync(Title, Text, AppResources.CommonClose);
    }
}
