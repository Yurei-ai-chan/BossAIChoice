// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressPrismRingsState.cs at commit 0d48d1651f.

using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>Rings of bolts one after the other, each with two gaps that turn on.</summary>
[VaultState((int)EmpressStateIndex.PrismRings, typeof(EmpressStateContext))]
internal class EmpressPrismRingsState : EmpressStateBase
{
    public override string StateName => "EmpressPrismRings";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.PrismRings;

    private int RingCount => Context.IsSecondPhase ? 5 : 4;
    private int RingInterval => Context.Scaled(46);
    private int TailTime => Context.Scaled(70);
    private int TotalTime => RingInterval * RingCount + TailTime;
    private int BoltsPerRing => Context.IsSecondPhase ? 36 : 30;

    private const float GapHalfAngle = 0.46f;
    private const float GapPrecession = 2.399963f * 0.26f;

    private EmpressStateContext Context;
    private float gapSeed;

    public override void OnEnter(EmpressStateContext context) {
        base.OnEnter(context);
        Context = context;
        if (!VaultUtils.isClient) {
            gapSeed = Main.rand.NextFloat(MathHelper.TwoPi);
        }
    }

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        if (target.Alives()) {
            GlideTo(npc, target.Center + new Vector2(0f, -300f) + EmpressMotion.Breathing(context.FightClock, 0.3f), 0.012f, 0.09f, 9f);
        }

        int ringIdx = Timer / RingInterval;
        int beat = Timer % RingInterval;
        bool casting = ringIdx < RingCount;

        if (casting && beat >= RingInterval - 12) {
            context.Pose = EmpressPose.CastBoth;
            context.PoseTimer = 20f;
            float chargeT = (beat - (RingInterval - 12)) / 12f;
            context.SetChargeState(3, chargeT);
            EmpressMotion.HandChargeDust(context.LeftHand, chargeT, context.DayFormBlend);
            EmpressMotion.HandChargeDust(context.RightHand, chargeT, context.DayFormBlend);
        }
        else {
            context.Pose = EmpressPose.Idle;
            context.PoseTimer = 0f;
        }

        if (casting && (beat == RingInterval - 7 || beat == RingInterval - 4 || beat == RingInterval - 1)) {
            int subBeat = (beat - (RingInterval - 7)) / 3;
            CastRing(context, npc, ringIdx, subBeat);
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);

        if (Timer >= TotalTime) {
            return new EmpressConnectorState();
        }
        return null;
    }

    private void CastRing(EmpressStateContext context, NPC npc, int ringIdx, int subBeat) {
        if (subBeat == 0) {
            PlayLocal(SoundID.Item164 with { Volume = 0.85f, Pitch = -0.1f + ringIdx * 0.08f }, npc.Center);
            EmpressMotion.Shake(npc.Center, 2.6f, 9);
            npc.velocity -= npc.velocity.SafeNormalize(Vector2.Zero) * 1.6f;
        }

        if (VaultUtils.isClient) {
            return;
        }

        if (subBeat == 0) {
            EmpressCast.Radiance(npc, npc.Center, 130f, 18, ringIdx / (float)RingCount);
        }

        float gapCenterA = gapSeed + ringIdx * GapPrecession;
        float gapCenterB = gapCenterA + MathHelper.Pi;
        float spiralRate = (ringIdx % 2 == 0 ? 1f : -1f) * 0.0042f;
        float speed = 5.1f + ringIdx * 0.22f;
        if (context.IsDeathMode) {
            speed += 0.5f;
        }

        for (int i = 0; i < BoltsPerRing; i++) {
            if (i % 3 != subBeat) {
                continue;
            }
            float angle = MathHelper.TwoPi / BoltsPerRing * i + ringIdx * 0.13f;
            if (AngleInGap(angle, gapCenterA) || AngleInGap(angle, gapCenterB)) {
                continue;
            }
            Vector2 dir = angle.ToRotationVector2();
            float hue = (angle / MathHelper.TwoPi + ringIdx * 0.17f) % 1f;
            EmpressCast.Bolt(npc, npc.Center + dir * 84f, dir * speed, context.BoltDamage, 1, hue, spiralRate);
        }
    }

    private static bool AngleInGap(float angle, float gapCenter) {
        return Math.Abs(MathHelper.WrapAngle(angle - gapCenter)) < GapHalfAngle;
    }
}
