using Erinnerfant.Models;
using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

public class PlaceSuggestionPolicyTests
{
    private static readonly PlaceDetectionOptions Options = new();

    [Theory]
    [InlineData(1, PlaceDecisionKind.Collect)]
    [InlineData(2, PlaceDecisionKind.Collect)]
    [InlineData(3, PlaceDecisionKind.Suggest)]
    [InlineData(7, PlaceDecisionKind.Suggest)]
    public void NewLocation_IsSuggestedFromTheThirdVisit(int visits, PlaceDecisionKind expected) =>
        Assert.Equal(expected, PlaceSuggestionPolicy.Decide(Cluster(GeoTestData.At(0), visits), Array.Empty<Place>(), Options).Kind);

    [Fact]
    public void LocationInsideAManualPlace_CountsForThatPlace()
    {
        var home = Place(GeoTestData.At(30), PlaceSource.Manual, PlaceStatus.Active);

        var decision = PlaceSuggestionPolicy.Decide(Cluster(GeoTestData.At(0), 5), new[] { home }, Options);

        Assert.Equal(PlaceDecisionKind.LinkToPlace, decision.Kind);
        Assert.Same(home, decision.Place);
    }

    [Fact]
    public void LocationInsideADismissedPlace_IsSuppressed()
    {
        var dismissed = Place(GeoTestData.At(40), PlaceSource.AutoDetected, PlaceStatus.Dismissed);

        var decision = PlaceSuggestionPolicy.Decide(Cluster(GeoTestData.At(0), 9), new[] { dismissed }, Options);

        Assert.Equal(PlaceDecisionKind.Suppress, decision.Kind);
    }

    [Fact]
    public void SuppressedCluster_IsNeverSuggestedAgain()
    {
        var cluster = Cluster(GeoTestData.At(0), 12);
        cluster.IsSuppressed = true;

        Assert.Equal(PlaceDecisionKind.Suppress, PlaceSuggestionPolicy.Decide(cluster, Array.Empty<Place>(), Options).Kind);
    }

    [Fact]
    public void LinkedPlace_WinsOverDistance()
    {
        var linked = Place(GeoTestData.At(5_000), PlaceSource.AutoDetected, PlaceStatus.Suggested);
        var cluster = Cluster(GeoTestData.At(0), 4);
        cluster.PlaceId = linked.Id;

        Assert.Same(linked, PlaceSuggestionPolicy.Decide(cluster, new[] { linked }, Options).Place);
    }

    [Fact]
    public void PlaceFarAway_DoesNotCover()
    {
        var far = Place(GeoTestData.At(250), PlaceSource.Manual, PlaceStatus.Active);

        Assert.Equal(PlaceDecisionKind.Suggest, PlaceSuggestionPolicy.Decide(Cluster(GeoTestData.At(0), 3), new[] { far }, Options).Kind);
    }

    [Fact]
    public void Vehicle_NeverCoversALocation()
    {
        var vehicle = Place(GeoTestData.At(0), PlaceSource.Vehicle, PlaceStatus.Active);

        Assert.Null(PlaceSuggestionPolicy.FindCoveringPlace(new[] { vehicle }, GeoTestData.At(0)));
    }

    [Fact]
    public void FindCluster_TakesTheNearestWithinTheRadius()
    {
        var near = Cluster(GeoTestData.At(60), 1);
        var nearer = Cluster(GeoTestData.At(-20), 1);
        var far = Cluster(GeoTestData.At(400), 1);

        Assert.Same(nearer, PlaceSuggestionPolicy.FindCluster(new[] { near, nearer, far }, GeoTestData.At(0), 100));
        Assert.Null(PlaceSuggestionPolicy.FindCluster(new[] { far }, GeoTestData.At(0), 100));
    }

    private static LocationCluster Cluster(GeoCoordinate center, int visits) => new()
    {
        Id = Guid.NewGuid(),
        Latitude = center.Latitude,
        Longitude = center.Longitude,
        VisitCount = visits
    };

    private static Place Place(GeoCoordinate position, PlaceSource source, PlaceStatus status) =>
        PlaceRepositoryTests.NewPlace("Ort", source, status, position.Latitude, position.Longitude);
}
