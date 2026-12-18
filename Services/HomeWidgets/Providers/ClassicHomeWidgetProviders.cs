using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.HomeWidgets.Providers;

/// <summary>
/// Base provider for the classic start-page sections rendered by their dedicated section view models
/// while being ordered, toggled and configured through the unified widget catalog (issue #149).
/// </summary>
public abstract class ClassicSectionWidgetProvider : IHomeWidgetProvider
{
    private readonly IFeatureFlagService _features;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ClassicSectionWidgetProvider"/> class.
    /// </summary>
    protected ClassicSectionWidgetProvider(IFeatureFlagService features, ILogger logger)
    {
        _features = features ?? throw new ArgumentNullException(nameof(features));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public abstract HomeWidgetDescriptor Descriptor { get; }

    /// <inheritdoc />
    public virtual IReadOnlyList<HomeWidgetOption> Options => Array.Empty<HomeWidgetOption>();

    /// <inheritdoc />
    public virtual Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default)
    {
        if (Descriptor.RequiredFeature is not null && !_features.IsEnabled(Descriptor.RequiredFeature))
        {
            return Task.FromResult(HomeWidgetAvailability.HiddenFeatureOff);
        }

        return Task.FromResult(HomeWidgetAvailability.Available);
    }

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance) =>
        new HomeWidgetCardViewModel(instance, _logger)
        {
            Title = Descriptor.Title,
            Glyph = Descriptor.Glyph,
            Subtitle = Descriptor.Description,
            AccessibleDescription = Descriptor.Title
        };
}

/// <summary>Provider for the favorite contacts section with caregiver manual sorting (issues #96, #149).</summary>
public sealed class ContactsFavoritesWidgetProvider : ClassicSectionWidgetProvider
{
    /// <summary>Initializes a new instance of the <see cref="ContactsFavoritesWidgetProvider"/> class.</summary>
    public ContactsFavoritesWidgetProvider(IFeatureFlagService features, ILogger<ContactsFavoritesWidgetProvider> logger)
        : base(features, logger)
    {
    }

    /// <inheritdoc />
    public override HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.ContactsFavorites,
        HomeWidgetCategory.PhoneAndContacts,
        AppResources.HomeWidgetContactsFavoritesTitle,
        AppResources.HomeWidgetContactsFavoritesDesc,
        Icons.Contacts,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide,
        AllowMultiple: false,
        IsConfigurable: true,
        RequiredFeature: FeatureNames.Contacts);

    /// <inheritdoc />
    public override IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("contactOrder", AppResources.HomeWidgetContactsSortTitle, HomeWidgetOptionKind.ContactOrder)
    ];
}

/// <summary>Provider for the saved places section (issue #149).</summary>
public sealed class PlacesMyPlacesWidgetProvider : ClassicSectionWidgetProvider
{
    /// <summary>Initializes a new instance of the <see cref="PlacesMyPlacesWidgetProvider"/> class.</summary>
    public PlacesMyPlacesWidgetProvider(IFeatureFlagService features, ILogger<PlacesMyPlacesWidgetProvider> logger)
        : base(features, logger)
    {
    }

    /// <inheritdoc />
    public override HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.PlacesMyPlaces,
        HomeWidgetCategory.Places,
        AppResources.HomeWidgetPlacesMyPlacesTitle,
        AppResources.HomeWidgetPlacesMyPlacesDesc,
        Icons.Place,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide,
        AllowMultiple: false,
        IsConfigurable: true,
        RequiredFeature: FeatureNames.Places);

    /// <inheritdoc />
    public override IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("places", AppResources.HomeWidgetPlacesMyPlacesTitle, HomeWidgetOptionKind.PlaceSelection)
    ];
}

/// <summary>Provider for the open lists section (issue #149).</summary>
public sealed class ListsOpenWidgetProvider : ClassicSectionWidgetProvider
{
    /// <summary>Initializes a new instance of the <see cref="ListsOpenWidgetProvider"/> class.</summary>
    public ListsOpenWidgetProvider(IFeatureFlagService features, ILogger<ListsOpenWidgetProvider> logger)
        : base(features, logger)
    {
    }

