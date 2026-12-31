using System;

namespace BossAIChoice.Core;

/// <summary>Which number has decided about the life of a boss.</summary>
internal enum LifeSource
{
    /// <summary>None, so we do not touch it.</summary>
    None,
    /// <summary>The one that was set for this boss.</summary>
    Boss,
    /// <summary>The one that was set for the AI that it has.</summary>
    Ai,
    /// <summary>Calamity's own, which Infernum writes over. We only see to it that it counts.</summary>
    CalamitysSetting,
}

/// <param name="Factor">What the life is multiplied with, in place of Calamity's setting. Null when we do not touch it.</param>
/// <param name="Owner">Goes with <see cref="LifeSource.Ai"/>.</param>
internal readonly record struct LifeDecision(float? Factor, LifeSource Source = LifeSource.None, AiOwner Owner = AiOwner.Auto);

/// <summary>How much life a boss gets. The numbers come from our settings, or from Calamity's own setting.</summary>
internal static class LifePolicy
{
    /// <summary>Whose AI the boss really has. On Auto that is the mod that wins when nobody interferes.</summary>
    public static AiOwner OwnerOf(BossGroup group, AiOwner applied, in WorldFacts world)
    {
        if (applied != AiOwner.Auto)
            return applied;
        if (world.Overhaul.ModeActive && Array.IndexOf(group.Offered, AiOwner.Overhaul) >= 0)
            return AiOwner.Overhaul;
        if (world.Infernum.ModeActive && Array.IndexOf(group.Offered, AiOwner.Infernum) >= 0)
            return AiOwner.Infernum;
        return group.IsOfCalamity || world.Calamity.ModeActive ? AiOwner.Calamity : AiOwner.Vanilla;
    }

    /// <param name="applied">The choice that counts for the next one.</param>
    /// <param name="numberOf">What is set for a boss or for an AI, by its name. Null when it follows.</param>
    /// <param name="boost">Calamity's setting: how many percent more life.</param>
    public static LifeDecision Decide(BossGroup group, AiOwner applied, in WorldFacts world, Func<string, float?> numberOf, float boost)
    {
        // While Mechdusa is here, her life counts for all her parts. Elsewhere she never gets any.
        if (group.JoinsMechdusa && world.MechdusaIsHere || group.IsMechdusa && !world.MechdusaPossible)
            return default;
        if (numberOf(group.Key) is { } own)
            return new(own, LifeSource.Boss);
        var owner = OwnerOf(group, applied, world);
        if (numberOf(owner.ToString()) is { } ofAi)
            return new(ofAi, LifeSource.Ai, owner);
        return group.SleepsAtFirst || ChoicePolicy.Blocks(applied, AiOwner.Infernum) ? default : UnderInfernum(world, boost);
    }

    /// <summary>For a boss that has no choice, such as Betsy or the Great Sand Shark.</summary>
    /// <param name="hasInfernumsAI">Infernum has an AI for it, or has brought it.</param>
    public static LifeDecision DecideWithoutChoice(bool hasInfernumsAI, in WorldFacts world, Func<string, float?> numberOf, float boost) =>
        hasInfernumsAI && world.Infernum.ModeActive && numberOf(nameof(AiOwner.Infernum)) is { } ofAi
            ? new(ofAi, LifeSource.Ai, AiOwner.Infernum)
            : UnderInfernum(world, boost);

    // Infernum gives its bosses a fixed life after Calamity's setting has counted. It only asks whether its mode is on, not whether
    // the boss really has its AI. Without its mode the setting works by itself.
    static LifeDecision UnderInfernum(in WorldFacts world, float boost) =>
        world.Infernum.ModeActive && boost != 0 ? new(1 + boost / 100, LifeSource.CalamitysSetting) : default;

    public static int Scale(int lifeMax, float factor) => (int)Math.Clamp(Math.Round(lifeMax * (decimal)factor), 1, int.MaxValue);
}
