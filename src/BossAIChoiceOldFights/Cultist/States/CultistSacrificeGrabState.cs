// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/States/CultistSacrificeGrabState.cs at commit b1e67bdfad.

using InnoVault.Cinematics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.States;

/// <summary>The grab. Whoever hits a clone gets a brand. Whoever hits one again with the brand is in the middle of a closing seal. They have 48 updates to get out of it, otherwise they are lifted up, the dragon passes through them twice, and a light throws them away.</summary>
[VaultState((int)CultistStateIndex.SacrificeGrab, typeof(CultistStateContext))]
internal class CultistSacrificeGrabState : CultistStateBase
{
    public override string StateName => "SacrificeGrab";
    public override CultistStateIndex StateIndex => CultistStateIndex.SacrificeGrab;

    internal const int SealCloseEnd = 48;
    internal const int SnapEnd = 60;
    internal const int LiftEnd = 88;
    internal const int Beat1Hit = 114;
    internal const int Beat2Hit = 162;
    internal const int FinaleChargeStart = 184;
    internal const int FinaleHit = 232;
    /// <summary>The player is thrown away and can move again.</summary>
    internal const int Launch = FinaleHit + 2;
    /// <summary>The camera is back.</summary>
    internal const int ReleaseEnd = 256;
    internal const int Duration = 288;
    internal const int WhiffTail = 34;

    internal const float SealRadius = 170f;
    internal const float SealStartRadius = 420f;
    internal const float LiftHeight = 110f;
    internal const float RingRadius = 340f;

    internal const int CooldownTicks = 2700;
    internal const int WhiffCooldownTicks = 900;
    internal const int BrandDuration = 1800;

    private int whiffTimer;

    /// <summary>For the server, when somebody has hit a clone among which he hides.</summary>
    /// <returns>Whether the grab begins. Then the clone does not have to answer.</returns>
    internal static bool RegisterMirrorMistake(CultistBossAI bossOverride, int attackerIdx) {
        if (VaultUtils.isClient || bossOverride.Context == null) {
            return false;
        }
        CultistStateContext ctx = bossOverride.Context;
        if (attackerIdx < 0 || attackerIdx >= Main.maxPlayers) {
            return false;
        }
        Player attacker = Main.player[attackerIdx];
        if (!attacker.Alives()) {
            return false;
        }

        if (ctx.BrandTimers[attackerIdx] <= 0) {
            ctx.BrandTimers[attackerIdx] = BrandDuration;
            RespawnBrandProj(ctx, attackerIdx, attacker.Center);
            return false;
        }

        if (!CanTrigger(bossOverride, attacker)) {
            ctx.BrandTimers[attackerIdx] = BrandDuration;
            RespawnBrandProj(ctx, attackerIdx, attacker.Center);
            return false;
        }

        ctx.GrabTargetIndex = attackerIdx;
        ctx.GrabResult = 0;
        ctx.RitualCenter = attacker.Center;
        ctx.BrandTimers[attackerIdx] = 0;
        bossOverride.Machine.ChangeState(new CultistSacrificeGrabState());
        ctx.Npc.netUpdate = true;
        return true;
    }

