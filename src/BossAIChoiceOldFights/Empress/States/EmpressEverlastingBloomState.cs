// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressEverlastingBloomState.cs at commit 0d48d1651f.

using InnoVault.PRT;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>Second phase: rings of petals with burning trails, and a fan of bolts that follow their target for a while.</summary>
[VaultState((int)EmpressStateIndex.EverlastingBloom, typeof(EmpressStateContext))]
internal class EmpressEverlastingBloomState : EmpressStateBase
{
    public override string StateName => "EmpressEverlastingBloom";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.EverlastingBloom;

    private int TotalTime => Context.Scaled(300);

    private EmpressStateContext Context;

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        if (target.Alives()) {
            GlideTo(npc, target.Center + new Vector2(0f, -430f) + EmpressMotion.Breathing(context.FightClock, 2.1f, 16f), 0.008f, 0.1f, 7f);
        }
        else {
            npc.velocity *= 0.94f;
        }

        int castA = Context.Scaled(40);
        int castB = Context.Scaled(102);
        int castC = Context.Scaled(172);
        int castD = Context.Scaled(212);

        if (Timer < castB + 20) {
            context.Pose = EmpressPose.CastRight;
            context.PoseTimer = 20f;
        }
        else if (Timer < castC) {
            context.Pose = EmpressPose.Dance;
            context.PoseTimer = MathHelper.Clamp(Timer - castB, 10f, 170f);
        }
        else {
            context.Pose = EmpressPose.CastBoth;
            context.PoseTimer = 20f;
        }

        if (Timer > castA - 16 && Timer < castA) {
            context.SetChargeState(2, (Timer - (castA - 16)) / 16f);
            EmpressMotion.HandChargeDust(context.RightHand, (Timer - (castA - 16)) / 16f, context.DayFormBlend);
        }

        if (Timer == castA) {
            CastPetalRing(context, npc, 18, 0.0105f, 3.3f, 0f);
            PlayLocal(SoundID.Item163 with { Volume = 1f }, npc.Center);
            EmpressMotion.Shake(npc.Center, 3f, 10);
        }
        if (Timer == castB) {
            CastPetalRing(context, npc, 18, -0.0105f, 3.7f, MathHelper.TwoPi / 36f);
            PlayLocal(SoundID.Item163 with { Volume = 0.9f, Pitch = 0.18f }, npc.Center);
        }
        if (Timer == castC) {
            CastHomingFan(context, npc);
            PlayLocal(SoundID.Item164 with { Volume = 0.9f }, npc.Center);
        }
        if (Timer == castD) {
            CastPetalRing(context, npc, 12, 0.017f, 4.4f, 0f);
            PlayLocal(SoundID.Item163 with { Volume = 0.8f, Pitch = 0.35f }, npc.Center);
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);
        if (!VaultUtils.isServer && Timer > castA && Main.rand.NextBool(3)) {
            Vector2 rainPos = npc.Center + new Vector2(Main.rand.NextFloat(-900f, 900f), Main.rand.NextFloat(-500f, -200f));
            PRTLoader.NewParticle<PRT_EmpressPetalDust>(rainPos,
                new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(0.5f, 1.3f)),
                Main.hslToRgb(Main.rand.NextFloat(), 0.85f, 0.64f), Main.rand.NextFloat(0.4f, 0.75f))?.Configure(40, 0.5f);
        }

        if (Timer >= TotalTime) {
            return new EmpressConnectorState();
        }
        return null;
    }

    private void CastPetalRing(EmpressStateContext context, NPC npc, int count, float curve, float speed, float angleOffset) {
        if (VaultUtils.isClient) {
            return;
        }
        EmpressCast.Radiance(npc, npc.Center, 150f, 18, curve > 0 ? 0.85f : 0.3f);
        for (int i = 0; i < count; i++) {
            float angle = MathHelper.TwoPi / count * i + angleOffset;
            Vector2 dir = angle.ToRotationVector2();
            float hue = angle / MathHelper.TwoPi;
            EmpressCast.Petal(npc, npc.Center + dir * 40f, dir * speed, context.PetalDamage, curve, hue,
                context.IsDeathMode ? 2f : 1f);
        }
    }

    private void CastHomingFan(EmpressStateContext context, NPC npc) {
        if (VaultUtils.isClient) {
            return;
        }
        int count = context.IsDeathMode ? 12 : 10;
        for (int i = 0; i < count; i++) {
            float angle = MathHelper.ToRadians(-160f + 140f * (i / (float)(count - 1)));
            Vector2 vel = angle.ToRotationVector2() * 8.6f;
            float hue = i / (float)count;
            EmpressCast.Bolt(npc, npc.Center + new Vector2(0f, -30f), vel, context.BoltDamage, 3, hue, npc.target);
        }
    }
}
