using System;
using System.Linq;
using BossAIChoice;
using BossAIChoice.Core;
using InnoVault.GameSystem;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights;

/// <summary>An old fight of Calamity Overhaul.</summary>
public abstract class OverhaulFight : AddedAI
{
    public sealed override AiOwner Basis => AiOwner.Overhaul;

    /// <summary>Each NPC that has an AI of ours in this fight, and that AI.</summary>
    private protected abstract (int Npc, Type AI)[] Fighters { get; }

    /// <returns>What the installed Calamity Overhaul does not have any more, or null.</returns>
    private protected abstract string FindMissingAsset();

    /// <summary>Boss AI Choice shows this to the player, at the end of a sentence of its own.</summary>
    public sealed override string FindProblem()
    {
        if ((OtherMods.Missing ?? FindMissingAsset()) is { } missing)
            return this.GetLocalization("MissingInOverhaul").Format(missing);
        return FindMissingFighter() is { } fighter ? this.GetLocalization("UnknownToInnoVault").Format(fighter) : null;
    }

    string FindMissingFighter() => Fighters
        .Where(fighter => !NPCOverride.ByID.TryGetValue(fighter.Npc, out var known) || !known.ContainsKey(fighter.AI))
        .Select(fighter => fighter.AI.Name).FirstOrDefault();
}
