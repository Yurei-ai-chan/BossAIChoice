// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressInterferenceWeaveState.cs at commit 0d48d1651f.

using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>Both hands throw spirals of bolts that turn against each other.</summary>
[VaultState((int)EmpressStateIndex.InterferenceWeave, typeof(EmpressStateContext))]
internal class EmpressInterferenceWeaveState : EmpressStateBase
{
    public override string StateName => "EmpressInterferenceWeave";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.InterferenceWeave;

    private int WeaveTime => Context.Scaled(168);
    private int TotalTime => WeaveTime + Context.Scaled(80);

    private const float AngleStep = 0.168f;
    private const int EmitInterval = 2;
    private const float BoltSpeed = 6.6f;

    private EmpressStateContext Context;
    private Vector2 weaveAnchor;

    public override void OnEnter(EmpressStateContext context) {
        base.OnEnter(context);
        Context = context;
        weaveAnchor = context.Npc.Center;
    }

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        bool weaving = Timer < WeaveTime;

        if (target.Alives()) {
            weaveAnchor = Vector2.Lerp(weaveAnchor, target.Center + new Vector2(0f, -330f), 0.02f);
        }
        float swayAmp = context.IsSecondPhase ? 120f : 70f;
        float sway = (float)Math.Sin(Timer * 0.041f) * swayAmp * (weaving ? 1f : 0.3f);
        GlideTo(npc, weaveAnchor + new Vector2(sway, (float)Math.Sin(Timer * 0.027f) * 26f), 0.03f, 0.12f, 18f);

        if (weaving) {
            context.Pose = EmpressPose.CastBoth;
            context.PoseTimer = 20f;
            context.SetChargeState(3, 0.35f + 0.3f * (float)Math.Sin(Timer * 0.08f));
            EmpressMotion.HandChargeDust(context.LeftHand, 0.5f, context.DayFormBlend);
            EmpressMotion.HandChargeDust(context.RightHand, 0.5f, context.DayFormBlend);

            if (Timer == 4) {
                PlayLocal(SoundID.Item164 with { Volume = 0.9f }, npc.Center);
            }
            if (Timer == WeaveTime / 2) {
                PlayLocal(SoundID.Item165 with { Volume = 0.7f, Pitch = 0.25f }, npc.Center);
            }

            if (Timer % EmitInterval == 0 && !VaultUtils.isClient) {
                int k = Timer / EmitInterval;
                float thetaL = k * AngleStep;
                float thetaR = -k * AngleStep + MathHelper.Pi;
                float hue = (k * 0.029f) % 1f;

                EmpressCast.Bolt(npc, context.LeftHand, thetaL.ToRotationVector2() * BoltSpeed,
                    context.BoltDamage, 0, hue);
                EmpressCast.Bolt(npc, context.RightHand, thetaR.ToRotationVector2() * BoltSpeed,
                    context.BoltDamage, 0, hue + 0.5f);

                EmpressCast.Bolt(npc, context.LeftHand, thetaL.ToRotationVector2() * (BoltSpeed * 0.78f),
                    context.BoltDamage, 0, (hue + 0.04f) % 1f);
                EmpressCast.Bolt(npc, context.RightHand, thetaR.ToRotationVector2() * (BoltSpeed * 0.78f),
                    context.BoltDamage, 0, (hue + 0.54f) % 1f);

                if (context.IsSecondPhase && k % 2 == 0) {
                    float thetaL2 = k * (AngleStep + 0.021f) + MathHelper.PiOver2;
                    float thetaR2 = -k * (AngleStep + 0.021f) - MathHelper.PiOver2;
                    EmpressCast.Bolt(npc, context.LeftHand, thetaL2.ToRotationVector2() * (BoltSpeed * 0.82f),
                        context.BoltDamage, 0, hue + 0.25f);
                    EmpressCast.Bolt(npc, context.RightHand, thetaR2.ToRotationVector2() * (BoltSpeed * 0.82f),
                        context.BoltDamage, 0, hue + 0.75f);
                }
            }
        }
        else {
            context.Pose = EmpressPose.Idle;
            context.PoseTimer = 0f;
            context.ResetChargeState();
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);

        if (Timer >= TotalTime) {
            return new EmpressConnectorState();
        }
        return null;
    }
}
