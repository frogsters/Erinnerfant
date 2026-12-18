namespace Erinnerfant.Controls;

/// <summary>
/// Renders a single dynamic start-page widget card using the shared One Eli Stil card chrome (issue #149).
/// Uses a <see cref="Grid"/> root rather than <see cref="ContentPresenter"/> and never combines
/// <c>BindingContext</c> and <c>IsVisible</c> on the same Grid child.
/// </summary>
public partial class HomeWidgetHost : Grid
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HomeWidgetHost"/> class.
    /// </summary>
    public HomeWidgetHost()
    {
        InitializeComponent();
    }
}