    /// <inheritdoc />
    public override HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.ListsOpen,
        HomeWidgetCategory.Lists,
        AppResources.HomeWidgetListsOpenTitle,
        AppResources.HomeWidgetListsOpenDesc,
        Icons.Lists,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide,
        AllowMultiple: false,
        IsConfigurable: false,
        RequiredFeature: FeatureNames.Lists);
}

/// <summary>Provider for the upcoming appointments section (issues #100, #149).</summary>
public sealed class AppointmentsUpcomingWidgetProvider : ClassicSectionWidgetProvider
{
    /// <summary>Initializes a new instance of the <see cref="AppointmentsUpcomingWidgetProvider"/> class.</summary>
    public AppointmentsUpcomingWidgetProvider(IFeatureFlagService features, ILogger<AppointmentsUpcomingWidgetProvider> logger)
        : base(features, logger)
    {
    }

    /// <inheritdoc />
    public override HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.AppointmentsUpcoming,
        HomeWidgetCategory.Appointments,
        AppResources.HomeWidgetAppointmentsUpcomingTitle,
        AppResources.HomeWidgetAppointmentsUpcomingDesc,
        Icons.Appointments,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide,
        AllowMultiple: false,
        IsConfigurable: false,
        RequiredFeature: FeatureNames.Appointments);
}

/// <summary>Provider for the rotating memory photos widget (issues #128, #149).</summary>
public sealed class GalleriesRotatingPhotosWidgetProvider : ClassicSectionWidgetProvider
{
    /// <summary>Initializes a new instance of the <see cref="GalleriesRotatingPhotosWidgetProvider"/> class.</summary>
    public GalleriesRotatingPhotosWidgetProvider(IFeatureFlagService features, ILogger<GalleriesRotatingPhotosWidgetProvider> logger)
        : base(features, logger)
    {
    }

    /// <inheritdoc />
    public override HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.GalleriesRotatingPhotos,
        HomeWidgetCategory.Galleries,
        AppResources.HomeWidgetGalleriesRotatingTitle,
        AppResources.HomeWidgetGalleriesRotatingDesc,
        Icons.PhotoLibrary,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Large,
        AllowMultiple: false,
        IsConfigurable: false);
}

/// <summary>Provider for the quick-launch external apps section (issue #149).</summary>
public sealed class AppsQuickLaunchWidgetProvider : ClassicSectionWidgetProvider
{
    /// <summary>Initializes a new instance of the <see cref="AppsQuickLaunchWidgetProvider"/> class.</summary>
    public AppsQuickLaunchWidgetProvider(IFeatureFlagService features, ILogger<AppsQuickLaunchWidgetProvider> logger)
        : base(features, logger)
    {
    }

    /// <inheritdoc />
    public override HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.AppsQuickLaunch,
        HomeWidgetCategory.Apps,
        AppResources.HomeWidgetAppsQuickLaunchTitle,
        AppResources.HomeWidgetAppsQuickLaunchDesc,
        Icons.Apps,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide,
        AllowMultiple: false,
        IsConfigurable: false);
}

/// <summary>Provider for the continue-open-game widget (issues #27, #149).</summary>
public sealed class GamesContinueWidgetProvider : ClassicSectionWidgetProvider
{
    /// <summary>Initializes a new instance of the <see cref="GamesContinueWidgetProvider"/> class.</summary>
    public GamesContinueWidgetProvider(IFeatureFlagService features, ILogger<GamesContinueWidgetProvider> logger)
        : base(features, logger)
    {
    }

    /// <inheritdoc />
    public override HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.GamesContinue,
        HomeWidgetCategory.Games,
        AppResources.HomeWidgetGamesContinueTitle,
        AppResources.HomeWidgetGamesContinueDesc,
        Icons.PlayCircle,
        [HomeWidgetSize.Wide],
        HomeWidgetSize.Wide,
        AllowMultiple: false,
        IsConfigurable: false,
        RequiredFeature: FeatureNames.Games);
}
