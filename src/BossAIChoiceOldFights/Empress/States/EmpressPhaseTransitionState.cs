// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressPhaseTransitionState.cs at commit 0d48d1651f.

using InnoVault.PRT;
using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>At half of her life she gathers her light and bursts into the second phase.</summary>
[VaultState((int)EmpressStateIndex.PhaseTransition, typeof(EmpressStateContext))]
internal class EmpressPhaseTransitionState : EmpressStateBase
{
    public override string StateName => "EmpressPhaseTransition";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.PhaseTransition;

    private const int BurstFrame = 90;
    private const int TotalTime = 200;

    public override void OnEnter(EmpressStateContext context) {
        base.OnEnter(context);
        NPC npc = context.Npc;
        EmpressCast.ClearHostileProjectiles();
        npc.velocity *= 0.4f;
        npc.damage = 0;
        PlayLocal(SoundID.Item161 with { Volume = 1f }, npc.Center);
    }

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        npc.velocity *= 0.95f;
        npc.damage = 0;
        npc.dontTakeDamage = Timer >= 30 && Timer <= 170;

        context.Pose = EmpressPose.Transform;
        context.PoseTimer = Timer;

        if (Timer < BurstFrame) {
            float p = Timer / (float)BurstFrame;
            context.SetChargeState(3, p);
            if (!VaultUtils.isServer && Timer < BurstFrame - 4 && Main.rand.NextFloat() < 0.3f + p * 0.55f) {
                float hue = Main.rand.NextFloat();
                Vector2 spawn = npc.Center + Main.rand.NextVector2CircularEdge(300f, 320f) * (1f - p * 0.4f);
                PRTLoader.NewParticle<PRT_EmpressSpark>(spawn, (npc.Center - spawn) * (0.045f + p * 0.05f),
                    EmpressMotion.Prism(hue, 0.7f), Main.rand.NextFloat(0.7f, 1.2f))?.Configure(18, hue);
            }
        }

        if (Timer == BurstFrame) {
            if (target.Alives()) {
                EmpressMotion.PrismStep(npc, target.Center + new Vector2(0f, -250f));
                if (!VaultUtils.isClient) {
                    npc.netUpdate = true;
                }
            }
            if (!VaultUtils.isClient) {
                npc.ai[3] = (int)npc.ai[3] | 1;
                npc.netUpdate = true;
                context.AttackCounter = 0;
            }
            EmpressCast.Radiance(npc, npc.Center, 640f, 36, 0.7f);
            EmpressCast.Radiance(npc, npc.Center, 300f, 26, 0.2f);
            EmpressMotion.Shake(npc.Center, 8f, 24);
            if (!VaultUtils.isServer) {
                EmpressScreenFX.PushPrismPulse(npc.Center, 1f, 38);
                for (int i = 0; i < 12; i++) {
                    float bh = i / 12f;
                    PRTLoader.NewParticle<PRT_EmpressButterfly>(npc.Center,
                        (MathHelper.TwoPi / 12f * i).ToRotationVector2() * Main.rand.NextFloat(3f, 6.5f),
                        EmpressMotion.Prism(bh, 0.7f), Main.rand.NextFloat(0.7f, 1.1f))?.Configure(80, bh);
                }
                for (int i = 0; i < 18; i++) {
                    float sh = Main.rand.NextFloat();
                    PRTLoader.NewParticle<PRT_EmpressSpark>(npc.Center, VaultUtils.RandVr(4f, 13f),
                        EmpressMotion.Prism(sh, 0.72f), Main.rand.NextFloat(0.8f, 1.4f))?.Configure(24, sh);
                }
            }
            PlayLocal(SoundID.Item161 with { Volume = 1f, Pitch = -0.15f }, npc.Center);
            PlayLocal(SoundID.Item163 with { Volume = 1f, Pitch = 0.1f }, npc.Center);
        }

        if (Timer == BurstFrame + 24 || Timer == BurstFrame + 52) {
            PlayLocal(SoundID.Item164 with { Volume = 0.8f, Pitch = 0.15f }, npc.Center);
            if (!VaultUtils.isClient) {
                int ringIdx = Timer == BurstFrame + 24 ? 0 : 1;
                int bolts = 18;
                for (int i = 0; i < bolts; i++) {
                    float angle = MathHelper.TwoPi / bolts * i + ringIdx * 0.17f;
                    float rel = Math.Abs(MathHelper.WrapAngle(angle - MathHelper.PiOver4)) % MathHelper.PiOver2;
                    if (rel < 0.24f || rel > MathHelper.PiOver2 - 0.24f) {
                        continue;
                    }
                    Vector2 dir = angle.ToRotationVector2();
                    EmpressCast.Bolt(npc, npc.Center + dir * 60f, dir * (3.6f + ringIdx * 0.9f),
                        context.BoltDamage, 0, angle / MathHelper.TwoPi + ringIdx * 0.5f);
                }
            }
        }

        if (Timer >= TotalTime) {
            npc.dontTakeDamage = false;
            return new EmpressConnectorState();
        }
        return null;
    }

    public override void OnExit(EmpressStateContext context) {
        base.OnExit(context);
        context.Npc.dontTakeDamage = false;
    }
}
