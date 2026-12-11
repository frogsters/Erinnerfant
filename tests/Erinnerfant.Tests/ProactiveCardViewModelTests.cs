using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

public sealed class ProactiveCardViewModelTests
{
    [Theory]
    [InlineData("Anna Huber", "AH")]
    [InlineData("anna", "A")]
    [InlineData("Anna Maria Huber", "AH")]
    [InlineData("  ", "")]
    [InlineData(null, "")]
    [InlineData("(Nachbar) Ben", "B")]
    public void GetInitials_TakesTheFirstAndLastWord(string? name, string expected)
    {
        Assert.Equal(expected, ProactiveCardViewModel.GetInitials(name));
    }

    [Fact]
    public void ContactCard_WithoutPhoto_ShowsInitials()
    {
        var card = Create(new ProactiveCard { CardType = ProactiveCardType.ContactReminder, Title = "Anna Huber" });

        Assert.False(card.HasPhoto);
        Assert.True(card.ShowsInitials);
        Assert.False(card.ShowsIcon);
        Assert.Equal("AH", card.Initials);
    }

    [Fact]
    public void ContactCard_WithPhoto_ShowsThePhoto()
    {
        var card = Create(new ProactiveCard { CardType = ProactiveCardType.ContactReminder, Title = "Anna", AvatarPath = "content://photo" });

        Assert.True(card.HasPhoto);
        Assert.Equal("content://photo", card.AvatarPath);
    }

    [Theory]
    [InlineData(ProactiveCardType.General, Icons.Notifications)]
    [InlineData(ProactiveCardType.Appointment, Icons.Appointments)]
    [InlineData(ProactiveCardType.Movement, Icons.Walk)]
    [InlineData(ProactiveCardType.QuizInvitation, Icons.Quiz)]
    [InlineData(ProactiveCardType.OpenGame, Icons.PlayCircle)]
    public void OtherCards_ShowTheTypeIcon(ProactiveCardType type, string icon)
    {
        var card = Create(new ProactiveCard { CardType = type, Title = "Hinweis" });

        Assert.True(card.ShowsIcon);
        Assert.Equal(icon, card.IconGlyph);
    }

    [Theory]
    [InlineData(ProactiveCardAccent.Primary, false, false)]
    [InlineData(ProactiveCardAccent.Calm, true, false)]
    [InlineData(ProactiveCardAccent.Alert, false, true)]
    public void Accent_SelectsTheIconColor(ProactiveCardAccent accent, bool calm, bool alert)
    {
        var card = Create(new ProactiveCard { Title = "Hinweis", Accent = accent });

        Assert.Equal(accent, card.Accent);
        Assert.Equal(calm, card.IsCalmAccent);
        Assert.Equal(alert, card.IsAlertAccent);
    }

    [Fact]
    public void OwnIcon_WinsOverTheTypeIcon()
    {
        Assert.Equal(Icons.Car, Create(new ProactiveCard { CardType = ProactiveCardType.Movement, Title = "Fahrt", IconGlyph = Icons.Car }).IconGlyph);
    }

    [Fact]
    public void WithoutSecondaryActions_TheThreeDotButtonIsHidden()
    {
        var card = Create(new ProactiveCard { Title = "Hinweis" });

        Assert.False(card.HasSecondaryActions);
        Assert.Null(card.SecondaryCommand);
    }

    [Fact]
    public void WithSecondaryActions_TheThreeDotButtonOpensThem()
    {
        var card = Create(new ProactiveCard { Title = "Hinweis", SecondaryActions = ProactiveCardSecondaryActions.Dismiss });

        Assert.Same(card.ShowActionsCommand, card.SecondaryCommand);
    }

    [Fact]
    public void AccessibleTexts_NameTheCardAndTheCall()
    {
        var card = Create(new ProactiveCard { Title = "Anna", ShortText = "Ruf doch Anna an.", PrimaryAction = ProactiveCardAction.Call });

        Assert.Equal("Anna. Ruf doch Anna an.", card.AccessibleText);
        Assert.StartsWith("Tippen ruft Anna an.", card.AccessibleHint);
    }

    private static ProactiveCardViewModel Create(ProactiveCard card) =>
        new(card, _ => Task.CompletedTask, _ => Task.CompletedTask);
}
