// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/States/CultistMirrorBlinkState.cs at commit b1e67bdfad.

using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.States;

/// <summary>He and his clones appear in a ring around the target, again and again, and all of them cast. Whoever hits him enough sees through it, and he staggers. Whoever hits a clone gets its answer.</summary>
/// <remarks>npc.ai[3]: how far the ring is turned</remarks>
[VaultState((int)CultistStateIndex.MirrorBlink, typeof(CultistStateContext))]
internal class CultistMirrorBlinkState : CultistStateBase
{
    public override string StateName => "MirrorBlink";
    public override CultistStateIndex StateIndex => CultistStateIndex.MirrorBlink;

    private const int BeatLength = 66;
    private const int MaterializeEnd = 14;
    private const int TrueCastMoment = 26;
    private const int CloneCastMoment = TrueCastMoment + CultistCloneAI.MirrorLag;
    private const float RingRadius = 460f;

    private int BeatCount(CultistStateContext ctx) => ctx.IsPhase2 ? 5 : 4;

    private int currentBeat = -1;

    public override void OnEnter(CultistStateContext context) {
        base.OnEnter(context);
        currentBeat = -1;
        context.TrueBodyHurtAccum = 0;
        context.LifeSnapshot = context.Npc.life;
        if (!VaultUtils.isClient) {
            CultistBossAI.EnsureClones(context, context.DesiredCloneCount);
            context.Npc.ai[3] = Main.rand.Next(360);
            context.Npc.netUpdate = true;
        }
    }

    public override ICultistState OnUpdate(CultistStateContext context) {
        NPC npc = context.Npc;
        Player player = context.Target;
        Timer++;

        context.SkipDefaultHover = true;
        context.ElementAura = 0.7f;
        FaceTarget(context);

        int beat = (int)Timer / BeatLength;
        int t = (int)Timer % BeatLength;

        if (beat != currentBeat && beat < BeatCount(context)) {
            currentBeat = beat;
            Shuffle(context, player);
        }

        npc.alpha = t < MaterializeEnd ? (int)MathHelper.Lerp(255f, 0f, t / (float)MaterializeEnd) : 0;

        npc.velocity = new Vector2(0f, (float)Math.Sin(context.FightClock * 0.05f + npc.whoAmI) * 0.6f);

        if (t >= TrueCastMoment - 8 && t <= TrueCastMoment + 12) {
            context.CastPose = CultistPose.CastForward;
            context.CastGlow = 1f - Math.Abs(t - TrueCastMoment) / 12f;
        }

        if (t == TrueCastMoment) {
            Vector2 hand = HandPos(npc);
            Vector2 aim = player.Alives() ? AimWithLead(npc, player, 14f) : new Vector2(npc.direction, 0f);
            if (!VaultUtils.isServer) {
                CultistRenderHelper.CastBurst(hand, aim, context.Element, 1.2f);
                SoundEngine.PlaySound(SoundID.Item72 with { Volume = 0.7f, Pitch = 0.1f, MaxInstances = 4 }, hand);
            }
            if (!VaultUtils.isClient && player.Alives()) {
                FireVolley(context, npc.GetSource_FromAI(), hand, aim, true);
            }
        }

        if (t == CloneCastMoment && player.Alives()) {
            context.RefreshClones();
            foreach (var clone in context.Clones) {
                if (!clone.Alives()) {
                    continue;
                }
                Vector2 hand = clone.Center + new Vector2(clone.direction * 30f, 12f);
                Vector2 aim = (player.Center + player.velocity * 14f - clone.Center).SafeNormalize(Vector2.UnitY);
                if (!VaultUtils.isServer) {
                    CultistRenderHelper.CastBurst(hand, aim, context.Element, 0.9f);
                }
                if (!VaultUtils.isClient) {
                    FireVolley(context, clone.GetSource_FromAI(), hand, aim, false);
                }
            }
        }

        if (!VaultUtils.isClient) {
            int hurt = context.LifeSnapshot - npc.life;
            context.LifeSnapshot = npc.life;
            if (hurt > 0) {
                context.TrueBodyHurtAccum += hurt;
            }
            if (CultistNumbers.IsSeenThrough(context.TrueBodyHurtAccum, npc.lifeMax)) {
                context.StaggerTimer = 100;
                npc.ai[1] = 1f;
                npc.netUpdate = true;
                if (!VaultUtils.isServer) {
                    PlayRevealFx(context);
                }
                CultistBossAI.DismissClones(context);
                return new CultistWeaveState();
            }
        }

        if (Timer >= BeatCount(context) * BeatLength) {
            if (!VaultUtils.isClient) {
                CultistBossAI.DismissClones(context);
                return new CultistWeaveState();
            }
        }
        return null;
    }

