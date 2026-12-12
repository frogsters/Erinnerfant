using System.Globalization;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>One of the four color buttons of "Startampel" (issue #45), with its name for color-blind and screen-reader users.</summary>
public sealed class StroopColorOptionViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StroopColorOptionViewModel"/> class.
    /// </summary>
    public StroopColorOptionViewModel(StroopColor color)
    {
        Color = color;
        Name = StroopBriefing.NameOf(color);
        Description = string.Format(CultureInfo.CurrentCulture, AppResources.StroopColorButtonDescriptionFormat, Name);
    }

    /// <summary>Gets the color.</summary>
    public StroopColor Color { get; }

    /// <summary>Gets the German name of the color.</summary>
    public string Name { get; }

    /// <summary>Gets the text screen readers read for the button.</summary>
    public string Description { get; }
}
