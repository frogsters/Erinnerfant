using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Services.Places;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The always visible location tracking indicator: whether positions are recorded and in which power mode.
/// One instance follows <see cref="IPlaceTrackingService.StatusChanged"/> for the whole app.
/// </summary>
public partial class TrackingIndicatorViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsActive), nameof(StatusText), nameof(ModeText), nameof(HasModeText), nameof(StatusGlyph), nameof(ModeGlyph), nameof(AccessibleText))]
    private TrackingStatus status;

    /// <summary>
    /// Initializes a new instance of the <see cref="TrackingIndicatorViewModel"/> class.
    /// </summary>
    public TrackingIndicatorViewModel(IPlaceTrackingService tracking)
    {
        status = tracking.Status;
        tracking.StatusChanged += (_, newStatus) => MainThread.BeginInvokeOnMainThread(() => Status = newStatus);
    }

    /// <summary>Gets a value indicating whether positions are being recorded.</summary>
    public bool IsActive => Status.IsActive;

    /// <summary>Gets the headline, e.g. "Ortung ist eingeschaltet".</summary>
    public string StatusText => PlacePresentation.GetStatusText(Status);

    /// <summary>Gets the power mode line; empty while not active.</summary>
    public string ModeText => PlacePresentation.GetModeText(Status);

    /// <summary>Gets a value indicating whether <see cref="ModeText"/> is shown.</summary>
    public bool HasModeText => !string.IsNullOrEmpty(ModeText);

    /// <summary>Gets the glyph of the tracking state.</summary>
    public string StatusGlyph => PlacePresentation.GetStatusGlyph(Status);

    /// <summary>Gets the glyph of the power mode; empty while not active.</summary>
    public string ModeGlyph => PlacePresentation.GetModeGlyph(Status);

    /// <summary>Gets the text read by screen readers.</summary>
    public string AccessibleText => HasModeText ? $"{StatusText}. {ModeText}" : StatusText;
}
