// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/Core/PrimeAiContracts.cs at commit 6e4c39c766.

using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime.Core;

/// <summary>npc.ai[0] of the head. Arms and eyes read it too.</summary>
internal static class PrimePhase
{
    /// <summary>Just spawned</summary>
    public const int Uninit = 0;
    /// <summary>He rises and gets his life and arms</summary>
    public const int Intro = 1;
    /// <summary>He fights with his arms</summary>
    public const int Armed = 2;
    /// <summary>The arms are gone</summary>
    public const int Rage = 3;
    /// <summary>The death scene</summary>
    public const int DeathShow = 4;
}

/// <summary>What the numbers in ai[] mean. "Override" is the array of the NPCOverride, the others are those of the NPC.</summary>
internal static class PrimeAiSlots
{
    public const int HeadPhase = 0;
    public const int HeadStateSlot = 2;
    public const int HeadMechQueenFlag = 3;

    public const int OverrideDeathClock = 8;
    public const int OverrideOrbitClock = 9;
    public const int OverrideTeleportTimer = 10;

    /// <summary>-1 or 1</summary>
    public const int ArmSide = 0;
    public const int ArmHeadIndex = 1;
    public const int ArmStateSlot = 2;
    public const int ArmChargeTimer = 3;

    /// <summary>An arm does not attack for so long after it appeared.</summary>
    public const int ArmSpawnGraceFrames = 180;
}

internal readonly struct PrimeLimbStatus
{
    public readonly bool CannonAlive;
    public readonly bool ViceAlive;
    public readonly bool SawAlive;
    public readonly bool LaserAlive;

    public PrimeLimbStatus(bool cannonAlive, bool viceAlive, bool sawAlive, bool laserAlive) {
        CannonAlive = cannonAlive;
        ViceAlive = viceAlive;
        SawAlive = sawAlive;
        LaserAlive = laserAlive;
    }

    public bool NoArm => !CannonAlive && !ViceAlive && !SawAlive && !LaserAlive;
}

/// <summary>Which arms are there.</summary>
internal static class PrimeFacts
{
    public static PrimeLimbStatus GetLimbStatus() {
        return new PrimeLimbStatus(
            IsAlive(PrimeFight.Cannon, NPCID.PrimeCannon),
            IsAlive(PrimeFight.Vice, NPCID.PrimeVice),
            IsAlive(PrimeFight.Saw, NPCID.PrimeSaw),
            IsAlive(PrimeFight.Laser, NPCID.PrimeLaser)
        );
    }

    // The place of a dead arm can go to another NPC.
    public static bool IsAlive(int whoAmI, int type) {
        return whoAmI >= 0 && whoAmI < Main.maxNPCs && Main.npc[whoAmI].active && Main.npc[whoAmI].type == type;
    }
}
