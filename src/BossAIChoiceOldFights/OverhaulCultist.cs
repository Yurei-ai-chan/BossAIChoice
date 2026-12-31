using System;
using BossAIChoiceOldFights.Cultist;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights;

/// <summary>The Lunatic Cultist as he was in Calamity Overhaul until August 2026: he hides among his clones, and whoever is wrong twice is caught.</summary>
public sealed class OverhaulCultist : OverhaulFight
{
    const string Key = "LunaticCultist";

    public override string Boss => Key;

    private protected override (int Npc, Type AI)[] Fighters =>
    [
        (NPCID.CultistBoss, typeof(CultistBossAI)),
        (NPCID.CultistBossClone, typeof(CultistCloneAI)),
    ];

    /// <summary>Whether a cultist or a clone that appears now is ours.</summary>
    internal static bool IsCultistOurs => ModContent.GetInstance<OverhaulCultist>()?.IsInForce(Key) == true;

    private protected override string FindMissingAsset() => CultistAssets.FindMissing();
}
