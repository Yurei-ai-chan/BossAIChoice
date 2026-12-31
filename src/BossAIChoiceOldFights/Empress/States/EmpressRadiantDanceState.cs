// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressRadiantDanceState.cs at commit 0d48d1651f.

using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>She dances above her target and long rays turn around her, in the second phase in both directions.</summary>
[VaultState((int)EmpressStateIndex.RadiantDance, typeof(EmpressStateContext))]
internal class EmpressRadiantDanceState : EmpressStateBase
{
    public override string StateName => "EmpressRadiantDance";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.RadiantDance;

    private int VolleyCount => Context.IsSecondPhase ? 2 : 3;
    private int VolleyInterval => Context.Scaled(58);
    private int TotalTime => VolleyCount * VolleyInterval + EmpressSunray.TotalLife + Context.Scaled(24);

    private EmpressStateContext Context;

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        if (target.Alives()) {
            GlideTo(npc, target.Center + new Vector2(0f, -420f) + EmpressMotion.Breathing(context.FightClock, 1.2f, 18f), 0.006f, 0.1f, 5f);
        }
        else {
            npc.velocity *= 0.94f;
        }

        context.Pose = EmpressPose.Dance;
        context.PoseTimer = MathHelper.Clamp(Timer, 10f, 170f);

        int volleyIdx = Timer / VolleyInterval;
        int beat = Timer % VolleyInterval;

        if (volleyIdx < VolleyCount) {
            if (beat > VolleyInterval - 16) {
                context.SetChargeState(3, (beat - (VolleyInterval - 16)) / 16f);
            }
            if (beat == VolleyInterval - 1) {
                CastVolley(context, npc, target, volleyIdx);
            }
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);

        if (Timer >= TotalTime) {
            return new EmpressConnectorState();
        }
        return null;
    }

    private void CastVolley(EmpressStateContext context, NPC npc, Player target, int volleyIdx) {
        PlayLocal(SoundID.Item159 with { Volume = 0.95f, Pitch = volleyIdx * 0.1f }, npc.Center);
        EmpressMotion.Shake(npc.Center, 3.4f, 12);

        if (VaultUtils.isClient) {
            return;
        }

        EmpressCast.Radiance(npc, npc.Center, 170f, 20, 0.12f + volleyIdx * 0.3f);

        float baseOffset = target.Alives()
            ? (target.Center - npc.Center).ToRotation() + MathHelper.Pi / 6f
            : 0f;

        if (!context.IsSecondPhase) {
            int rays = 7;
            float sweep = (context.IsDeathMode ? 0.0086f : 0.0074f) * (volleyIdx % 2 == 0 ? 1f : -1f);
            for (int i = 0; i < rays; i++) {
                float angle = baseOffset + MathHelper.TwoPi / rays * (i + volleyIdx * 0.5f);
                EmpressCast.Sunray(npc, angle, sweep, context.SunrayDamage);
            }
        }
        else {
            int rays = 6;
            float sweep = context.IsDeathMode ? 0.0068f : 0.0058f;
            float volleyShift = volleyIdx * MathHelper.TwoPi / rays * 0.33f;
            for (int i = 0; i < rays; i++) {
                float angle = baseOffset + volleyShift + MathHelper.TwoPi / rays * i;
                EmpressCast.Sunray(npc, angle, sweep, context.SunrayDamage);
                EmpressCast.Sunray(npc, angle + MathHelper.TwoPi / rays * 0.5f, -sweep, context.SunrayDamage);
            }
        }
    }
}
