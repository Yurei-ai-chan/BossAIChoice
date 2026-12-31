// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/Core/PrimeArmStateContext.cs at commit 6e4c39c766.

using InnoVault.StateMachines;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime.Core;

/// <summary>What all states of an arm share. Each arm has its own.</summary>
internal class PrimeArmStateContext : INpcStateContext
{
    public NPC Npc { get; set; }
    public NPC Head { get; set; }
    public Player Target { get; set; }
    public PrimeArm Owner { get; set; }

    public bool BossRush { get; set; }
    public bool MasterMode { get; set; }
    public bool Death { get; set; }
    public bool ViceAlive { get; set; }
    public bool CannonAlive { get; set; }
    public bool SawAlive { get; set; }
    public bool LaserAlive { get; set; }
    /// <summary>It has only just appeared</summary>
    public bool DontAttack { get; set; }
    public int Side => (int)Npc.ai[PrimeAiSlots.ArmSide];

    public Vector2 AimDirection { get; set; } = Vector2.UnitX;
    public Vector2 SpringVelocity { get; set; }
    /// <summary>Kick after a shot. It gets less by itself.</summary>
    public float RecoilIntensity { get; set; }
    /// <summary>How fast the saw blade turns</summary>
    public float SpinSpeed { get; set; }
    public float TargetSpinSpeed { get; set; }
    /// <summary>The vice shakes after a hit</summary>
    public float ImpactIntensity { get; set; }
    public bool ClawOpen { get; set; }
    /// <summary>How full the laser is, from 0 to 1</summary>
    public float ChargeGlow { get; set; }
    /// <summary>Which attack is next. Only right on the server.</summary>
    public int AttackCycle { get; set; }

    /// <summary>How many of the other three arms are gone</summary>
    public int MissingPartnerCount {
        get {
            int missing = 0;
            int myType = Npc.type;
            if (!CannonAlive && myType != NPCID.PrimeCannon) {
                missing++;
            }
            if (!LaserAlive && myType != NPCID.PrimeLaser) {
                missing++;
            }
            if (!SawAlive && myType != NPCID.PrimeSaw) {
                missing++;
            }
            if (!ViceAlive && myType != NPCID.PrimeVice) {
                missing++;
            }
            return missing;
        }
    }

    public ref float ChargeTimer => ref Npc.ai[PrimeAiSlots.ArmChargeTimer];

    public void ApplyRecoil(float intensity) {
        RecoilIntensity = intensity;
        Npc.velocity -= AimDirection * intensity * 0.5f;
    }
}