    internal static void PlayRevealFx(CultistStateContext context) {
        if (VaultUtils.isServer) {
            return;
        }
        Vector2 pos = context.Npc.Center;
        CultistScreenFX.PushFlash(0.45f, 16);
        SoundEngine.PlaySound(SoundID.Shatter with { Volume = 0.9f, Pitch = 0.2f }, pos);
        SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.9f, Pitch = 0.55f }, pos);
        Color gold = new(255, 235, 160);
        for (int i = 0; i < 14; i++) {
            float angle = MathHelper.TwoPi * i / 14f;
            Vector2 away = pos + angle.ToRotationVector2() * 260f;
            PRTLoader.NewParticle<PRT_CultistRune>(pos + angle.ToRotationVector2() * 20f,
                angle.ToRotationVector2() * 7f, gold, Main.rand.NextFloat(0.9f, 1.5f))
                ?.Configure(away, 0.02f, 26);
        }
        for (int i = 0; i < 10; i++) {
            PRTLoader.NewParticle<PRT_CultistShard>(pos + Main.rand.NextVector2Circular(30f, 44f),
                Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f, 11f), gold,
                Main.rand.NextFloat(0.7f, 1.3f))?.Configure(Main.rand.Next(22, 38));
        }
        PRTLoader.NewParticle<PRT_StarPulseRing>(pos, Vector2.Zero, gold, 0.1f)?.Configure(0.1f, 1.2f, 18);
    }

    private void Shuffle(CultistStateContext context, Player player) {
        NPC npc = context.Npc;

        context.RefreshClones();
        CultistRenderHelper.BlinkOut(npc.Center, context.Element);
        foreach (var clone in context.Clones) {
            if (clone.Alives()) {
                CultistRenderHelper.BlinkOut(clone.Center, context.Element);
            }
        }

        if (VaultUtils.isClient || !player.Alives()) {
            return;
        }

        int slotCount = context.Clones.Count + 1;
        Vector2 ringCenter = player.Center + player.velocity * 10f;

        float baseAngle = MathHelper.ToRadians(npc.ai[3]) + currentBeat * 0.7f;
        // Only the server knows this place. A client gets the places of all of them in the same way.
        int bossSlot = Main.rand.Next(slotCount);

        for (int i = 0; i < slotCount; i++) {
            float angle = baseAngle + MathHelper.TwoPi * i / slotCount;
            Vector2 pos = ringCenter + angle.ToRotationVector2() * RingRadius;
            if (i == bossSlot) {
                npc.Center = pos;
                npc.velocity = Vector2.Zero;
                npc.netUpdate = true;
            }
            else {
                int cloneIdx = i > bossSlot ? i - 1 : i;
                if (cloneIdx < context.Clones.Count) {
                    NPC clone = context.Clones[cloneIdx];
                    clone.Center = pos;
                    clone.velocity = Vector2.Zero;
                    clone.ai[0] = cloneIdx;
                    clone.netUpdate = true;
                }
            }
        }

        if (!VaultUtils.isServer) {
            SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.8f, Pitch = 0.4f }, ringCenter);
        }
    }

    private void FireVolley(CultistStateContext context, Terraria.DataStructures.IEntitySource source,
        Vector2 hand, Vector2 aim, bool trueBody) {
        NPC npc = context.Npc;
        int count = trueBody ? 3 : 2;
        float speedMul = trueBody ? 1f : 0.85f;
        int damage = ProjDamage(npc, trueBody ? 36f : 30f, trueBody ? 26f : 21f);

        for (int i = 0; i < count; i++) {
            float spread = MathHelper.Lerp(-0.22f, 0.22f, count <= 1 ? 0.5f : i / (float)(count - 1));
            Vector2 dir = aim.RotatedBy(spread);
            switch (context.Element) {
                case CultistElement.Fire:
                    Projectile.NewProjectile(source, hand, dir * 6f * speedMul,
                        ModContent.ProjectileType<CultistFireBolt>(), damage, 0f, Main.myPlayer, 25f, 0f);
                    break;
                case CultistElement.Ice:
                    Projectile.NewProjectile(source, hand + dir * 30f, dir,
                        ModContent.ProjectileType<CultistIceLance>(), damage, 0f, Main.myPlayer, 20f, 17f * speedMul);
                    break;
                default:
                    Projectile.NewProjectile(source, hand, dir * 7.2f * speedMul,
                        ModContent.ProjectileType<CultistArcSpark>(), damage, 0f, Main.myPlayer,
                        (float)CultistElement.Thunder, 0f);
                    break;
            }
        }
    }

    public override void OnExit(CultistStateContext context) {
        base.OnExit(context);
        context.Npc.alpha = 0;
    }
}
