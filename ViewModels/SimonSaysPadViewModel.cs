using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One of the four pads of "Klangfolge" (issue #46): its color, a shape for color-blind players, the description for
/// screen readers and whether it lights up right now.
/// </summary>
public sealed partial class SimonSaysPadViewModel : ObservableObject
{
    [ObservableProperty]
    private bool isLit;

    /// <summary>
    /// Initializes a new instance of the <see cref="SimonSaysPadViewModel"/> class.
    /// </summary>
    public SimonSaysPadViewModel(SimonPad pad)
    {
        Pad = pad;
        Symbol = SymbolOf(pad);
        Description = string.Format(CultureInfo.CurrentCulture, AppResources.SimonSaysPadDescriptionFormat, SimonSaysBriefing.NameOf(pad), SimonSaysBriefing.ToneOf(pad));
    }

    /// <summary>Gets the pad.</summary>
    public SimonPad Pad { get; }

    /// <summary>Gets the shape on the pad, so it is recognized without telling the colors apart.</summary>
    public string Symbol { get; }

    /// <summary>Gets the text screen readers read for the pad.</summary>
    public string Description { get; }

    private static string SymbolOf(SimonPad pad) => pad switch
    {
        SimonPad.Red => "●",
        SimonPad.Blue => "▲",
        SimonPad.Yellow => "■",
        SimonPad.Green => "◆",
        _ => throw new ArgumentOutOfRangeException(nameof(pad), pad, "Unknown pad.")
    };
}
