// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressSwordRainState.cs at commit 0d48d1651f.

using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>Blades in an arc around her aim for a while and fly off in a ripple. Every volley can have another target.</summary>
[VaultState((int)EmpressStateIndex.SwordRain, typeof(EmpressStateContext))]
internal class EmpressSwordRainState : EmpressStateBase
{
    public override string StateName => "EmpressSwordRain";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.SwordRain;

    private int VolleyCount => Context.IsSecondPhase ? 3 : 2;
    private int BladesPerVolley => Context.IsSecondPhase ? 14 : 12;
    private int VolleyTime => Context.Scaled(118);
    private int TotalTime => VolleyCount * VolleyTime + Context.Scaled(50);

    private const int BaseHover = 56;
    private const int SummonStagger = 2;

    private EmpressStateContext Context;

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        int volleyIdx = Timer / VolleyTime;
        int beat = Timer % VolleyTime;
        bool casting = volleyIdx < VolleyCount;

        if (target.Alives()) {
            int side = volleyIdx % 2 == 0 ? -1 : 1;
            Vector2 dest = target.Center + new Vector2(side * 360f, -340f) + EmpressMotion.Breathing(context.FightClock, 0.9f);
            GlideTo(npc, dest, 0.02f, 0.088f, 22f);
        }

        if (casting) {
            int summonWindow = BladesPerVolley * SummonStagger;
            int hover = context.Scaled(BaseHover);
            if (beat < summonWindow + 8) {
                context.Pose = EmpressPose.CastRight;
                context.PoseTimer = 20f;
                context.SetChargeState(2, beat / (float)summonWindow * 0.6f);
                EmpressMotion.HandChargeDust(context.RightHand, beat / (float)summonWindow * 0.6f, context.DayFormBlend);
            }
            else if (beat > hover - 8 && beat < hover + BladesPerVolley * 4) {
                context.Pose = EmpressPose.CastBoth;
                context.PoseTimer = 20f;
                context.ResetChargeState();
            }
            else {
                context.Pose = EmpressPose.Idle;
                context.PoseTimer = 0f;
            }

            if (beat < summonWindow && beat % SummonStagger == 0) {
                int bladeIdx = beat / SummonStagger;
                SummonBlade(context, npc, target, volleyIdx, bladeIdx);
            }

            if (beat == 2) {
                PlayLocal(SoundID.Item161 with { Volume = 0.6f, Pitch = 0.3f }, npc.Center);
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

    private void SummonBlade(EmpressStateContext context, NPC npc, Player target, int volleyIdx, int bladeIdx) {
        if (VaultUtils.isClient || !target.Alives()) {
            return;
        }
        int count = BladesPerVolley;
        float arcSpan = MathHelper.ToRadians(200f);
        float arcStart = -MathHelper.PiOver2 - arcSpan * 0.5f;
        float angle = arcStart + arcSpan * (bladeIdx / (float)(count - 1));
        Vector2 pos = npc.Center + angle.ToRotationVector2() * 205f;

        int rippleIdx = volleyIdx % 2 == 0 ? bladeIdx : count - 1 - bladeIdx;
        int hover = context.Scaled(BaseHover) - bladeIdx * SummonStagger + rippleIdx * 4;
        float hue = bladeIdx / (float)count;

        EmpressCast.Blade(npc, pos, hover, context.BladeDamage, hue, PickVolleyTarget(npc, volleyIdx));
    }

    private static int PickVolleyTarget(NPC npc, int volleyIdx) {
        int seen = 0;
        int fallback = npc.target;
        for (int i = 0; i < Main.maxPlayers; i++) {
            Player p = Main.player[i];
            if (!p.active || p.dead || npc.Distance(p.Center) > 2800f) {
                continue;
            }
            if (seen == volleyIdx % Math.Max(CountNearPlayers(npc), 1)) {
                return i;
            }
            seen++;
        }
        return fallback;
    }

    private static int CountNearPlayers(NPC npc) {
        int count = 0;
        for (int i = 0; i < Main.maxPlayers; i++) {
            Player p = Main.player[i];
            if (p.active && !p.dead && npc.Distance(p.Center) <= 2800f) {
                count++;
            }
        }
        return count;
    }
}
