using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>Card recommending Erinnerfant as the default phone app (issue #155).</summary>
public partial class DefaultDialerHintView : ContentView
{
    /// <summary>The hint shown by the card.</summary>
    public static readonly BindableProperty HintProperty = BindableProperty.Create(
        nameof(Hint), typeof(DefaultDialerHintViewModel), typeof(DefaultDialerHintView));

    /// <summary>Initializes a new instance of the <see cref="DefaultDialerHintView"/> class.</summary>
    public DefaultDialerHintView() => InitializeComponent();

    /// <summary>Gets or sets the hint shown by the card.</summary>
    public DefaultDialerHintViewModel? Hint
    {
        get => (DefaultDialerHintViewModel?)GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }
}