    /// <summary>A new one instead of a longer one: how long a projectile still lasts is not sent to clients.</summary>
    private static void RespawnBrandProj(CultistStateContext ctx, int playerIdx, Vector2 pos) {
        int brandType = ModContent.ProjectileType<CultistSacrificeBrand>();
        foreach (var p in Main.ActiveProjectiles) {
            if (p.type == brandType && (int)p.ai[0] == playerIdx && (int)p.ai[1] == ctx.Npc.whoAmI) {
                p.Kill();
            }
        }
        Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, Vector2.Zero,
            brandType, 0, 0f, Main.myPlayer, playerIdx, ctx.Npc.whoAmI);
    }

    private static bool CanTrigger(CultistBossAI bossOverride, Player attacker) {
        CultistStateContext ctx = bossOverride.Context;
        NPC npc = ctx.Npc;
        if (ctx.GrabCooldown > 0) {
            return false;
        }
        if (bossOverride.Machine.CurrentState is not CultistMirrorBlinkState) {
            return false;
        }
        if (ctx.StaggerTimer > 0) {
            return false;
        }
        if (!Main.dedServ && CutsceneDirector.CurrentClip != null) {
            return false;
        }
        if (npc.Distance(attacker.Center) > 2400f) {
            return false;
        }
        return true;
    }

    /// <summary>Where the player is held: the seal rises a little with them.</summary>
    internal static Vector2 SealCenter(CultistStateContext context, int t) {
        float lift = t <= SnapEnd
            ? 0f
            : MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((t - SnapEnd) / (float)(LiftEnd - SnapEnd), 0f, 1f));
        return context.RitualCenter - new Vector2(0f, LiftHeight * lift);
    }

    internal static Vector2 RingSlotPos(CultistStateContext context, int t, int slot, int slotCount) {
        float angle = -MathHelper.PiOver2 + MathHelper.TwoPi * slot / Math.Max(slotCount, 1) + t * 0.0045f;
        return SealCenter(context, t) + angle.ToRotationVector2() * RingRadius;
    }

    internal static int RingSlotCount(CultistStateContext context)
        => Math.Max(context.Clones.Count + 1, 2);

    internal static float CloseRadius(int t) {
        float p = MathHelper.Clamp(t / (float)SealCloseEnd, 0f, 1f);
        return MathHelper.Lerp(SealStartRadius, SealRadius, p * p * (3f - 2f * p));
    }

    public override void OnEnter(CultistStateContext context) {
        base.OnEnter(context);
        whiffTimer = 0;
        NPC npc = context.Npc;
        npc.dontTakeDamage = true;
        npc.alpha = 0;
        context.RefreshClones();
        if (!VaultUtils.isClient) {
            CultistBossAI.ClearHostileProjectiles();
            context.GrabResult = 0;
            Projectile.NewProjectile(npc.GetSource_FromAI(), context.RitualCenter, Vector2.Zero,
                ModContent.ProjectileType<CultistSacrificeSeal>(), 0, 0f, Main.myPlayer, npc.whoAmI);
            npc.netUpdate = true;
        }
    }

    public override ICultistState OnUpdate(CultistStateContext context) {
        NPC npc = context.Npc;
        Timer++;
        int t = (int)Timer;

        context.SkipDefaultHover = true;
        context.ElementAura = 1f;
        npc.dontTakeDamage = true;
        CultistScreenFX.DeclareVeil(SealCenter(context, t), 0.5f, context.Element);

        Player victim = ValidVictim(context);

        if (!VaultUtils.isClient) {
            bool victimGone = victim == null;
            bool victimEscapedWorld = !victimGone && context.GrabResult == 1
                && victim.Center.Distance(SealCenter(context, t)) > 1600f;
            if ((victimGone || victimEscapedWorld) && context.GrabResult != 2) {
                context.GrabResult = 2;
                npc.netUpdate = true;
            }
        }

        if (context.GrabResult == 2) {
            whiffTimer++;
            context.CastPose = CultistPose.Stand;
            context.CastGlow = Math.Max(0.6f - whiffTimer * 0.02f, 0f);
            HoldRingPosition(context, npc, t);
            if (whiffTimer >= WhiffTail && !VaultUtils.isClient) {
                return new CultistWeaveState();
            }
            return null;
        }

        if (t < SealCloseEnd) {
            UpdateTelegraph(context, npc, victim, t);
            return null;
        }

        if (t == SealCloseEnd && !VaultUtils.isClient && context.GrabResult == 0) {
            bool caught = victim != null
                && victim.Center.Distance(context.RitualCenter) <= SealRadius;
            context.GrabResult = caught ? 1 : 2;
            npc.netUpdate = true;
            if (!caught) {
                return null;
            }
        }

        if (context.GrabResult == 0) {
            context.CastPose = CultistPose.CastForward;
            context.CastGlow = 1f;
            HoldRingPosition(context, npc, t);
            return null;
        }

        UpdatePerformance(context, npc, t);

        if (t >= Duration && !VaultUtils.isClient) {
            return new CultistWeaveState();
        }
        return null;
    }

    /// <summary>The player of this grab, or null if they are dead or gone.</summary>
    private static Player ValidVictim(CultistStateContext context) {
        int idx = context.GrabTargetIndex;
        if (idx < 0 || idx >= Main.maxPlayers) {
            return null;
        }
        Player player = Main.player[idx];
        return player.Alives() ? player : null;
    }

    private void UpdateTelegraph(CultistStateContext context, NPC npc, Player victim, int t) {
        if (t == 2) {
            Vector2 apex = RingSlotPos(context, t, 0, RingSlotCount(context));
            if (!VaultUtils.isClient) {
                CultistBossAI.BlinkTo(context, apex);
            }
            else {
                CultistRenderHelper.BlinkOut(npc.Center, context.Element);
                CultistRenderHelper.BlinkIn(apex, context.Element);
            }
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Item123 with { Volume = 1f, Pitch = -0.45f }, context.RitualCenter);
                SoundEngine.PlaySound(SoundID.Zombie104 with { Volume = 1.1f, Pitch = 0.15f }, npc.Center);
            }
        }

        HoldRingPosition(context, npc, t);
        FaceSeal(context, npc);
        context.CastPose = CultistPose.Scream;
        context.CastGlow = MathHelper.Clamp(t / 30f, 0f, 1f);

        if (!VaultUtils.isServer) {
            float p = t / (float)SealCloseEnd;
            int interval = (int)MathHelper.Lerp(14f, 7f, p);
            if (p < 0.72f && t % Math.Max(interval, 5) == 0) {
                CultistRenderHelper.ChantVoice(context.RitualCenter, 0.8f, MathHelper.Lerp(-0.2f, 0.4f, p));
            }
            if (t == SealCloseEnd / 2) {
                SoundEngine.PlaySound(SoundID.Item119 with { Volume = 0.9f, Pitch = -0.3f }, context.RitualCenter);
            }
        }
    }

    private void UpdatePerformance(CultistStateContext context, NPC npc, int t) {
        HoldRingPosition(context, npc, t);
        FaceSeal(context, npc);

        if (t == SealCloseEnd + 1) {
            CultistScreenFX.PushFlash(0.5f, 14);
            CultistScreenFX.Punch(context.RitualCenter, 9f, 14, "CultistSacrificeSnap");
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Shatter with { Volume = 1f, Pitch = -0.2f }, context.RitualCenter);
                SoundEngine.PlaySound(SoundID.Zombie105 with { Volume = 1.1f, Pitch = -0.3f }, npc.Center);
            }
            if (!VaultUtils.isClient) {
                ArrangeCloneRing(context, t);
            }
        }

        if (t < LiftEnd) {
            context.CastPose = CultistPose.CastUp;
            context.CastGlow = 0.8f;
        }
        else if (t < FinaleChargeStart) {
            bool beat1Windup = t >= Beat1Hit - 26 && t <= Beat1Hit;
            bool beat2Windup = t >= Beat2Hit - 26 && t <= Beat2Hit;
            context.CastPose = beat1Windup || beat2Windup ? CultistPose.CastForward : CultistPose.CastUp;
            context.CastGlow = beat1Windup || beat2Windup ? 1f : 0.6f;
        }
        else if (t < FinaleHit) {
            context.CastPose = CultistPose.Scream;
            context.CastGlow = MathHelper.Clamp((t - FinaleChargeStart) / (float)(FinaleHit - FinaleChargeStart), 0f, 1f);
        }
        else {
            context.CastPose = CultistPose.Stand;
            context.CastGlow = Math.Max(1f - (t - FinaleHit) * 0.03f, 0f);
        }

        if (t == Beat1Hit || t == Beat2Hit) {
            CultistScreenFX.PushFlash(0.25f, 10);
            CultistScreenFX.Punch(SealCenter(context, t), 6f, 10, "CultistSacrificeBeat");
        }
        if (t == FinaleHit) {
            CultistScreenFX.PushFlash(0.9f, 26);
            CultistScreenFX.Punch(SealCenter(context, t), 12f, 20, "CultistSacrificeFinale");
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Roar with { Volume = 1.1f, Pitch = -0.35f }, SealCenter(context, t));
                SoundEngine.PlaySound(SoundID.Item122 with { Volume = 1f, Pitch = -0.4f }, SealCenter(context, t));
            }
        }
    }

    private static void HoldRingPosition(CultistStateContext context, NPC npc, int t) {
        Vector2 goal = RingSlotPos(context, t, 0, RingSlotCount(context));
        Vector2 desired = (goal - npc.Center) * 0.1f;
        if (desired.Length() > 16f) {
            desired = desired.SafeNormalize(Vector2.Zero) * 16f;
        }
        npc.velocity = Vector2.Lerp(npc.velocity, desired, 0.16f);
        npc.rotation = npc.velocity.X * 0.012f;
    }

    private static void FaceSeal(CultistStateContext context, NPC npc) {
        int sign = Math.Sign(context.RitualCenter.X - npc.Center.X);
        if (sign != 0) {
            npc.direction = npc.spriteDirection = sign;
        }
    }

    private static void ArrangeCloneRing(CultistStateContext context, int t) {
        context.RefreshClones();
        int slotCount = RingSlotCount(context);
        for (int i = 0; i < context.Clones.Count; i++) {
            NPC clone = context.Clones[i];
            if (!clone.Alives()) {
                continue;
            }
            clone.Center = RingSlotPos(context, t, i + 1, slotCount);
            clone.velocity = Vector2.Zero;
            clone.ai[0] = i;
            clone.netUpdate = true;
        }
    }

    public override void OnExit(CultistStateContext context) {
        base.OnExit(context);
        NPC npc = context.Npc;
        npc.dontTakeDamage = false;
        npc.alpha = 0;
        if (!VaultUtils.isClient) {
            context.GrabCooldown = context.GrabResult == 1 ? CooldownTicks : WhiffCooldownTicks;
            if (context.GrabTargetIndex >= 0 && context.GrabTargetIndex < Main.maxPlayers) {
                context.BrandTimers[context.GrabTargetIndex] = 0;
            }
            context.GrabTargetIndex = -1;
            context.GrabResult = 0;
            npc.netUpdate = true;
        }
    }
}
