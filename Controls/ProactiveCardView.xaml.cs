using Erinnerfant.Services.Theming;

namespace Erinnerfant.Controls;

/// <summary>
/// One proactive card of the central card system (issue #24), bound to a <see cref="ViewModels.ProactiveCardViewModel"/>.
/// </summary>
public partial class ProactiveCardView : ContentView
{
    /// <summary>Identifies the <see cref="IsTaskRow"/> property.</summary>
    public static readonly BindableProperty IsTaskRowProperty =
        BindableProperty.Create(nameof(IsTaskRow), typeof(bool), typeof(ProactiveCardView), false,
            propertyChanged: (bindable, _, _) => ((ProactiveCardView)bindable).ApplyTaskRow());

    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveCardView"/> class.
    /// </summary>
    public ProactiveCardView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets or sets whether the card is shown as a row of the task list (issue #87): flat, filled with the bottom color of
    /// the elephant landscape, with text and icon colors that stay readable on it.
    /// </summary>
    public bool IsTaskRow
    {
        get => (bool)GetValue(IsTaskRowProperty);
        set => SetValue(IsTaskRowProperty, value);
    }

    private void ApplyTaskRow()
    {
        if (!IsTaskRow)
        {
            return;
        }

        Card.IsTaskRow = true;
        TitleLabel.SetDynamicResource(Label.TextColorProperty, SceneGroundColorKeys.OnGround);
        TextLabel.SetDynamicResource(Label.TextColorProperty, SceneGroundColorKeys.OnGroundSecondary);

        // The calm and alert accents (secondary text, danger) do not keep their contrast on the landscape colors.
        IconLabel.Triggers.Clear();
        IconLabel.SetDynamicResource(Label.TextColorProperty, SceneGroundColorKeys.OnGround);
    }
}
