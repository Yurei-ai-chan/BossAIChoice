// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressDeathState.cs at commit 0d48d1651f.

using InnoVault.PRT;
using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>The death scene: she staggers, rises, gathers her light and dissolves into butterflies. Then she dies as in the game, which counts the kill and drops what she has.</summary>
[VaultState((int)EmpressStateIndex.Death, typeof(EmpressStateContext))]
internal class EmpressDeathState : EmpressStateBase
{
    public override string StateName => "EmpressDeath";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.Death;

    internal const int StaggerEnd = 70;
    internal const int AscendEnd = 170;
    internal const int GatherEnd = 235;
    internal const int TotalTime = 335;

    public override void OnEnter(EmpressStateContext context) {
        base.OnEnter(context);
        NPC npc = context.Npc;
        context.DeathPerformanceFinished = false;
        EmpressCast.ClearHostileProjectiles();
        npc.dontTakeDamage = true;
        npc.damage = 0;
        if (npc.life < 1) {
            npc.life = 1;
        }
        npc.velocity *= 0.3f;
        for (int i = 0; i < npc.buffType.Length; i++) {
            npc.buffTime[i] = 0;
        }
        PlayLocal(SoundID.Item161 with { Volume = 0.9f, Pitch = -0.4f }, npc.Center);
        PlayLocal(SoundID.NPCDeath62 with { Volume = 0.55f, Pitch = 0.3f }, npc.Center);
    }

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        NPC npc = context.Npc;
        Timer++;

        npc.dontTakeDamage = true;
        npc.damage = 0;
        if (npc.life < 1) {
            npc.life = 1;
        }

        if (Timer < StaggerEnd) {
            StaggerUpdate(context, npc);
        }
        else if (Timer < AscendEnd) {
            AscendUpdate(context, npc);
        }
        else if (Timer < GatherEnd) {
            GatherUpdate(context, npc);
        }
        else {
            DissolveUpdate(context, npc);
        }

