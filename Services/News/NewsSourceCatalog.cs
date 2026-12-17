using Erinnerfant.Models;

namespace Erinnerfant.Services.News;

/// <summary>
/// Built-in DACH news sources, all disabled by default until explicitly activated by the user or caregiver (issue #120).
/// </summary>
public static class NewsSourceCatalog
{
    /// <summary>Identifier of derStandard.at (Austria).</summary>
    public const string DerStandardId = "at-derstandard";

    /// <summary>Identifier of ORF.at (Austria).</summary>
    public const string OrfId = "at-orf";

    /// <summary>Identifier of tagesschau.de (Germany).</summary>
    public const string TagesschauId = "de-tagesschau";

    /// <summary>Identifier of Deutschlandfunk (Germany).</summary>
    public const string DeutschlandfunkId = "de-deutschlandfunk";

    /// <summary>Identifier of SRF News (Switzerland).</summary>
    public const string SrfNewsId = "ch-srf";

    /// <summary>
    /// Gets all pre-configured DACH sources in display order with <see cref="NewsSource.IsEnabled"/> set to
    /// <see langword="false"/>.
    /// </summary>
    public static IReadOnlyList<NewsSource> Preconfigured { get; } =
    [
        new(
            DerStandardId,
            "derStandard.at",
            "https://www.derstandard.at/rss",
            NewsCountry.Austria,
            IsPreconfigured: true,
            IsEnabled: false,
            AttributionText: "Artikel von derStandard.at",
            TermsHintKey: "NewsTermsDerStandard"),
        new(
            OrfId,
            "ORF.at",
            "https://rss.orf.at/news.xml",
            NewsCountry.Austria,
            IsPreconfigured: true,
            IsEnabled: false,
            AttributionText: "ORF.at",
            TermsHintKey: "NewsTermsNonCommercial"),
        new(
            TagesschauId,
            "tagesschau.de",
            "https://www.tagesschau.de/infoservices/alle-meldungen-100~rss2.xml",
            NewsCountry.Germany,
            IsPreconfigured: true,
            IsEnabled: false,
            AttributionText: "tagesschau.de",
            TermsHintKey: "NewsTermsNonCommercial"),
        new(
            DeutschlandfunkId,
            "Deutschlandfunk",
            "https://www.deutschlandfunk.de/nachrichten-100.rss",
            NewsCountry.Germany,
            IsPreconfigured: true,
            IsEnabled: false,
            AttributionText: "Deutschlandfunk",
            TermsHintKey: "NewsTermsNonCommercial"),
        new(
            SrfNewsId,
            "SRF News",
            "https://www.srf.ch/news/bnf/rss/1646",
            NewsCountry.Switzerland,
            IsPreconfigured: true,
            IsEnabled: false,
            AttributionText: "SRF News",
            TermsHintKey: "NewsTermsNonCommercial"),
    ];

    /// <summary>Finds a pre-configured source by its <paramref name="id"/>, or returns <see langword="null"/>.</summary>
    public static NewsSource? FindById(string? id) =>
        Preconfigured.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.Ordinal));
}
