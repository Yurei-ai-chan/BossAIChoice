// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/CultistCloneAI.cs at commit b1e67bdfad.

using InnoVault.GameSystem;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist;

/// <summary>
/// A clone. It does what he does, but five updates later, and only while the players have to guess can it be hit. Then it answers.
/// </summary>
/// <remarks>npc.ai[0]: its place, [1]: a random number, [2]: above 0 the time until it strikes back, below 0 the time until it can again, [3]: his place in Main.npc.</remarks>
internal class CultistCloneAI : NPCOverride
{
    public override int TargetID => NPCID.CultistBossClone;

    /// <summary>So many updates later than he does. This is one of the two ways to tell him from them.</summary>
    internal const int MirrorLag = 5;
    internal const int PunishTelegraph = 36;
    internal const int PunishCooldown = 45;

    // His last poses, as a ring
    private readonly int[] poseBuffer = new int[MirrorLag + 1];
    private int poseBufferHead;
    private int frameCounter;

    // In the last update, or 0 before the first one
    private int lastLife;

    public override bool CanOverride() => OverhaulCultist.IsCultistOurs;

    /// <summary>Whether the players have to find him among his clones in this state.</summary>
    internal static bool CanBeHitIn(CultistStateIndex state) => state is CultistStateIndex.MirrorBlink or CultistStateIndex.GrandRitual;

    private NPC GetBoss() {
        int bossIdx = (int)npc.ai[3];
        if (bossIdx < 0 || bossIdx >= Main.maxNPCs) {
            return null;
        }
        NPC boss = Main.npc[bossIdx];
        return boss.active && boss.type == NPCID.CultistBoss ? boss : null;
    }

    private static CultistBossAI GetBossAI(NPC boss) => boss != null && boss.TryGetOverride(out CultistBossAI ai) ? ai : null;

    public override bool AI() {
        CultistBossAI.ShowWhereItIs(npc);
        NPC boss = GetBoss();
        if (boss == null) {
            CultistBossAI.Remove(npc);
            return false;
        }

        CultistBossAI bossAI = GetBossAI(boss);
        CultistStateIndex bossState = (CultistStateIndex)(int)boss.ai[2];
        CultistElement element = bossAI?.Context?.Element ?? CultistElement.Fire;

        poseBuffer[poseBufferHead] = bossAI?.Context?.CastPose ?? CultistPose.Float;
        poseBufferHead = (poseBufferHead + 1) % poseBuffer.Length;

        bool vulnerable = CanBeHitIn(bossState);
        npc.dontTakeDamage = !vulnerable;
        npc.chaseable = vulnerable;
        npc.damage = 0;

        if (bossAI?.Context?.Target != null) {
            int sign = Math.Sign(bossAI.Context.Target.Center.X - npc.Center.X);
            if (sign != 0) {
                npc.direction = npc.spriteDirection = sign;
            }
        }

        UpdateMovement(boss, bossAI, bossState);
        UpdatePunish(boss, bossAI, bossState, element);

        npc.alpha = boss.alpha;

        Lighting.AddLight(npc.Center, CultistPalette.CloneMain(element).ToVector3() * 0.35f);

        if (!VaultUtils.isClient && Main.GameUpdateCount % 10 == 0) {
            npc.netUpdate = true;
        }
        return false;
    }

    private void UpdateMovement(NPC boss, CultistBossAI bossAI, CultistStateIndex bossState) {
        CultistStateContext context = bossAI?.Context;
        float clock = context?.FightClock ?? 0f;
        int slot = (int)npc.ai[0];
        switch (bossState) {
            case CultistStateIndex.MirrorBlink:
                // His state puts it into its place.
                npc.velocity = new Vector2(0f, (float)Math.Sin(clock * 0.05f + npc.ai[1]) * 0.6f);
                break;
            case CultistStateIndex.GrandRitual: {
                Vector2 ritualCenter = context != null && context.RitualCenter != Vector2.Zero ? context.RitualCenter : boss.Center;
                Vector2 goal = ritualCenter + CultistGrandRitualState.RingOffset(slot + 1, GetRingSize(boss), clock);
                SpringTo(goal, 0.09f, 15f);
                break;
            }
            case CultistStateIndex.SacrificeGrab:
                if (context == null || bossAI.StateTimer <= CultistSacrificeGrabState.SealCloseEnd) {
                    npc.velocity *= 0.9f;
                    break;
                }
                SpringTo(CultistSacrificeGrabState.RingSlotPos(context, bossAI.StateTimer, slot + 1, GetRingSize(boss)), 0.1f, 16f);
                break;
            default: {
                // Behind and above him, on both sides
                float side = slot % 2 == 0 ? -1f : 1f;
                float tier = 1f + slot / 2;
                Vector2 offset = new(side * (150f + 60f * tier), -60f - 34f * tier
                    + (float)Math.Sin(clock * 0.035f + npc.ai[1]) * 18f);
                SpringTo(boss.Center + offset, 0.06f, 13f);
                break;
            }
        }
    }

