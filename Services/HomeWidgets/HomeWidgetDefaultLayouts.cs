using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Builds the default start-page widget layout for each everyday capability tier (issue #149).
/// Note: The header with Eli, help strip, status banners, task bar and Today area stay fixed at the top
/// and are never part of the configurable widget list.
/// </summary>
public static class HomeWidgetDefaultLayouts
{
    /// <summary>
    /// Determines the effective start-page support tier from <see cref="CapabilityProfile.Memory"/>
    /// and <see cref="CapabilityProfile.PhoneExperience"/>.
    /// </summary>
    public static CapabilityLevel ResolveTier(CapabilityProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.Memory == CapabilityLevel.StrongSupport || profile.PhoneExperience == CapabilityLevel.StrongSupport)
        {
            return CapabilityLevel.StrongSupport;
        }

        if (profile.Memory == CapabilityLevel.Independent && profile.PhoneExperience == CapabilityLevel.Independent)
        {
            return CapabilityLevel.Independent;
        }

        return CapabilityLevel.SomeSupport;
    }

    /// <summary>Creates a fresh default widget layout for <paramref name="profile"/>.</summary>
    public static IReadOnlyList<HomeWidgetInstance> CreateForProfile(CapabilityProfile profile, DateTime? utcNow = null) =>
        CreateForTier(ResolveTier(profile), utcNow);

    /// <summary>Creates a fresh default widget layout for <paramref name="tier"/>.</summary>
    public static IReadOnlyList<HomeWidgetInstance> CreateForTier(CapabilityLevel tier, DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        var entries = tier switch
        {
            CapabilityLevel.Independent => new (string TypeKey, HomeWidgetSize Size, string? Config)[]
            {
                (HomeWidgetTypes.GamesContinue, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.ContactsFavorites, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.AppointmentsUpcoming, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.ListsOpen, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.PlacesMyPlaces, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.GalleriesRotatingPhotos, HomeWidgetSize.Large, null),
                (HomeWidgetTypes.GamesOverview, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.NewsHeadlines, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.AppsQuickLaunch, HomeWidgetSize.Wide, null),
            },
            CapabilityLevel.StrongSupport => new (string TypeKey, HomeWidgetSize Size, string? Config)[]
            {
                (HomeWidgetTypes.ContactsFavorites, HomeWidgetSize.Large, null),
                (HomeWidgetTypes.ListsOpen, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.GalleriesRotatingPhotos, HomeWidgetSize.Large, null),
                (HomeWidgetTypes.AppsQuickLaunch, HomeWidgetSize.Wide, null),
            },
            _ => new (string TypeKey, HomeWidgetSize Size, string? Config)[]
            {
                (HomeWidgetTypes.GamesContinue, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.ContactsFavorites, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.PlacesMyPlaces, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.ListsOpen, HomeWidgetSize.Wide, null),
                (HomeWidgetTypes.GalleriesRotatingPhotos, HomeWidgetSize.Large, null),
                (HomeWidgetTypes.AppsQuickLaunch, HomeWidgetSize.Wide, null),
            },
        };

        var result = new List<HomeWidgetInstance>(entries.Length);
        for (var i = 0; i < entries.Length; i++)
        {
            result.Add(new HomeWidgetInstance
            {
                Id = Guid.NewGuid(),
                TypeKey = entries[i].TypeKey,
                Position = i,
                Size = entries[i].Size,
                IsVisible = true,
                ConfigJson = entries[i].Config ?? "{}",
                UpdatedAtUtc = now
            });
        }

        return result;
    }
}
