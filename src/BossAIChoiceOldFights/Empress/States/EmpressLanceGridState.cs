// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressLanceGridState.cs at commit 0d48d1651f.

using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>Pairs of lances fly along lanes from the side, from above and diagonally. Between two lanes there is room.</summary>
[VaultState((int)EmpressStateIndex.LanceGrid, typeof(EmpressStateContext))]
internal class EmpressLanceGridState : EmpressStateBase
{
    public override string StateName => "EmpressLanceGrid";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.LanceGrid;

    private int WaveCount => Context.IsSecondPhase ? 3 : 2;
    private int WaveInterval => Context.Scaled(64);
    private int TailTime => Context.Scaled(110);
    private int TotalTime => WaveCount * WaveInterval + TailTime;

    private const float LaneSpacing = 172f;
    private const float RailGap = 20f;
    private const int BaseTelegraph = 48;
    private const int StaggerStep = 5;

    private EmpressStateContext Context;

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        if (target.Alives()) {
            int side = npc.Center.X > target.Center.X ? 1 : -1;
            GlideTo(npc, target.Center + new Vector2(side * 420f, -330f) + EmpressMotion.Breathing(context.FightClock, 0.6f), 0.014f, 0.09f, 13f);
        }

        int waveIdx = Timer / WaveInterval;
        int beat = Timer % WaveInterval;
        bool casting = waveIdx < WaveCount;

        if (casting) {
            context.Pose = EmpressPose.CastBoth;
            context.PoseTimer = 20f;
            float chargeT = beat / (float)WaveInterval;
            context.SetChargeState(3, chargeT * 0.8f);
            EmpressMotion.HandChargeDust(context.LeftHand, chargeT * 0.8f, context.DayFormBlend);
            EmpressMotion.HandChargeDust(context.RightHand, chargeT * 0.8f, context.DayFormBlend);
        }
        else {
            context.Pose = EmpressPose.Idle;
            context.PoseTimer = 0f;
        }

        if (casting && beat == 8) {
            CastWave(context, npc, target, waveIdx);
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);

        if (Timer >= TotalTime) {
            return new EmpressConnectorState();
        }
        return null;
    }

    private void CastWave(EmpressStateContext context, NPC npc, Player target, int waveIdx) {
        PlayLocal(SoundID.Item162 with { Volume = 1f, Pitch = -0.15f + waveIdx * 0.12f }, npc.Center);
        EmpressMotion.Shake(npc.Center, 3f, 10);

        if (VaultUtils.isClient || !target.Alives()) {
            return;
        }

        Vector2 anchor = target.Center;
        int orientation = waveIdx % 3;
        int halfLanes = context.IsDeathMode ? 5 : 4;

        bool fromPositive = Main.rand.NextBool();

        switch (orientation) {
            case 0: {
                float gridBase = anchor.Y + LaneSpacing * 0.5f;
                for (int lane = -halfLanes; lane <= halfLanes; lane++) {
                    float y = gridBase + lane * LaneSpacing;
                    float dirSign = fromPositive ? -1f : 1f;
                    float x = anchor.X - dirSign * 1350f;
                    float angle = dirSign > 0 ? 0f : MathHelper.Pi;
                    int stagger = (lane + halfLanes) * StaggerStep;
                    float hue = (lane + halfLanes) / (float)(halfLanes * 2 + 1);
                    EmpressCast.Lance(npc, new Vector2(x, y - RailGap), angle, context.LanceDamage, hue,
                        context.Scaled(BaseTelegraph) + stagger);
                    EmpressCast.Lance(npc, new Vector2(x, y + RailGap), angle, context.LanceDamage,
                        (hue + 0.05f) % 1f, context.Scaled(BaseTelegraph) + stagger + 3);
                }
                break;
            }
            case 1: {
                float gridBase = anchor.X + LaneSpacing * 0.5f;
                int halfCols = halfLanes + 1;
                for (int lane = -halfCols; lane <= halfCols; lane++) {
                    float x = gridBase + lane * LaneSpacing;
                    float y = anchor.Y - 1150f;
                    int stagger = (lane + halfCols) * StaggerStep;
                    float hue = 0.5f + (lane + halfCols) / (float)(halfCols * 2 + 1) * 0.5f;
                    EmpressCast.Lance(npc, new Vector2(x - RailGap, y), MathHelper.PiOver2, context.LanceDamage, hue,
                        context.Scaled(BaseTelegraph) + stagger);
                    EmpressCast.Lance(npc, new Vector2(x + RailGap, y), MathHelper.PiOver2, context.LanceDamage,
                        (hue + 0.05f) % 1f, context.Scaled(BaseTelegraph) + stagger + 3);
                }
                break;
            }
            default: {
                float diagAngle = fromPositive ? MathHelper.PiOver4 : MathHelper.Pi - MathHelper.PiOver4;
                Vector2 dir = diagAngle.ToRotationVector2();
                Vector2 perp = dir.RotatedBy(MathHelper.PiOver2);
                for (int lane = -halfLanes; lane <= halfLanes; lane++) {
                    Vector2 pos = anchor + perp * (lane * LaneSpacing + LaneSpacing * 0.5f) - dir * 1350f;
                    int stagger = Math.Abs(lane) * (StaggerStep + 2);
                    float hue = 0.75f + lane / (float)(halfLanes * 2 + 1) * 0.5f;
                    EmpressCast.Lance(npc, pos - perp * RailGap, diagAngle, context.LanceDamage, hue,
                        context.Scaled(BaseTelegraph + 8) + stagger);
                    EmpressCast.Lance(npc, pos + perp * RailGap, diagAngle, context.LanceDamage,
                        (hue + 0.05f) % 1f, context.Scaled(BaseTelegraph + 8) + stagger + 3);
                }
                break;
            }
        }
    }
}
