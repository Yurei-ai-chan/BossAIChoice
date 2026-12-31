// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressLightBindWaltzState.cs at commit 0d48d1651f.

using InnoVault.PRT;
using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>She holds the player whom the sigil has caught, dashes past them three times and throws them away with a burst of light. The player does their own part in <see cref="EmpressGrabPerformancePlayer"/>.</summary>
[VaultState((int)EmpressStateIndex.LightBindWaltz, typeof(EmpressStateContext))]
internal class EmpressLightBindWaltzState : EmpressStateBase
{
    public override string StateName => "EmpressLightBindWaltz";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.LightBindWaltz;

    internal const int BindHold = 36;
    internal const int PassCount = 3;
    internal const int PassLen = 46;
    internal const int FinaleStart = BindHold + PassCount * PassLen;
    internal const int GatherEnd = 206;
    internal const int BurstTick = 218;
    /// <summary>Until then the camera goes back to the player.</summary>
    internal const int CameraEnd = 250;
    internal const int TotalTime = 270;
    internal const float CaptureRadius = 130f;
    /// <summary>So far from where they were caught a player is not held any more.</summary>
    internal const float LetsGoAt = 640f;
    internal const int GrabCooldownTicks = 2700;

    private const int GlideEnd = 26;
    private const int IgniteBeat = 32;
    private const int CrossBeat = 37;
    private const float DashSpeed = 74f;
    private const float StationRadius = 380f;

    internal static int PassStart(int k) => BindHold + k * PassLen;
    internal static int PassHitTick(int k) => PassStart(k) + CrossBeat;

    private static readonly float[] PassAngles = [-0.55f, MathHelper.Pi + 0.55f, -0.12f];
    private static readonly float[] PassSideOffsets = [48f, -48f, -40f];

    private EmpressStateContext Context;
    private int victimIndex = -1;
    private Vector2 serverAnchor;

    /// <summary>Who is held, or -1.</summary>
    internal int Victim => victimIndex;

    public override void OnEnter(EmpressStateContext context) {
        base.OnEnter(context);
        Context = context;
        NPC npc = context.Npc;
        victimIndex = npc.target;
        Player victim = ValidVictim();
        Vector2 vpos = victim?.Center ?? npc.Center;
        serverAnchor = vpos;

        EmpressCast.ClearHostileProjectiles();

        if (victim != null) {
            EmpressCast.LightBind(npc, vpos, victimIndex, BurstTick + 2, 0.13f);
            Vector2 station = vpos - PassAngles[0].ToRotationVector2() * StationRadius;
            EmpressMotion.PrismStep(npc, station);
            if (!VaultUtils.isClient) {
                npc.netUpdate = true;
            }
        }

        PlayLocal(SoundID.Item163 with { Volume = 1f, Pitch = -0.35f }, vpos);
        PlayLocal(SoundID.Item160 with { Volume = 0.7f, Pitch = 0.4f }, vpos);
        EmpressMotion.CinematicShake(vpos, 5f, 14);
        if (!VaultUtils.isServer) {
            PulseNear(vpos, 0.5f, 22);
            PRTLoader.NewParticle<PRT_EmpressRipple>(vpos, Vector2.Zero, Color.White, 0.9f)?.Configure(18, 0.13f);
            for (int i = 0; i < 12; i++) {
                float hue = (0.1f + i / 12f * 0.12f) % 1f;
                Vector2 spawn = vpos + Main.rand.NextVector2CircularEdge(120f, 120f);
                PRTLoader.NewParticle<PRT_EmpressSpark>(spawn, (vpos - spawn) * 0.09f,
                    EmpressMotion.Prism(hue, 0.72f), Main.rand.NextFloat(0.7f, 1.1f))?.Configure(16, hue);
            }
        }
    }

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Timer++;

        Player victim = ValidVictim();

        if (!VaultUtils.isClient) {
            if (victim == null || Vector2.Distance(victim.Center, serverAnchor) > LetsGoAt) {
                EmpressCast.KillLightBind(victimIndex);
                return new EmpressConnectorState();
            }
        }

        Vector2 vpos = victim?.Center ?? npc.Center;

        if (Timer < BindHold) {
            BindUpdate(context, npc, vpos);
        }
        else if (Timer < FinaleStart) {
            DanceUpdate(context, npc, vpos);
        }
        else if (Timer < BurstTick) {
            GatherUpdate(context, npc, vpos);
        }
        else {
            ReleaseUpdate(context, npc, vpos);
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);

