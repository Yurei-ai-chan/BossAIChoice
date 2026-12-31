// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressCrescentDashState.cs at commit 0d48d1651f.

using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>She dashes across the screen and leaves two walls of bolts. Only here touching her hurts.</summary>
[VaultState((int)EmpressStateIndex.CrescentDash, typeof(EmpressStateContext))]
internal class EmpressCrescentDashState : EmpressStateBase
{
    public override string StateName => "EmpressCrescentDash";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.CrescentDash;

    private int DashCount => Context.IsSecondPhase ? 3 : 2;

    private int PositionTime => Context.Scaled(34);
    private const int FreezeTime = 9;
    private const int DashTime = 34;
    private int RecoverTime => Context.Scaled(18);
    private int CycleTime => PositionTime + FreezeTime + DashTime + RecoverTime;
    private int TotalTime => DashCount * CycleTime + Context.Scaled(26);

    private const float DashDistance = 860f;

    private EmpressStateContext Context;
    private int dashDir = 1;
    private bool launched;

    public override void OnEnter(EmpressStateContext context) {
        base.OnEnter(context);
        Context = context;
        launched = false;
    }

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        int cycleIdx = Timer / CycleTime;
        int beat = Timer % CycleTime;

        if (cycleIdx >= DashCount) {
            npc.damage = 0;
            npc.velocity *= 0.93f;
            context.Pose = EmpressPose.Idle;
            context.PoseTimer = 0f;
            if (Timer >= TotalTime) {
                return new EmpressConnectorState();
            }
            return null;
        }

        context.Pose = dashDir < 0 ? EmpressPose.DashLeft : EmpressPose.DashRight;
        context.PoseTimer = MathHelper.Clamp(beat / (float)CycleTime * 100f, 0f, 100f);

        if (beat < PositionTime) {
            npc.damage = 0;
            launched = false;
            if (target.Alives()) {
                dashDir = target.Center.X > npc.Center.X ? 1 : -1;
                Vector2 dest = target.Center + new Vector2(-dashDir * DashDistance, -8f);
                if (beat == 2 && npc.Distance(dest) > 1500f) {
                    EmpressMotion.PrismStep(npc, dest + new Vector2(0f, -60f));
                    if (!VaultUtils.isClient) {
                        npc.netUpdate = true;
                    }
                }
                GlideTo(npc, dest, 0.03f, 0.11f, 30f);
                float t = beat / (float)PositionTime;
                npc.Center += EmpressMotion.ReelBack(new Vector2(-dashDir, 0f), t, 4.6f);
            }
        }
        else if (beat < PositionTime + FreezeTime) {
            npc.damage = 0;
            npc.velocity *= 0.55f;
            context.SetChargeState(3, (beat - PositionTime) / (float)FreezeTime);
            if (beat == PositionTime + 1) {
                PlayLocal(SoundID.Item160 with { Volume = 1f }, npc.Center);
            }
        }
        else if (beat < PositionTime + FreezeTime + DashTime) {
            int dashBeat = beat - PositionTime - FreezeTime;
            if (dashBeat == 0 && !launched) {
                launched = true;
                float speed = context.IsSecondPhase && cycleIdx == DashCount - 1 ? 68f : 60f;
                npc.velocity = new Vector2(dashDir * speed, 0f);
                EmpressMotion.Shake(npc.Center, 5f, 12);
                if (!VaultUtils.isServer) {
                    EmpressScreenFX.PushPrismPulse(npc.Center, 0.28f, 16);
                }
            }

            if (Math.Abs(npc.velocity.X) >= 20f) {
                npc.damage = context.DayEmpowered ? 9999 : (int)Math.Round(npc.defDamage * 1.35f);
            }
            else {
                npc.damage = 0;
            }

            if (dashBeat % 2 == 0 && Math.Abs(npc.velocity.X) > 24f && !VaultUtils.isClient) {
                int shed = dashBeat / 2;
                float hue = (cycleIdx * 0.31f + shed * 0.034f) % 1f;
                float tilt = (float)Math.Sin(shed * 0.9f) * 0.16f;
                float wallSpeed = context.IsDeathMode ? 3.6f : 3.1f;
                if (shed % 2 == 1) {
                    wallSpeed *= 0.68f;
                }
                Vector2 up = (-MathHelper.PiOver2 + tilt).ToRotationVector2() * wallSpeed;
                Vector2 down = (MathHelper.PiOver2 - tilt).ToRotationVector2() * wallSpeed;
                EmpressCast.Bolt(npc, npc.Center, up, context.BoltDamage, 0, hue);
                EmpressCast.Bolt(npc, npc.Center, down, context.BoltDamage, 0, hue + 0.5f);
            }

            if (dashBeat > DashTime - 12) {
                npc.velocity *= 0.82f;
            }
        }
        else {
            npc.damage = 0;
            npc.velocity *= 0.9f;
            context.ResetChargeState();
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);
        return null;
    }

    public override void OnExit(EmpressStateContext context) {
        base.OnExit(context);
        context.Npc.damage = 0;
    }
}
