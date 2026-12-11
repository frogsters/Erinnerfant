using Erinnerfant.Services.Calls;

namespace Erinnerfant.Tests;

public sealed class CallHelpersTests
{
    [Theory]
    [InlineData("Anna", "Mama", "0664", "Anna")]
    [InlineData(null, " Mama ", "0664", "Mama")]
    [InlineData(" ", null, "0664 1", "0664 1")]
    [InlineData(null, null, null, "Unbekannte Nummer")]
    public void CallerNames_PreferPersonThenContactThenNumber(string? person, string? contact, string? number, string expected)
    {
        Assert.Equal(expected, CallerNames.Resolve(person, contact, number));
    }

    [Theory]
    [InlineData(0, "unter 1 Minute")]
    [InlineData(29, "unter 1 Minute")]
    [InlineData(30, "1 Minute")]
    [InlineData(89, "1 Minute")]
    [InlineData(90, "2 Minuten")]
    [InlineData(600, "10 Minuten")]
    public void CallDurationFormatter_RoundsToWholeMinutes(int seconds, string expected)
    {
        Assert.Equal(expected, CallDurationFormatter.Format(seconds));
    }

    [Fact]
    public void CallNoteLaunch_ParsesOnlyTheCallNoteActionWithAValidId()
    {
        var id = Guid.NewGuid();

        Assert.True(CallNoteLaunch.TryParse(CallNoteLaunch.Action, id.ToString(), out var parsed));
        Assert.Equal(id, parsed);
        Assert.False(CallNoteLaunch.TryParse("android.intent.action.MAIN", id.ToString(), out _));
        Assert.False(CallNoteLaunch.TryParse(CallNoteLaunch.Action, "kaputt", out _));
        Assert.False(CallNoteLaunch.TryParse(CallNoteLaunch.Action, Guid.Empty.ToString(), out _));
        Assert.False(CallNoteLaunch.TryParse(null, null, out _));
    }

    [Fact]
    public void PendingCallNote_IsTakenOnceAndRaisesTheEvent()
    {
        var coordinator = new PendingCallNoteCoordinator();
        var raised = 0;
        coordinator.CallNoteRequested += (_, _) => raised++;
        var older = Guid.NewGuid();
        var newer = Guid.NewGuid();

        Assert.False(coordinator.TryTake(out _));
        coordinator.Request(older);
        coordinator.Request(newer);

        Assert.True(coordinator.HasPending);
        Assert.Equal(2, raised);
        Assert.True(coordinator.TryTake(out var taken));
        Assert.Equal(newer, taken);
        Assert.False(coordinator.HasPending);
        Assert.False(coordinator.TryTake(out _));
        Assert.Throws<ArgumentException>(() => coordinator.Request(Guid.Empty));
    }
}
