// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressConvergingCageState.cs at commit 0d48d1651f.

using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>A ring of bolts closes in on its middle and leaves two gaps. In the second phase or by day a sigil in the middle catches whoever is still in it at the end.</summary>
[VaultState((int)EmpressStateIndex.ConvergingCage, typeof(EmpressStateContext))]
internal class EmpressConvergingCageState : EmpressStateBase
{
    public override string StateName => "EmpressConvergingCage";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.ConvergingCage;

    private int CageCount => Context.IsSecondPhase ? 2 : 1;
    private int CageInterval => Context.Scaled(52);
    private int TotalTime => Context.Scaled(40) + CageCount * CageInterval + Context.Scaled(190);

    private const int HoldTime = 50;
    private const float CageRadius = 590f;
    private const int CageBolts = 46;
    private const float GapHalfAngle = 0.30f;

    private EmpressStateContext Context;
    private bool snareArmed;
    private int snareCaptureTimer;
    private Vector2 snareCenter;

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        if (!VaultUtils.isClient && snareArmed && Timer == snareCaptureTimer) {
            snareArmed = false;
            IEmpressState grab = TryCapture(context, npc);
            if (grab != null) {
                return grab;
            }
        }

        if (target.Alives()) {
            float orbitAngle = Timer * 0.012f;
            Vector2 dest = target.Center + new Vector2((float)Math.Cos(orbitAngle) * 520f, -380f + (float)Math.Sin(orbitAngle * 1.4f) * 60f);
            GlideTo(npc, dest, 0.014f, 0.09f, 15f);
        }

        int approach = Context.Scaled(40);
        int cageIdx = (Timer - approach) / CageInterval;
        int beat = (Timer - approach) % CageInterval;

        if (Timer >= approach && cageIdx < CageCount) {
            if (beat < 18) {
                context.Pose = EmpressPose.CastBoth;
                context.PoseTimer = 20f;
                context.SetChargeState(3, beat / 18f);
                EmpressMotion.HandChargeDust(context.LeftHand, beat / 18f, context.DayFormBlend);
                EmpressMotion.HandChargeDust(context.RightHand, beat / 18f, context.DayFormBlend);
            }
            else {
                context.Pose = EmpressPose.Idle;
                context.PoseTimer = 0f;
            }

            if (beat == 17) {
                CastCage(context, npc, target, cageIdx);
            }
        }
        else {
            context.Pose = EmpressPose.Idle;
            context.PoseTimer = 0f;
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);

        if (Timer >= TotalTime) {
            return new EmpressConnectorState();
        }
        return null;
    }

    private void CastCage(EmpressStateContext context, NPC npc, Player target, int cageIdx) {
        PlayLocal(SoundID.Item163 with { Volume = 1f, Pitch = -0.2f }, npc.Center);
        EmpressMotion.Shake(npc.Center, 3f, 10);

        if (VaultUtils.isClient || !target.Alives()) {
            return;
        }

        Vector2 center = target.Center;
        EmpressCast.Radiance(npc, center, 200f, 24, 0.5f + cageIdx * 0.25f);

        float gapSeed = Main.rand.NextFloat(MathHelper.TwoPi);
        float chirality = cageIdx % 2 == 0 ? 1f : -1f;
        float radius = CageRadius + cageIdx * 90f;
        float inSpeed = (context.IsDeathMode ? 5.2f : 4.6f) + cageIdx * 0.3f;
        float tangential = 1.35f * chirality;
        int hold = context.Scaled(HoldTime);

        for (int i = 0; i < CageBolts; i++) {
            float angle = MathHelper.TwoPi / CageBolts * i;
            if (Math.Abs(MathHelper.WrapAngle(angle - gapSeed)) < GapHalfAngle
                || Math.Abs(MathHelper.WrapAngle(angle - gapSeed - MathHelper.Pi)) < GapHalfAngle) {
                continue;
            }
            Vector2 pos = center + angle.ToRotationVector2() * radius;
            Vector2 inward = (center - pos).SafeNormalize(Vector2.UnitY);
            Vector2 vel = inward * inSpeed + inward.RotatedBy(MathHelper.PiOver2) * tangential;
            float hue = (angle / MathHelper.TwoPi + cageIdx * 0.4f) % 1f;
            EmpressCast.Bolt(npc, pos, vel, context.BoltDamage, 2, hue, hold);
        }

        if (cageIdx == 0 && (context.IsSecondPhase || context.DayEmpowered)
            && context.GrabCooldown <= 0) {
            int closure = EmpressNumbers.ClosureDelay(radius, EmpressLightBindWaltzState.CaptureRadius, inSpeed, hold);
            snareArmed = true;
            snareCenter = center;
            snareCaptureTimer = Timer + closure;
            EmpressCast.SnareSigil(npc, center, closure, EmpressLightBindWaltzState.CaptureRadius, 0.13f);
        }
    }

    private IEmpressState TryCapture(EmpressStateContext context, NPC npc) {
        int picked = -1;
        float best = EmpressLightBindWaltzState.CaptureRadius;
        foreach (Player player in Main.ActivePlayers) {
            // Nobody is held by two at once.
            if (player.dead || EmpressOfLightAI.FindHolder(player) != null) {
                continue;
            }
            float dist = Vector2.Distance(player.Center, snareCenter);
            if (dist < best) {
                best = dist;
                picked = player.whoAmI;
            }
        }
        if (picked < 0) {
            return null;
        }
        npc.target = picked;
        npc.netUpdate = true;
        context.GrabCooldown = EmpressLightBindWaltzState.GrabCooldownTicks;
        return new EmpressLightBindWaltzState();
    }
}
