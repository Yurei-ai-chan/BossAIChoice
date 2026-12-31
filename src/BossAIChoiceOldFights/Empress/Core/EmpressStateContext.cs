// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Core/EmpressStateContext.cs at commit 0d48d1651f.

using System;
using Terraria;

namespace BossAIChoiceOldFights.Empress.Core;

/// <summary>The numbers of her pose, as the game draws them.</summary>
internal enum EmpressPose : int
{
    Spawn = 0,
    Idle = 1,
    CastLeft = 2,
    CastBoth = 4,
    CastRight = 5,
    Dance = 6,
    DashLeft = 8,
    DashRight = 9,
    Transform = 10,
}

/// <summary>What her states share.</summary>
internal class EmpressStateContext : INpcStateContext
{
    public NPC Npc { get; set; }
    public Player Target { get; set; }

    public bool IsSecondPhase { get; set; }
    public bool DayEmpowered { get; set; }
    public float DayFormBlend { get; set; }
    public bool IsDeathMode { get; set; }
    public bool OverdriveUsed { get; set; }
    public bool DeathPerformanceFinished { get; set; }
    public int AttackCounter { get; set; }
    public int GrabCooldown { get; set; }

    public EmpressPose Pose { get; set; } = EmpressPose.Idle;
    public float PoseTimer { get; set; }

    public float ChargeProgress { get; set; }
    public bool IsCharging { get; set; }
    public int ChargeHand { get; set; }

    public Vector2 LeftHand => Npc.Center + new Vector2(-55f, -30f);
    public Vector2 RightHand => Npc.Center + new Vector2(55f, -30f);

    /// <summary>
    /// The shorter, the faster she is. Set when a state begins: in the old fight it changed at once with the sun, and a state in the middle
    /// of its count left a volley out or did it twice.
    /// </summary>
    public float Tempo { get; set; } = 1f;

    /// <summary>What the server says about how long the state lasts already.</summary>
    public int StateClock { get; set; }

    /// <summary>For how many updates she is there, the same for all players.</summary>
    public float FightClock { get; set; }

    public int Scaled(int frames) => EmpressNumbers.Scaled(frames, Tempo);

    public int BoltDamage => ScaleDamage(IsSecondPhase ? 50 : 45, IsSecondPhase ? 35 : 30);
    public int LanceDamage => ScaleDamage(IsSecondPhase ? 60 : 50, IsSecondPhase ? 35 : 30);
    public int BladeDamage => ScaleDamage(IsSecondPhase ? 58 : 50, IsSecondPhase ? 38 : 32);
    public int SunrayDamage => ScaleDamage(IsSecondPhase ? 60 : 50, IsSecondPhase ? 40 : 35);
    public int PetalDamage => ScaleDamage(50, 35);
    public int AuroraDamage => ScaleDamage(60, 40);

    private int ScaleDamage(int normal, int expert) {
        if (DayEmpowered) {
            return 9999;
        }
        return Npc.GetAttackDamage_ForProjectiles(normal, expert);
    }

    public void ResetChargeState() {
        IsCharging = false;
        ChargeProgress = 0f;
        ChargeHand = 0;
    }

    public void SetChargeState(int hand, float progress) {
        IsCharging = true;
        ChargeHand = hand;
        ChargeProgress = MathHelper.Clamp(progress, 0f, 1f);
    }
}
