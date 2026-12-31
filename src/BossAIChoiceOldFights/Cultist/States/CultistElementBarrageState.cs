// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/States/CultistElementBarrageState.cs at commit b1e67bdfad.

using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.States;

/// <summary>An attack of the current element. Fire: three waves of curved fire. Ice: a ring of lances around the target, then cold mist. Thunder: a wall of linked balls of lightning.</summary>
/// <remarks>npc.ai[3]: a random number for the places</remarks>
[VaultState((int)CultistStateIndex.ElementBarrage, typeof(CultistStateContext))]
internal class CultistElementBarrageState : CultistStateBase
{
    public override string StateName => "ElementBarrage";
    public override CultistStateIndex StateIndex => CultistStateIndex.ElementBarrage;

    public override void OnEnter(CultistStateContext context) {
        base.OnEnter(context);
        if (!VaultUtils.isClient) {
            context.Npc.ai[3] = Main.rand.Next(1000);
            context.Npc.netUpdate = true;
        }
    }

    private int Duration(CultistStateContext ctx) => ctx.Element switch {
        CultistElement.Fire => 178,
        CultistElement.Ice => 196,
        _ => 208,
    };

    public override ICultistState OnUpdate(CultistStateContext context) {
        NPC npc = context.Npc;
        Player player = context.Target;
        Timer++;

        FaceTarget(context);
        context.ElementAura = 1f;

        int side = (int)npc.ai[3] % 2 == 0 ? 1 : -1;
        if (player.Alives()) {
            float drift = (float)Math.Sin(Timer * 0.02f) * 90f;
            SetHover(context, player.Center + new Vector2(side * (430f + drift), -270f));
        }

        switch (context.Element) {
            case CultistElement.Fire:
                UpdateFire(context, npc, player);
                break;
            case CultistElement.Ice:
                UpdateIce(context, npc, player);
                break;
            default:
                UpdateThunder(context, npc, player);
                break;
        }

        if (Timer >= Duration(context)) {
            return new CultistWeaveState();
        }
        return null;
    }

    private void UpdateFire(CultistStateContext context, NPC npc, Player player) {
        int[] waves = [30, 80, 130];
        foreach (int wave in waves) {
            if (Timer >= wave - 20 && Timer < wave) {
                context.CastPose = CultistPose.CastForward;
                context.CastGlow = (Timer - (wave - 20)) / 20f;
            }
            if ((int)Timer == wave) {
                context.CastPose = CultistPose.CastForward;
                context.CastGlow = 1f;
                Vector2 hand = HandPos(npc);
                Vector2 aim = AimWithLead(npc, player, 18f);
                if (!VaultUtils.isServer) {
                    CultistRenderHelper.CastBurst(hand, aim, CultistElement.Fire, 1.3f);
                    SoundEngine.PlaySound(SoundID.Item73 with { Volume = 0.85f, Pitch = -0.1f, MaxInstances = 4 }, hand);
                }
                if (!VaultUtils.isClient && player.Alives()) {
                    int count = context.IsDeathMode ? 7 : 5;
                    int damage = ProjDamage(npc, 38f, 27f);
                    for (int i = 0; i < count; i++) {
                        float spread = MathHelper.Lerp(-0.45f, 0.45f, count <= 1 ? 0.5f : i / (float)(count - 1));
                        Vector2 vel = aim.RotatedBy(spread) * 6.2f;
                        float cinder = i == count / 2 ? 1f : 0f;
                        Projectile.NewProjectile(npc.GetSource_FromAI(), hand, vel,
                            ModContent.ProjectileType<CultistFireBolt>(), damage, 0f, Main.myPlayer, 45f, cinder);
                    }
                }
            }
        }
    }