        if (Timer >= TotalTime && !VaultUtils.isClient) {
            context.DeathPerformanceFinished = true;
            npc.dontTakeDamage = false;
            npc.life = 0;
            npc.HitEffect();
            // The game does the rest: the kill counts, she drops what she has, and a boss rush goes on.
            npc.checkDead();
            npc.netUpdate = true;
        }
        return null;
    }

    public override void OnExit(EmpressStateContext context) {
        base.OnExit(context);
        if (!context.DeathPerformanceFinished && context.Npc != null) {
            context.Npc.dontTakeDamage = false;
        }
    }

    private void StaggerUpdate(EmpressStateContext context, NPC npc) {
        context.Pose = EmpressPose.Idle;
        context.PoseTimer = 0f;

        float sag = (float)Math.Sin(Timer * 0.09f);
        npc.velocity = new Vector2((float)Math.Sin(Timer * 0.23f) * 0.8f, 0.6f + sag * 0.9f);

        if (!VaultUtils.isServer) {
            if (Timer % 4 == 0) {
                float hue = Main.rand.NextFloat();
                Vector2 crack = npc.Center + Main.rand.NextVector2Circular(46f, 66f);
                PRTLoader.NewParticle<PRT_EmpressSpark>(crack, Main.rand.NextVector2Circular(2.5f, 2.5f),
                    EmpressMotion.Prism(hue, 0.72f), Main.rand.NextFloat(0.8f, 1.4f))?.Configure(20, hue);
            }
            if (Timer % 16 == 0) {
                PRTLoader.NewParticle<PRT_EmpressRipple>(npc.Center, Vector2.Zero, Color.White, 0.5f)?
                    .Configure(16, Main.rand.NextFloat());
                EmpressMotion.CinematicShake(npc.Center, 2f, 8);
            }
        }
        if (Timer == StaggerEnd - 12) {
            PlayLocal(SoundID.Item161 with { Volume = 0.8f, Pitch = 0.15f }, npc.Center);
        }
    }

    private void AscendUpdate(EmpressStateContext context, NPC npc) {
        context.Pose = EmpressPose.Spawn;
        context.PoseTimer = MathHelper.Clamp(Timer - StaggerEnd, 0f, 100f);

        float t = (Timer - StaggerEnd) / (float)(AscendEnd - StaggerEnd);
        npc.velocity = Vector2.Lerp(npc.velocity, new Vector2(0f, -3.4f * (1f - t * 0.4f)), 0.05f);

        if (Timer == StaggerEnd + 12 && !VaultUtils.isClient) {
            EmpressCast.Aurora(npc, npc.Center + new Vector2(-360f, -160f), 0.6f, 0.06f, 250, 0);
            EmpressCast.Aurora(npc, npc.Center + new Vector2(360f, -160f), 2.8f, -0.06f, 250, 0);
        }
        if (Timer == StaggerEnd + 14) {
            PlayLocal(SoundID.Item165 with { Volume = 0.85f, Pitch = -0.2f }, npc.Center);
        }

        if (!VaultUtils.isServer) {
            EmpressScreenFX.DeclareAmbient(0.3f + t * 0.3f);
            if (Timer % 2 == 0) {
                float hue = Main.rand.NextFloat();
                Vector2 spawn = npc.Center + new Vector2(Main.rand.NextFloat(-260f, 260f), Main.rand.NextFloat(120f, 300f));
                PRTLoader.NewParticle<PRT_EmpressSpark>(spawn, (npc.Center - spawn) * 0.03f,
                    EmpressMotion.Prism(hue, 0.66f), Main.rand.NextFloat(0.6f, 1.1f))?.Configure(30, hue);
            }
        }
    }

    private void GatherUpdate(EmpressStateContext context, NPC npc) {
        context.Pose = EmpressPose.Transform;
        context.PoseTimer = MathHelper.Clamp((Timer - AscendEnd) / (float)(GatherEnd - AscendEnd) * 58f, 0f, 58f);

        npc.velocity *= 0.9f;
        float t = (Timer - AscendEnd) / (float)(GatherEnd - AscendEnd);
        context.SetChargeState(3, t);

        bool silence = Timer > GatherEnd - 12;
        if (!VaultUtils.isServer && Timer == GatherEnd - 12) {
            PRTLoader.NewParticle<PRT_EmpressRipple>(npc.Center, Vector2.Zero, Color.White, 0.8f)?
                .Configure(12, 0.6f);
        }
        if (!VaultUtils.isServer && !silence) {
            EmpressScreenFX.DeclareAmbient(0.6f + t * 0.3f);
            if (Main.rand.NextFloat() < 0.45f + t * 0.5f) {
                float hue = Main.rand.NextFloat();
                Vector2 spawn = npc.Center + Main.rand.NextVector2CircularEdge(420f, 440f) * (1f - t * 0.55f);
                PRTLoader.NewParticle<PRT_EmpressSpark>(spawn, (npc.Center - spawn) * (0.05f + t * 0.07f),
                    EmpressMotion.Prism(hue, 0.74f), Main.rand.NextFloat(0.8f, 1.3f))?.Configure(14, hue);
            }
        }
        if (Timer == AscendEnd + 8) {
            PlayLocal(SoundID.Item161 with { Volume = 0.9f, Pitch = 0.3f }, npc.Center);
        }
    }

    private void DissolveUpdate(EmpressStateContext context, NPC npc) {
        context.Pose = EmpressPose.Idle;
        context.PoseTimer = 0f;
        context.ResetChargeState();
        npc.velocity *= 0.92f;

        int dissolveT = Timer - GatherEnd;

        npc.Opacity = MathHelper.Clamp(1f - dissolveT / 55f, 0f, 1f);

        if (dissolveT == 1) {
            EmpressCast.Radiance(npc, npc.Center, 720f, 44, 0.62f);
            EmpressMotion.CinematicShake(npc.Center, 10f, 34);
            if (!VaultUtils.isServer) {
                EmpressScreenFX.PushPrismPulse(npc.Center, 1f, 46);
                for (int i = 0; i < 56; i++) {
                    float hue = i / 56f;
                    Vector2 vel = Main.rand.NextVector2Circular(6f, 5f) + new Vector2(0f, -1.5f);
                    PRTLoader.NewParticle<PRT_EmpressButterfly>(npc.Center + Main.rand.NextVector2Circular(50f, 70f),
                        vel, EmpressMotion.Prism(hue, 0.68f), Main.rand.NextFloat(0.8f, 1.5f))?
                        .Configure(Main.rand.Next(70, 120), hue);
                }
            }
            PlayLocal(SoundID.Item162 with { Volume = 1f, Pitch = 0.15f }, npc.Center);
            PlayLocal(SoundID.Item163 with { Volume = 1f }, npc.Center);
        }
        if ((dissolveT == 10 || dissolveT == 20) && !VaultUtils.isClient) {
            float radius = dissolveT == 10 ? 440f : 260f;
            EmpressCast.Radiance(npc, npc.Center + Main.rand.NextVector2Circular(40f, 40f), radius, 34, 0.3f + dissolveT * 0.02f);
        }

        if (dissolveT == 26 && !VaultUtils.isServer) {
            for (int i = 0; i < 18; i++) {
                float hue = Main.rand.NextFloat();
                PRTLoader.NewParticle<PRT_EmpressButterfly>(npc.Center + Main.rand.NextVector2Circular(140f, 120f),
                    new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-3.5f, -1.2f)),
                    EmpressMotion.Prism(hue, 0.66f), Main.rand.NextFloat(0.6f, 1.1f))?
                    .Configure(Main.rand.Next(80, 130), hue);
            }
        }

        if (!VaultUtils.isServer) {
            float decay = MathHelper.Clamp(1f - dissolveT / 90f, 0f, 1f);
            EmpressScreenFX.DeclareAmbient(0.7f * decay);
            if (dissolveT < 70 && Timer % 2 == 0) {
                float hue = Main.rand.NextFloat();
                PRTLoader.NewParticle<PRT_EmpressPetalDust>(npc.Center + Main.rand.NextVector2Circular(90f, 110f),
                    new Vector2(Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-1.8f, -0.4f)),
                    EmpressMotion.Prism(hue, 0.64f), Main.rand.NextFloat(0.5f, 1f))?.Configure(50, hue);
            }
        }
    }
}
