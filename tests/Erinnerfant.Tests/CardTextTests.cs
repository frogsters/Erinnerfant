using Erinnerfant.Services.Cards;

namespace Erinnerfant.Tests;

/// <summary>Guards the word-boundary pre-truncation of the card descriptions of issue #24.</summary>
public sealed class CardTextTests
{
    [Fact]
    public void DefaultMaxLength_IsAbout80Characters()
    {
        Assert.Equal(80, CardText.DefaultMaxLength);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("Ruf doch Anna an.", "Ruf doch Anna an.")]
    public void PreTruncate_KeepsShortTexts(string? text, string expected)
    {
        Assert.Equal(expected, CardText.PreTruncate(text));
    }

    [Fact]
    public void PreTruncate_CollapsesWhitespaceAndLineBreaks()
    {
        Assert.Equal("Termin beim Arzt um 10 Uhr", CardText.PreTruncate("  Termin\r\nbeim   Arzt\tum 10 Uhr \n"));
    }

    [Fact]
    public void PreTruncate_KeepsATextOfExactlyTheMaximumLength()
    {
        var text = new string('a', 39) + " " + new string('b', 40);

        Assert.Equal(text, CardText.PreTruncate(text));
    }

    [Fact]
    public void PreTruncate_CutsAtTheLastWordBoundaryAndAddsAnEllipsis()
    {
        const string text = "Du hast Mama seit drei Wochen nicht angerufen. Ruf doch mal wieder an, sie freut sich bestimmt sehr darüber.";

        var shortened = CardText.PreTruncate(text);

        Assert.Equal("Du hast Mama seit drei Wochen nicht angerufen. Ruf doch mal wieder an, sie…", shortened);
        Assert.True(shortened.Length <= CardText.DefaultMaxLength);
    }

    [Fact]
    public void PreTruncate_NeverCutsInsideAWord()
    {
        const string text = "Heute Nachmittag kommt die Physiotherapeutin zur Behandlung vorbei, bitte Handtuch bereitlegen";

        var shortened = CardText.PreTruncate(text, 40);

        Assert.EndsWith(CardText.Ellipsis, shortened);
        var kept = shortened[..^CardText.Ellipsis.Length];
        Assert.StartsWith(kept, text);
        Assert.Equal(' ', text[kept.Length]);
        Assert.True(shortened.Length <= 40);
    }

    [Fact]
    public void PreTruncate_UsesAWordBoundaryRightAtTheLimit()
    {
        var text = new string('a', 79) + " weiter";

        Assert.Equal(new string('a', 79) + CardText.Ellipsis, CardText.PreTruncate(text));
    }

    [Fact]
    public void PreTruncate_DropsTrailingPunctuationBeforeTheEllipsis()
    {
        Assert.Equal("Eins zwei, drei…", CardText.PreTruncate("Eins zwei, drei, vier fünf sechs", 17));
        Assert.Equal("Eins zwei…", CardText.PreTruncate("Eins zwei, drei vier", 13));
    }

    [Fact]
    public void PreTruncate_CutsASingleOverlongWordHard()
    {
        var text = "Donaudampfschifffahrtsgesellschaftskapitänsmützenabzeichenträgerinnenvereinigungsmitglied ist da";

        var shortened = CardText.PreTruncate(text, 30);

        Assert.Equal(text[..29] + CardText.Ellipsis, shortened);
        Assert.Equal(30, shortened.Length);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-5)]
    public void PreTruncate_RejectsTooSmallLimits(int maxLength)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CardText.PreTruncate("Text", maxLength));
    }
}