    private void UpdateIce(CultistStateContext context, NPC npc, Player player) {
        if (Timer >= 10 && Timer <= 60) {
            context.CastPose = CultistPose.CastUp;
            context.CastGlow = MathHelper.Clamp((Timer - 10) / 30f, 0f, 1f);
        }

        if ((int)Timer == 20 && !VaultUtils.isClient && player.Alives()) {
            int count = context.IsDeathMode ? 12 : 10;
            int damage = ProjDamage(npc, 40f, 28f);
            float baseAngle = npc.ai[3] * 0.37f;
            for (int i = 0; i < count; i++) {
                float angle = baseAngle + MathHelper.TwoPi * i / count;
                Vector2 pos = player.Center + angle.ToRotationVector2() * 430f;
                Vector2 aim = (player.Center - pos).SafeNormalize(Vector2.UnitY);
                float telegraph = 55f + (i % 5) * 8f;
                Projectile.NewProjectile(npc.GetSource_FromAI(), pos, aim,
                    ModContent.ProjectileType<CultistIceLance>(), damage, 0f, Main.myPlayer, telegraph, 19f);
            }
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Item120 with { Volume = 0.7f, Pitch = 0.4f }, player.Center);
            }
        }

        if ((int)Timer == 92 && !VaultUtils.isClient && player.Alives()) {
            for (int s = -1; s <= 1; s += 2) {
                Vector2 pos = player.Center + new Vector2(s * 560f, -120f);
                Vector2 vel = new(-s * 1.6f, 0.2f);
                Projectile.NewProjectile(npc.GetSource_FromAI(), pos, vel,
                    ModContent.ProjectileType<CultistFrostMistZone>(), 0, 0f, Main.myPlayer);
            }
        }
    }

    private void UpdateThunder(CultistStateContext context, NPC npc, Player player) {
        if (Timer >= 8 && Timer <= 70) {
            context.CastPose = CultistPose.CastUp;
            context.CastGlow = MathHelper.Clamp((Timer - 8) / 30f, 0f, 1f);
            if (!VaultUtils.isServer && Main.rand.NextBool(3)) {
                CultistRenderHelper.SpawnElementMote(HandPos(npc), Main.rand.NextVector2Circular(2f, 2f),
                    CultistElement.Thunder, 0.8f, 14);
            }
        }

        if ((int)Timer == 22 && !VaultUtils.isClient && player.Alives()) {
            int damage = ProjDamage(npc, 42f, 29f);
            float toBoss = (npc.Center - player.Center).ToRotation();
            int[] ids = new int[5];
            for (int i = 0; i < 5; i++) {
                float angle = toBoss + MathHelper.Pi + MathHelper.Lerp(-1.3f, 1.3f, i / 4f);
                Vector2 pos = player.Center + angle.ToRotationVector2() * 430f;
                int proj = Projectile.NewProjectile(npc.GetSource_FromAI(), pos, Vector2.Zero,
                    ModContent.ProjectileType<CultistLightningOrb>(), damage, 0f, Main.myPlayer,
                    56f + i * 6f, 0f, 150f);
                ids[i] = Main.projectile[proj].identity;
            }
            LinkOrbs(ids[0], ids[1]);
            LinkOrbs(ids[1], ids[2]);
            LinkOrbs(ids[3], ids[4]);
            if (context.IsDeathMode) {
                LinkOrbs(ids[2], ids[3]);
            }
        }

        if ((int)Timer == 128 && !VaultUtils.isClient && player.Alives()) {
            int damage = ProjDamage(npc, 42f, 29f);
            for (int s = -1; s <= 1; s += 2) {
                Vector2 pos = player.Center + new Vector2(s * 340f, -190f);
                Projectile.NewProjectile(npc.GetSource_FromAI(), pos, Vector2.Zero,
                    ModContent.ProjectileType<CultistLightningOrb>(), damage, 0f, Main.myPlayer,
                    46f, 0f, 96f);
            }
        }
    }

    internal static void LinkOrbs(int identityA, int identityB) {
        Projectile a = null, b = null;
        foreach (var p in Main.ActiveProjectiles) {
            if (p.type != ModContent.ProjectileType<CultistLightningOrb>()) {
                continue;
            }
            if (p.identity == identityA) {
                a = p;
            }
            else if (p.identity == identityB) {
                b = p;
            }
        }
        if (a != null && b != null) {
            a.ai[1] = identityB + 1;
            b.ai[1] = identityA + 1;
            a.netUpdate = true;
            b.netUpdate = true;
        }
    }
}
