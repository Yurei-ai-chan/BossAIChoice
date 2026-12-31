using System;
using System.Collections.Generic;
using BossAIChoiceOldFights.Prime;
using BossAIChoiceOldFights.Prime.Twins;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights;

/// <summary>Skeletron Prime as he was in Calamity Overhaul until the summer of 2026. He calls the Twins into the fight.</summary>
public sealed class OverhaulPrime : OverhaulFight
{
    const string PrimeKey = "SkeletronPrime", TwinsKey = "Twins";

    public override string Boss => PrimeKey;

    public override IReadOnlyList<string> Helpers => [TwinsKey];

    private protected override (int Npc, Type AI)[] Fighters =>
    [
        (NPCID.SkeletronPrime, typeof(HeadPrimeAI)),
        (NPCID.PrimeCannon, typeof(PrimeCannonAI)),
        (NPCID.PrimeSaw, typeof(PrimeSawAI)),
        (NPCID.PrimeVice, typeof(PrimeViceAI)),
        (NPCID.PrimeLaser, typeof(PrimeLaserAI)),
        (NPCID.Retinazer, typeof(RetinazerHelperAI)),
        (NPCID.Spazmatism, typeof(SpazmatismHelperAI)),
    ];

    /// <summary>Whether a head or an arm that appears now is ours.</summary>
    internal static bool IsPrimeOurs => IsOurs(PrimeKey);

    /// <summary>Whether an eye that appears now is ours.</summary>
    internal static bool AreTwinsOurs => IsOurs(TwinsKey);

    private protected override string FindMissingAsset() => OverhaulAssets.FindMissing();

    static bool IsOurs(string boss) => ModContent.GetInstance<OverhaulPrime>()?.IsInForce(boss) == true;
}
