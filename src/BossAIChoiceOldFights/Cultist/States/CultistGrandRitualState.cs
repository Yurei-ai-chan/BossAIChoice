// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/States/CultistGrandRitualState.cs at commit b1e67bdfad.

using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.States;

/// <summary>He and his clones circle around a ritual. Whoever hits him enough stops it, and he staggers for a long time. Hitting a clone makes it faster. If it is completed, the Phantasm Dragon comes, or an Ancient Vision.</summary>
[VaultState((int)CultistStateIndex.GrandRitual, typeof(CultistStateContext))]
internal class CultistGrandRitualState : CultistStateBase
{
    public override string StateName => "GrandRitual";
    public override CultistStateIndex StateIndex => CultistStateIndex.GrandRitual;

    internal const float RingRadius = 300f;
    // A clone that was hit is worth so many updates.
    private const float PunishJumpFrames = 60f;
    private const int SetupTime = 40;
    private const int CompleteHold = 46;

    private int ritualCircleIndex = -1;
    private bool completed;

    private int ChannelTime(CultistStateContext ctx) => ctx.IsDeathMode ? 380 : 480;

    public override void OnEnter(CultistStateContext context) {
        base.OnEnter(context);
        completed = false;
        ritualCircleIndex = -1;
        context.TrueBodyHurtAccum = 0;
        context.LifeSnapshot = context.Npc.life;
        context.RitualProgress = 0f;
        context.RitualPunishRequests = 0;

        if (!VaultUtils.isClient) {
            CultistBossAI.EnsureClones(context, context.DesiredCloneCount);
            Player player = context.Target;
            Vector2 center = player.Alives()
                ? player.Center + new Vector2(0f, -140f)
                : context.Npc.Center;
            context.RitualCenter = center;

            context.RefreshClones();
            for (int i = 0; i < context.Clones.Count; i++) {
                context.Clones[i].ai[0] = i;
                context.Clones[i].netUpdate = true;
            }

            CultistBossAI.BlinkTo(context, BossPlace(context));

            ritualCircleIndex = Projectile.NewProjectile(context.Npc.GetSource_FromAI(),
                center, Vector2.Zero, ModContent.ProjectileType<CultistRitualCircle>(),
                0, 0f, Main.myPlayer, context.Npc.whoAmI, 0f);
            context.Npc.netUpdate = true;
        }
    }

    /// <param name="slot">0 is his own.</param>
    internal static Vector2 RingOffset(int slot, int slotCount, float clock) {
        float angle = MathHelper.TwoPi * slot / slotCount + clock * 0.006f - MathHelper.PiOver2;
        return angle.ToRotationVector2() * RingRadius;
    }

    private static Vector2 BossPlace(CultistStateContext context) => context.RitualCenter + RingOffset(0, 1, context.FightClock);

    public override ICultistState OnUpdate(CultistStateContext context) {
        NPC npc = context.Npc;
        Timer++;

        context.SkipDefaultHover = true;
        context.CastPose = CultistPose.CastUp;
        context.CastGlow = MathHelper.Clamp(Timer / 60f, 0f, 1f);
        context.ElementAura = 1f;
        CultistScreenFX.DeclareVeil(context.RitualCenter, 0.42f, context.Element);

        Vector2 slot = BossPlace(context);
        npc.velocity = (slot - npc.Center) * 0.08f;
        if (npc.velocity.Length() > 14f) {
            npc.velocity = npc.velocity.SafeNormalize(Vector2.Zero) * 14f;
        }
        int faceSign = Math.Sign(context.RitualCenter.X - npc.Center.X);
        if (faceSign != 0) {
            npc.direction = npc.spriteDirection = faceSign;
        }

        if ((int)Timer == 6 && !VaultUtils.isServer) {
            SoundEngine.PlaySound(SoundID.Zombie104 with { Volume = 1f, Pitch = -0.2f }, npc.Center);
        }

        if (Timer <= SetupTime) {
            return null;
        }

        if (context.RitualProgress >= 0.995f) {
            context.CastPose = CultistPose.Scream;
        }

        if (completed) {
            if (Timer >= Counter + CompleteHold) {
                if (!VaultUtils.isClient) {
                    CultistBossAI.DismissClones(context);
                    KillCircle(gracefully: true);
                    return new CultistWeaveState();
                }
            }
            return null;
        }

        if (!VaultUtils.isClient) {
            float step = 1f / ChannelTime(context);
            context.RitualProgress += step;

            while (context.RitualPunishRequests > 0) {
                context.RitualPunishRequests--;
                context.RitualProgress += PunishJumpFrames * step;
            }

            int hurt = context.LifeSnapshot - npc.life;
            context.LifeSnapshot = npc.life;
            if (hurt > 0) {
                context.TrueBodyHurtAccum += hurt;
            }
            if (CultistNumbers.IsRitualStopped(context.TrueBodyHurtAccum, npc.lifeMax)) {
                Collapse(context);
                return new CultistWeaveState();
            }

            if (context.RitualProgress >= 1f) {
                context.RitualProgress = 1f;
                Complete(context);
            }
        }

        if (Timer > SetupTime + ChannelTime(context) + PunishJumpFrames * 6f + 120f && !VaultUtils.isClient) {
            CultistBossAI.DismissClones(context);
            KillCircle(gracefully: true);
            return new CultistWeaveState();
        }
        return null;
    }

    private void Complete(CultistStateContext context) {
        completed = true;
        Counter = (int)Timer;
        NPC npc = context.Npc;
        Vector2 center = context.RitualCenter;

        if (!NPC.AnyNPCs(NPCID.CultistDragonHead)) {
            Call(npc, center, NPCID.CultistDragonHead);
            if (context.IsPhase2 || context.IsDeathMode) {
                Call(npc, center - new Vector2(0f, 60f), NPCID.AncientCultistSquidhead);
            }
        }
        else {
            Call(npc, center, NPCID.AncientCultistSquidhead);
        }
    }

    private static void Call(NPC npc, Vector2 place, int type) {
        int index = NPC.NewNPC(npc.GetSource_FromAI(), (int)place.X, (int)place.Y, type);
        if (index < Main.maxNPCs) {
            Main.npc[index].netUpdate = true;
        }
    }

    private void Collapse(CultistStateContext context) {
        NPC npc = context.Npc;
        context.StaggerTimer = 130;
        npc.ai[1] = 2f;
        npc.netUpdate = true;
        CultistBossAI.DismissClones(context);
        KillCircle(gracefully: false);
        context.RitualProgress = 0f;

        if (!VaultUtils.isServer) {
            CultistScreenFX.PushFlash(0.5f, 20);
            SoundEngine.PlaySound(SoundID.NPCDeath59 with { Volume = 0.9f, Pitch = 0.2f }, npc.Center);
        }
    }

    private void KillCircle(bool gracefully) {
        if (ritualCircleIndex < 0 || ritualCircleIndex >= Main.maxProjectiles) {
            return;
        }
        Projectile circle = Main.projectile[ritualCircleIndex];
        if (!circle.active || circle.type != ModContent.ProjectileType<CultistRitualCircle>()) {
            return;
        }
        if (gracefully) {
            circle.timeLeft = Math.Min(circle.timeLeft, CultistRitualCircle.EndFadeTime);
            circle.netUpdate = true;
        }
        else {
            circle.ai[1] = 1f;
            circle.netUpdate = true;
        }
    }

    public override void OnExit(CultistStateContext context) {
        base.OnExit(context);
        if (!VaultUtils.isClient) {
            context.RitualProgress = 0f;
            KillCircle(gracefully: false);
        }
    }
}