    private void SpringTo(Vector2 goal, float rate, float maxSpeed) {
        Vector2 desired = (goal - npc.Center) * rate;
        if (desired.Length() > maxSpeed) {
            desired = desired.SafeNormalize(Vector2.Zero) * maxSpeed;
        }
        npc.velocity = Vector2.Lerp(npc.velocity, desired, 0.14f);
        npc.rotation = npc.velocity.X * 0.012f;
    }

    /// <summary>He and all his clones</summary>
    private static int GetRingSize(NPC boss) {
        int count = 1;
        foreach (var n in Main.ActiveNPCs) {
            if (n.type == NPCID.CultistBossClone && (int)n.ai[3] == boss.whoAmI) {
                count++;
            }
        }
        return Math.Max(count, 2);
    }

    /// <summary>Who hit it last. Only a server knows this of all players.</summary>
    private int GetAttacker() {
        int idx = npc.lastInteraction;
        return idx >= 0 && idx < Main.maxPlayers && Main.player[idx].Alives() ? idx : -1;
    }

    private void UpdatePunish(NPC boss, CultistBossAI bossAI, CultistStateIndex bossState, CultistElement element) {
        // Everybody sees that it lost life, but only the server decides what follows.
        int hurt = lastLife > 0 ? lastLife - npc.life : 0;
        lastLife = npc.life;
        bool freshHurt = hurt > 0 && npc.localAI[0] <= 0f;

        if (freshHurt && bossState == CultistStateIndex.GrandRitual) {
            npc.localAI[0] = PunishCooldown;
            if (!VaultUtils.isClient && bossAI?.Context != null) {
                bossAI.Context.RitualPunishRequests++;
            }
            if (!VaultUtils.isServer) {
                CultistRenderHelper.ElementImpact(npc.Center, element, 1.4f);
                SoundEngine.PlaySound(SoundID.Zombie89 with { Volume = 0.9f, Pitch = 0.5f, MaxInstances = 3 }, npc.Center);
                SoundEngine.PlaySound(SoundID.NPCDeath13 with { Volume = 0.6f, Pitch = -0.5f, MaxInstances = 3 }, npc.Center);
                // Red runes fly to the ritual, which has become stronger.
                Vector2 ritualCenter = bossAI?.Context?.RitualCenter ?? Vector2.Zero;
                Vector2 sink = ritualCenter != Vector2.Zero ? ritualCenter : boss.Center;
                for (int i = 0; i < 8; i++) {
                    PRTLoader.NewParticle<PRT_CultistRune>(npc.Center + Main.rand.NextVector2Circular(30f, 44f),
                        Main.rand.NextVector2Circular(2f, 2f), new Color(255, 70, 60),
                        Main.rand.NextFloat(0.8f, 1.4f))?.Configure(sink, 0.09f, 40);
                }
            }
        }
        if (npc.localAI[0] > 0f) {
            npc.localAI[0]--;
        }

        if (npc.ai[2] < 0f) {
            npc.ai[2]++;
            return;
        }

        if (!VaultUtils.isClient && freshHurt && npc.ai[2] == 0f && bossState == CultistStateIndex.MirrorBlink) {
            // Whoever is branded and wrong again is caught instead.
            bool grabbed = bossAI != null && CultistSacrificeGrabState.RegisterMirrorMistake(bossAI, GetAttacker());
            if (!grabbed) {
                npc.ai[2] = PunishTelegraph;
                npc.netUpdate = true;
            }
        }

        if (npc.ai[2] > 0f) {
            if (!VaultUtils.isServer && Main.GameUpdateCount % 2 == 0) {
                Vector2 start = npc.Center + Main.rand.NextVector2CircularEdge(90f, 90f);
                PRTLoader.NewParticle<PRT_CultistRune>(start, Vector2.Zero,
                    CultistPalette.ThunderBright, 0.9f)?.Configure(npc.Center, 0.3f, 14);
            }
            if (npc.ai[2] == PunishTelegraph - 1f && !VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.DD2_LightningBugZap with { Volume = 0.8f, Pitch = -0.2f }, npc.Center);
                SoundEngine.PlaySound(SoundID.Zombie90 with { Volume = 0.8f, Pitch = 0.45f, MaxInstances = 3 }, npc.Center);
            }

            npc.ai[2]--;
            if (npc.ai[2] <= 0f) {
                if (!VaultUtils.isServer) {
                    CultistRenderHelper.ElementImpact(npc.Center, CultistElement.Thunder, 1.2f);
                    SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.85f, MaxInstances = 3 }, npc.Center);
                }
                if (!VaultUtils.isClient) {
                    int damage = npc.GetAttackDamage_ForProjectiles(38f, 26f);
                    int count = 10;
                    float baseAngle = npc.ai[1] * 0.37f;
                    for (int i = 0; i < count; i++) {
                        Vector2 vel = (MathHelper.TwoPi * i / count + baseAngle).ToRotationVector2() * 6.2f;
                        Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, vel,
                            ModContent.ProjectileType<CultistArcSpark>(), damage, 0f, Main.myPlayer,
                            (float)CultistElement.Thunder, 1f);
                    }
                    npc.ai[2] = -PunishCooldown;
                    npc.netUpdate = true;
                }
            }
        }
    }

    /// <summary>As in <see cref="CultistBossAI.FindFrame"/>.</summary>
    public override bool FindFrame(int frameHeight) {
        frameCounter = (frameCounter + 1) % CultistPose.Length;
        return true;
    }

    public override bool? Draw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        if (npc.IsABestiaryIconDummy) {
            return true;
        }

        float opacity = 1f - npc.alpha / 255f;
        if (opacity <= 0.01f) {
            return false;
        }

        NPC boss = GetBoss();
        CultistElement element = GetBossAI(boss)?.Context?.Element ?? CultistElement.Fire;

        Main.instance.LoadNPC(npc.type);
        Texture2D texture = TextureAssets.Npc[npc.type].Value;
        Rectangle frameRec = CultistPose.GetFrame(texture, npc.type, poseBuffer[poseBufferHead], frameCounter);
        Vector2 origin = frameRec.Size() / 2f;
        Vector2 drawPos = npc.Center - screenPos;
        SpriteEffects flip = npc.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Color main = CultistPalette.CloneMain(element);

        if (boss != null && CanBeHitIn((CultistStateIndex)(int)boss.ai[2])) {
            float punishT = npc.ai[2] > 0f ? 1f - npc.ai[2] / PunishTelegraph : 0f;
            CultistRenderHelper.DrawSigil(spriteBatch, npc.Bottom + new Vector2(0f, 26f), 64f, element,
                opacity, Main.GameUpdateCount * 0.03f + npc.whoAmI * 0.7f, punishT, 0f, 0.7f * opacity, cloneTint: true);
        }

        Texture2D glow = CultistAssets.SoftGlow.Value;
        spriteBatch.Draw(glow, drawPos, null, main with { A = 0 } * (0.28f * opacity),
            0f, glow.Size() / 2f, 1.5f, SpriteEffects.None, 0f);

        // A ring closes around it until it strikes back.
        if (npc.ai[2] > 0f) {
            float t = 1f - npc.ai[2] / PunishTelegraph;
            Texture2D ring = CultistAssets.DiffusionCircle.Value;
            float ringScale = MathHelper.Lerp(1.7f, 0.4f, t) * 1.1f;
            spriteBatch.Draw(ring, drawPos, null, CultistPalette.ThunderBright with { A = 0 } * (0.55f * t + 0.2f),
                Main.GlobalTimeWrappedHourly * 5f, ring.Size() / 2f, ringScale, SpriteEffects.None, 0f);
        }

        Color body = drawColor.MultiplyRGB(new Color(232, 228, 238));
        spriteBatch.Draw(texture, drawPos, frameRec, body * opacity,
            npc.rotation, origin, npc.scale, flip, 0f);

        return false;
    }

    /// <summary>As in <see cref="CultistBossAI.PostDraw"/>.</summary>
    public override bool PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false;

    /// <summary>The map must not say either which one he is. The game does the same in its own ritual.</summary>
    public override void BossHeadSlot(ref int index) {
        if (GetBoss() is { } boss && CanBeHitIn((CultistStateIndex)(int)boss.ai[2])) {
            index = NPCID.Sets.BossHeadTextures[NPCID.CultistBoss];
        }
    }

    public override bool CheckActive() => false;

    public override bool? CheckDead() {
        if (!VaultUtils.isServer) {
            CultistRenderHelper.CloneBurst(npc.Center, CultistElement.Thunder);
        }
        return true;
    }
}
