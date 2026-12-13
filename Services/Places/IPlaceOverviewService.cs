namespace Erinnerfant.Services.Places;

/// <summary>Prepares the places overview with map and list (issue #77) from the stored places and clusters.</summary>
public interface IPlaceOverviewService
{
    /// <summary>Reads the current overview.</summary>
    Task<PlaceOverview> GetOverviewAsync(CancellationToken cancellationToken = default);
}
