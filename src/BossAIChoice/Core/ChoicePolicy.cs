using System;
using System.Collections.Generic;
using System.Linq;

namespace BossAIChoice.Core;

/// <summary>Why a boss does not use what was chosen for it. Mostly it is on Auto then.</summary>
internal enum ChoiceReason
{
    None,
    NotOffered,
    ModMissing,
    ModeOff,
    CannotControl,
    /// <summary>This boss is a part of Mechdusa now.</summary>
    PartOfMechdusa,
    /// <summary>Mechdusa does not come in this world.</summary>
    OnlyInZenithWorlds,
    /// <summary>The default is for all bosses, and this one does not have it. Nothing to complain about.</summary>
    DefaultNotOffered,
    /// <summary>An AI from an add-on was chosen, and the add-on is not loaded. So the option next to it counts.</summary>
    AddonMissing,
    /// <summary>Another boss with an AI from an add-on is here and calls this one, so it has that AI too.</summary>
    PartOfFight,
    /// <summary>The AI from an add-on says itself that something is missing for it.</summary>
    AddonProblem,
}

/// <param name="Problem">What is missing to switch its AI off and on, or null.</param>
/// <param name="ModeActive">The mode that brings its AI is on in this world.</param>
/// <param name="ProblemWith">By the key of a boss: what is missing to have the mod leave just this one alone. Can be null.</param>
internal readonly record struct ModFacts(bool Present, string Problem, bool ModeActive, IReadOnlyDictionary<string, string> ProblemWith = null);

/// <param name="MechdusaPossible">The three mechs can come joined into one boss in this world.</param>
/// <param name="MechdusaIsHere">They have, and something of them is still here.</param>
internal readonly record struct WorldFacts(bool MechdusaPossible, ModFacts Calamity, ModFacts Infernum, ModFacts Overhaul, bool MechdusaIsHere = false)
{
    public ModFacts Of(AiOwner mod) => mod switch
    {
        AiOwner.Calamity => Calamity,
        AiOwner.Infernum => Infernum,
        AiOwner.Overhaul => Overhaul,
        _ => throw new ArgumentOutOfRangeException(nameof(mod)),
    };
}

/// <param name="Owner">With an AI from an add-on, its <see cref="AddedAI.Basis"/>.</param>
/// <param name="Problem">Goes with <see cref="ChoiceReason.CannotControl"/> and <see cref="ChoiceReason.AddonProblem"/>, and as an id with <see cref="ChoiceReason.AddonMissing"/>.</param>
/// <param name="Added">The AI from an add-on, or null.</param>
internal readonly record struct Decision(AiOwner Owner, ChoiceReason Reason = ChoiceReason.None, string Problem = null, AddedAI Added = null);

internal static class ChoicePolicy
{
    static readonly AiOwner[] Mods = [AiOwner.Calamity, AiOwner.Infernum, AiOwner.Overhaul];

    /// <summary>
    /// Whether this mod has to leave the boss alone. Calamity stays for Infernum and Overhaul: both deal with it themselves,
    /// just as in a world where only their own mode is on.
    /// </summary>
    public static bool Blocks(AiOwner owner, AiOwner mod) => owner switch
    {
        AiOwner.Vanilla => true,
        AiOwner.Calamity => mod is AiOwner.Infernum or AiOwner.Overhaul,
        AiOwner.Infernum => mod is AiOwner.Overhaul,
        AiOwner.Overhaul => mod is AiOwner.Infernum,
        _ => false,
    };

    /// <summary>
    /// Whether this mod only keeps its own AI away from the boss, and does everything else as if the boss had it. Calamity needs
    /// nothing of the kind: it is not blocked, and whoever brings an AI has to take the place of Calamity's as the other mods do.
    /// </summary>
    public static bool Replaces(AddedAI added, AiOwner mod) => mod == AiOwner.Overhaul && added?.Basis == mod;