        if (Timer >= TotalTime) {
            return new EmpressConnectorState();
        }
        return null;
    }

    public override void OnExit(EmpressStateContext context) {
        base.OnExit(context);
        context.Npc.damage = 0;
        EmpressCast.KillLightBind(victimIndex);
    }

    private Player ValidVictim() {
        if (victimIndex < 0 || victimIndex >= Main.maxPlayers) {
            return null;
        }
        Player p = Main.player[victimIndex];
        return p.Alives() ? p : null;
    }

    private static void PulseNear(Vector2 pos, float intensity, int life) {
        if (VaultUtils.isServer || Main.LocalPlayer.Distance(pos) > 2000f) {
            return;
        }
        EmpressScreenFX.PushPrismPulse(pos, intensity, life);
    }

    private void BindUpdate(EmpressStateContext context, NPC npc, Vector2 vpos) {
        if (Timer < 14) {
            npc.velocity *= 0.7f;
            context.Pose = EmpressPose.Idle;
            context.PoseTimer = 0f;
            return;
        }
        context.Pose = EmpressPose.CastBoth;
        context.PoseTimer = 20f;
        float t = (Timer - 14f) / (BindHold - 14f);
        context.SetChargeState(3, t);
        EmpressMotion.HandChargeDust(context.LeftHand, t, context.DayFormBlend);
        EmpressMotion.HandChargeDust(context.RightHand, t, context.DayFormBlend);
        npc.velocity *= 0.9f;
        if (Timer == 14) {
            PlayLocal(SoundID.Item165 with { Volume = 0.6f, Pitch = 0.2f }, npc.Center);
        }
    }

    private void DanceUpdate(EmpressStateContext context, NPC npc, Vector2 vpos) {
        int passIdx = Math.Clamp((Timer - BindHold) / PassLen, 0, PassCount - 1);
        int beat = (Timer - BindHold) % PassLen;

        Vector2 dashDir = PassAngles[passIdx].ToRotationVector2();
        Vector2 perp = dashDir.RotatedBy(MathHelper.PiOver2);
        Vector2 crossPoint = vpos + perp * PassSideOffsets[passIdx];
        Vector2 station = crossPoint - dashDir * StationRadius;

        if (beat < GlideEnd) {
            GlideTo(npc, station, 0.05f, 0.12f, 34f);
            if (beat >= 14) {
                npc.Center += EmpressMotion.ReelBack(-dashDir, (beat - 14) / 12f, 5.4f);
            }
            context.Pose = EmpressPose.Dance;
            context.PoseTimer = MathHelper.Clamp(beat * 2.4f, 10f, 60f);
            context.SetChargeState(3, beat / (float)GlideEnd * 0.7f);
        }
        else if (beat < IgniteBeat) {
            npc.velocity *= 0.5f;
            context.Pose = EmpressPose.Dance;
            context.PoseTimer = 60f;
            context.SetChargeState(3, 1f);
            if (beat == GlideEnd) {
                PlayLocal(SoundID.Item160 with { Volume = 0.95f, Pitch = 0.05f + passIdx * 0.13f }, npc.Center);
            }
        }
        else {
            if (beat == IgniteBeat) {
                Vector2 aim = (crossPoint - npc.Center).SafeNormalize(dashDir);
                npc.velocity = aim * DashSpeed;
                PulseNear(npc.Center, 0.24f, 12);
            }
            context.Pose = npc.velocity.X < 0f ? EmpressPose.DashLeft : EmpressPose.DashRight;
            context.PoseTimer = MathHelper.Clamp(30f + (beat - IgniteBeat) * 5f, 0f, 90f);
            context.ResetChargeState();

            if (beat == CrossBeat) {
                CrossFlash(vpos, dashDir, passIdx);
            }
            if (beat > CrossBeat + 2) {
                npc.velocity *= 0.72f;
            }
            if (!VaultUtils.isServer && npc.velocity.Length() > 20f && Main.rand.NextBool(2)) {
                float hue = (0.5f + passIdx * 0.17f + Main.rand.NextFloat(0.08f)) % 1f;
                PRTLoader.NewParticle<PRT_EmpressSpark>(npc.Center + Main.rand.NextVector2Circular(30f, 40f),
                    -npc.velocity * 0.06f, EmpressMotion.Prism(hue, 0.66f),
                    Main.rand.NextFloat(0.6f, 1f))?.Configure(14, hue);
            }
        }
    }

    private void CrossFlash(Vector2 vpos, Vector2 dashDir, int passIdx) {
        PlayLocal(SoundID.Item162 with { Volume = 0.75f, Pitch = 0.22f + passIdx * 0.12f, MaxInstances = 3 }, vpos);
        EmpressMotion.CinematicShake(vpos, 3.5f, 10);
        if (VaultUtils.isServer) {
            return;
        }
        PRTLoader.NewParticle<PRT_EmpressRipple>(vpos, Vector2.Zero, Color.White, 0.5f)?.Configure(12, 0.13f);
        Vector2 perp = dashDir.RotatedBy(MathHelper.PiOver2);
        for (int i = 0; i < 10; i++) {
            float side = i % 2 == 0 ? 1f : -1f;
            float hue = (0.55f + passIdx * 0.17f + i * 0.02f) % 1f;
            Vector2 vel = perp * side * Main.rand.NextFloat(2.5f, 7f) + dashDir * Main.rand.NextFloat(-1.5f, 1.5f);
            PRTLoader.NewParticle<PRT_EmpressSpark>(vpos + Main.rand.NextVector2Circular(16f, 24f), vel,
                EmpressMotion.Prism(hue, 0.7f), Main.rand.NextFloat(0.7f, 1.15f))?.Configure(18, hue);
        }
    }

    private void GatherUpdate(EmpressStateContext context, NPC npc, Vector2 vpos) {
        GlideTo(npc, vpos + new Vector2(0f, -300f), 0.04f, 0.12f, 26f);
        context.Pose = EmpressPose.CastBoth;
        context.PoseTimer = 20f;
        float t = (Timer - FinaleStart) / (float)(BurstTick - FinaleStart);
        context.SetChargeState(3, t);

        if (Timer == FinaleStart + 2) {
            PlayLocal(SoundID.Item161 with { Volume = 0.9f, Pitch = 0.35f }, npc.Center);
        }
        if (!VaultUtils.isServer && Timer < GatherEnd && Main.rand.NextFloat() < 0.3f + t * 0.5f) {
            float hue = Main.rand.NextFloat();
            Vector2 spawn = vpos + Main.rand.NextVector2CircularEdge(340f, 340f) * (1f - t * 0.45f);
            PRTLoader.NewParticle<PRT_EmpressSpark>(spawn, (vpos - spawn) * (0.06f + t * 0.05f),
                EmpressMotion.Prism(hue, 0.72f), Main.rand.NextFloat(0.7f, 1.2f))?.Configure(14, hue);
        }
        if (!VaultUtils.isServer && Timer == GatherEnd) {
            PRTLoader.NewParticle<PRT_EmpressRipple>(vpos, Vector2.Zero, Color.White, 0.6f)?.Configure(12, 0.6f);
        }
    }

    private void ReleaseUpdate(EmpressStateContext context, NPC npc, Vector2 vpos) {
        if (Timer == BurstTick) {
            EmpressCast.Radiance(npc, vpos, 620f, 44, 0.62f);
            EmpressMotion.CinematicShake(vpos, 9f, 30);
            PlayLocal(SoundID.Item162 with { Volume = 1f, Pitch = 0.1f }, vpos);
            PlayLocal(SoundID.Item163 with { Volume = 1f, Pitch = -0.1f }, vpos);
            npc.velocity = new Vector2(0f, -6.5f);
            PulseNear(vpos, 0.9f, 40);
            if (!VaultUtils.isServer) {
                for (int i = 0; i < 16; i++) {
                    float hue = i / 16f;
                    PRTLoader.NewParticle<PRT_EmpressButterfly>(vpos + Main.rand.NextVector2Circular(40f, 50f),
                        Main.rand.NextVector2Circular(4f, 3.5f) + new Vector2(0f, -1.2f),
                        EmpressMotion.Prism(hue, 0.68f), Main.rand.NextFloat(0.7f, 1.2f))?
                        .Configure(Main.rand.Next(60, 100), hue);
                }
            }
        }
        npc.velocity *= 0.94f;
        context.Pose = EmpressPose.Idle;
        context.PoseTimer = 0f;
        context.ResetChargeState();
    }
}
