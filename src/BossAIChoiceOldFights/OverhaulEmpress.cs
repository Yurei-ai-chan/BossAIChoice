using System;
using BossAIChoiceOldFights.Empress;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights;

/// <summary>The Empress of Light as she was in Calamity Overhaul in August 2026, before her author switched her off unfinished.</summary>
public sealed class OverhaulEmpress : OverhaulFight
{
    const string Key = "EmpressOfLight";

    public override string Boss => Key;

    private protected override (int Npc, Type AI)[] Fighters => [(NPCID.HallowBoss, typeof(EmpressOfLightAI))];

    /// <summary>Whether an Empress of Light that appears now is ours.</summary>
    internal static bool IsEmpressOurs => ModContent.GetInstance<OverhaulEmpress>()?.IsInForce(Key) == true;

    private protected override string FindMissingAsset() => EmpressAssets.FindMissing();
}
