using BruTile.Cache;
using BruTile.Predefined;
using BruTile.Web;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Theming;
using Mapsui;
using Mapsui.Layers;
using Mapsui.Nts;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling.Layers;
using NetTopologySuite.Geometries;
using Brush = Mapsui.Styles.Brush;
using Map = Mapsui.Map;
using MapsuiColor = Mapsui.Styles.Color;

namespace Erinnerfant.Controls;

/// <summary>
/// Builds the Mapsui maps of the places overview (issue #77): OpenStreetMap tiles with a passive local file cache, an
/// own user agent and no preloading, plus the pins and detection circles of the places.
/// </summary>
public static class PlacesMapFactory
{
    /// <summary>Key of the feature field holding the entry id.</summary>
    public const string IdField = "id";

    /// <summary>Name of the layer with the pins.</summary>
    public const string PinLayerName = "PlacePins";

    private const string TileUrl = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";

    private static readonly Lazy<HttpTileSource> TileSource = new(CreateTileSource);

    /// <summary>Gets the user agent sent with every tile request, as the OpenStreetMap tile policy asks for.</summary>
    public static string UserAgent => $"Erinnerfant/{AppInfo.Current.Version.Major}.{AppInfo.Current.Version.Minor} (+https://github.com/frogsters/Erinnerfant)";

    /// <summary>Creates a map with the tiles and the pins of <paramref name="rows"/>.</summary>
    public static Map Create(IEnumerable<(PlaceOverviewItem Item, bool Contrast)> rows)
    {
        var map = new Map();
        map.Layers.Add(new TileLayer(TileSource.Value) { Name = "OpenStreetMap" });
        var (circles, pins) = CreateLayers(rows);
        map.Layers.Add(circles);
        map.Layers.Add(pins);
        return map;
    }

    /// <summary>Zooms <paramref name="map"/> to <paramref name="bounds"/>.</summary>
    public static void ZoomTo(Map map, GeoBounds bounds)
    {
        var (minX, minY) = SphericalMercator.FromLonLat(bounds.West, bounds.South);
        var (maxX, maxY) = SphericalMercator.FromLonLat(bounds.East, bounds.North);
        map.Navigator.ZoomToBox(new MRect(minX, minY, maxX, maxY), MBoxFit.Fit);
    }

    /// <summary>Gets the entry id of a tapped feature, if any.</summary>
    public static Guid? IdOf(IFeature? feature) => feature?[IdField] is string text && Guid.TryParse(text, out var id) ? id : null;

    private static (MemoryLayer Circles, MemoryLayer Pins) CreateLayers(IEnumerable<(PlaceOverviewItem Item, bool Contrast)> rows)
    {
        var accent = AccentColor();
        var placeColor = ToMapsui(PlaceMapColors.ForPlace(accent));
        var suggestionColor = ToMapsui(PlaceMapColors.ForSuggestion(accent));
        var circles = new List<IFeature>();
        var pins = new List<IFeature>();
        foreach (var (item, contrast) in rows)
        {
            if (item.Position is not { } position)
            {
                continue;
            }

            var color = contrast ? suggestionColor : placeColor;
            var (x, y) = SphericalMercator.FromLonLat(position.Longitude, position.Latitude);
            var circle = new GeometryFeature(Circle(x, y, item.RadiusMeters, position.Latitude));
            circle.Styles.Add(new VectorStyle
            {
                Fill = new Brush(new MapsuiColor(color.R, color.G, color.B, 40)),
                Outline = new Pen(new MapsuiColor(color.R, color.G, color.B, 160), 2)
            });
            circles.Add(circle);

            var pin = new PointFeature(x, y);
            pin[IdField] = item.Id.ToString();
            pin.Styles.Add(new SymbolStyle
            {
                SymbolType = SymbolType.Ellipse,
                SymbolScale = 0.7,
                Fill = new Brush(color),
                Outline = new Pen(MapsuiColor.White, 3)
            });
            pins.Add(pin);
        }

        return (
            new MemoryLayer("PlaceCircles") { Features = circles, Style = null },
            new MemoryLayer(PinLayerName) { Features = pins, Style = null });
    }

    private static Polygon Circle(double x, double y, double radiusMeters, double latitude)
    {
        // Web Mercator stretches distances by 1/cos(latitude).
        var radius = radiusMeters / Math.Max(Math.Cos(latitude * Math.PI / 180), 0.01);
        var points = Enumerable.Range(0, 49)
            .Select(i => i * 2 * Math.PI / 48)
            .Select(a => new Coordinate(x + (radius * Math.Cos(a)), y + (radius * Math.Sin(a))))
            .ToArray();
        return new GeometryFactory().CreatePolygon(points);
    }

    // The theme always defines the accent; the text color only steps in should the map be built before the theme.
    private static RgbColor AccentColor()
    {
        var resources = Application.Current?.Resources;
        foreach (var key in new[] { ThemeColorKeys.Primary, ThemeColorKeys.TextPrimary })
        {
            if (resources?.TryGetValue(key, out var value) == true && value is Microsoft.Maui.Graphics.Color color)
            {
                return RgbColor.FromUnit(color.Red, color.Green, color.Blue);
            }
        }

        return RgbColor.FromUnit(Colors.DarkGray.Red, Colors.DarkGray.Green, Colors.DarkGray.Blue);
    }

    private static MapsuiColor ToMapsui(RgbColor color) => new(color.R, color.G, color.B, 255);

    private static HttpTileSource CreateTileSource()
    {
        // Passive cache only: tiles are stored when they are shown anyway, nothing is downloaded in advance.
        var cacheFolder = Path.Combine(FileSystem.AppDataDirectory, "tiles", "osm");
        var userAgent = UserAgent;
        return new HttpTileSource(
            new GlobalSphericalMercator(),
            TileUrl,
            name: "OpenStreetMap",
            persistentCache: new FileCache(cacheFolder, "png", TimeSpan.FromDays(30)),
            attribution: new BruTile.Attribution("© OpenStreetMap contributors", "https://www.openstreetmap.org/copyright"),
            configureHttpRequestMessage: request => request.Headers.UserAgent.ParseAdd(userAgent));
    }
}
