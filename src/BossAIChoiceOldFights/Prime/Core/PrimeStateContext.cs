// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/Core/PrimeStateContext.cs at commit 6e4c39c766.

using InnoVault.StateMachines;
using Terraria;

namespace BossAIChoiceOldFights.Prime.Core;

/// <summary>What all states of the head share.</summary>
internal class PrimeStateContext : INpcStateContext
{
    public NPC Npc { get; set; }
    public Player Target { get; set; }
    public HeadPrimeAI Owner { get; set; }

    public bool BossRush { get; set; }
    /// <summary>Also in the Boss Rush, like MasterMode</summary>
    public bool DeathMode { get; set; }
    public bool MasterMode { get; set; }
    public bool CannonAlive { get; set; }
    public bool ViceAlive { get; set; }
    public bool SawAlive { get; set; }
    public bool LaserAlive { get; set; }
    public bool NoArm => !CannonAlive && !ViceAlive && !SawAlive && !LaserAlive;
    /// <summary>None of the Twins is there</summary>
    public bool NoEye { get; set; }
    /// <summary>How many storm centers are there: 0 or 1</summary>
    public int StormCount { get; set; }

    /// <summary>Where he is in the order of attacks, with arms and without</summary>
    public int AttackPhaseIndex { get; set; }
    public int RageAttackIndex { get; set; }
    /// <summary>The death scene is over: the next death is a real one. Only on the server.</summary>
    public bool DeathPerformanceFinished { get; set; }
    public bool DespawnFromCoinFury { get; set; }

    /// <summary>A warning before an attack, from 0 to 1. Only for the look.</summary>
    public float ChargeProgress { get; set; }
    public bool IsCharging { get; set; }
    public int ChargeType { get; set; }
    public Vector2 DashDirection { get; set; }

    /// <summary>Which pictures: 0 calm, 1 spinning, 2 raging</summary>
    public int FrameMode { get; set; }

    /// <summary>What the death scene shows. <see cref="DeathClock"/> is the same on the server and goes to the clients.</summary>
    public int DeathTimer { get; set; }
    public int DeathTargetIndex { get; set; } = -1;
    public PrimeDeathPhase DeathPhase { get; set; }

    public ref float DeathClock => ref Owner.ai[PrimeAiSlots.OverrideDeathClock];
    /// <summary>Turns the arms around him while he dashes</summary>
    public ref float OrbitClock => ref Owner.ai[PrimeAiSlots.OverrideOrbitClock];
    /// <summary>Set by the storm when it ends: he pauses for so long</summary>
    public ref float TeleportTimer => ref Owner.ai[PrimeAiSlots.OverrideTeleportTimer];

    public void ResetChargeState() {
        IsCharging = false;
        ChargeProgress = 0f;
        ChargeType = 0;
    }

    public void SetChargeState(int type, float progress) {
        IsCharging = true;
        ChargeType = type;
        ChargeProgress = MathHelper.Clamp(progress, 0f, 1f);
    }
}
