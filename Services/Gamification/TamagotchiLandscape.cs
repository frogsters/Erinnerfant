using Erinnerfant.Models;

namespace Erinnerfant.Services.Gamification;

/// <summary>
/// Pure rule which landscape the elephant stands in (issue #79): a green meadow while it is happy, a dry desert while it
/// is sad or grumpy. It follows the shown mood, so the demo mood of the demo area (issue #73) changes it as well.
/// </summary>
public static class TamagotchiLandscape
{
    /// <summary>Gets the landscape that belongs to <paramref name="mood"/>.</summary>
    /// <param name="mood">The mood shown, real or demo.</param>
    public static TamagotchiScene For(TamagotchiMood mood) => mood == TamagotchiMood.Happy ? TamagotchiScene.Meadow : TamagotchiScene.Desert;
}