    /// <summary>Whether Calamity only loses its AI for the boss, see <see cref="BossGroup.ClearsCalamityForOverhaul"/>.</summary>
    /// <param name="owner">What is in force for the boss, or what an AI from an add-on is based on.</param>
    public static bool Clears(BossGroup group, AiOwner owner, AiOwner mod) => mod == AiOwner.Calamity && owner == AiOwner.Overhaul && group.ClearsCalamityForOverhaul;

    /// <summary>What the boss should use in this world. Never half of a choice: it is the chosen one, or Auto and a reason.</summary>
    /// <param name="byDefault">The choice was made for all bosses, not for this one.</param>
    public static Decision Decide(BossGroup group, AiOwner choice, in WorldFacts world, bool byDefault = false)
    {
        if (choice == AiOwner.Auto)
            return new Decision(AiOwner.Auto);
        bool isOffered = Array.IndexOf(group.Offered, choice) >= 0;
        if (byDefault && !isOffered)
            return new Decision(AiOwner.Auto, ChoiceReason.DefaultNotOffered);
        if (group.JoinsMechdusa && world.MechdusaIsHere)
            return new Decision(AiOwner.Auto, ChoiceReason.PartOfMechdusa);
        // Nobody has asked for her when the choice was made for all bosses.
        if (group.IsMechdusa && !world.MechdusaPossible)
            return new Decision(AiOwner.Auto, byDefault ? ChoiceReason.None : ChoiceReason.OnlyInZenithWorlds);
        if (!isOffered)
            return new Decision(AiOwner.Auto, ChoiceReason.NotOffered);
        if (FindObstacle(group, choice, null, world) is { } obstacle)
            return obstacle;
        // Calamity's own bosses always have its AI.
        bool needsMode = choice != AiOwner.Vanilla && !(choice == AiOwner.Calamity && group.IsOfCalamity);
        if (needsMode && !world.Of(choice).ModeActive)
            return new Decision(AiOwner.Auto, ChoiceReason.ModeOff);
        return new Decision(choice);
    }

    /// <summary>The same for an AI from an add-on. It needs no mode, so it counts in every world.</summary>
    /// <param name="group">The boss of this AI, or one that it calls.</param>
    public static Decision Decide(BossGroup group, AddedAI added, in WorldFacts world)
    {
        if (group.JoinsMechdusa && world.MechdusaIsHere)
            return new Decision(AiOwner.Auto, ChoiceReason.PartOfMechdusa);
        if (FindObstacle(group, added.Basis, added, world) is { } obstacle)
            return obstacle;
        return added.Problem is { } problem ? new Decision(AiOwner.Auto, ChoiceReason.AddonProblem, problem) : new Decision(added.Basis, Added: added);
    }

    /// <summary>What is in the way of a choice in every world, or null.</summary>
    static Decision? FindObstacle(BossGroup group, AiOwner choice, AddedAI added, in WorldFacts world)
    {
        if (choice != AiOwner.Vanilla && !world.Of(choice).Present || group.IsOfCalamity && !world.Calamity.Present)
            return new Decision(AiOwner.Auto, ChoiceReason.ModMissing);
        foreach (var mod in Mods)
        {
            bool blocked = Blocks(choice, mod) || Replaces(added, mod);
            if (mod != choice && !blocked || world.Of(mod) is not { Present: true } facts)
                continue;
            string problem = facts.Problem;
            if (problem == null && blocked && facts.ProblemWith is { } problems)
                problem = group.Keys.Select(key => problems.GetValueOrDefault(key)).FirstOrDefault(found => found != null);
            if (problem != null)
                return new Decision(AiOwner.Auto, ChoiceReason.CannotControl, problem);
        }
        foreach (var gap in group.Gaps)
        {
            // What only one mod brings into the fight never appears with another choice.
            if (gap.OnlyFor is null || gap.OnlyFor == choice)
                return new Decision(AiOwner.Auto, ChoiceReason.CannotControl, gap.What);
        }
        return null;
    }
}
