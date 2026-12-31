// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Projectiles/CultistSacrificeBrand.cs at commit b1e67bdfad.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.Projectiles;

/// <summary>The brand on a player who has hit a clone. If they do it again while they have it, he catches them.</summary>
/// <remarks>ai[0]: the player, [1]: his place in Main.npc</remarks>
internal class CultistSacrificeBrand : ModProjectile
{
    public override string Texture => CultistAssets.NoPicture;

    private static readonly Color BrandRed = new(255, 70, 60);
    private static readonly Color BrandGold = new(255, 170, 90);

    private Player Target {
        get {
            int idx = (int)Projectile.ai[0];
            if (idx < 0 || idx >= Main.maxPlayers) {
                return null;
            }
            Player player = Main.player[idx];
            return player.Alives() ? player : null;
        }
    }

    private NPC Boss {
        get {
            int idx = (int)Projectile.ai[1];
            if (idx < 0 || idx >= Main.maxNPCs) {
                return null;
            }
            NPC boss = Main.npc[idx];
            return boss.active && boss.type == NPCID.CultistBoss ? boss : null;
        }
    }

    public override void SetDefaults() {
        Projectile.width = Projectile.height = 40;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = CultistSacrificeGrabState.BrandDuration;
        Projectile.netImportant = true;
    }

    public override void AI() {
        Player target = Target;
        NPC boss = Boss;
        if (target == null || boss == null) {
            Projectile.Kill();
            return;
        }

        if (!VaultUtils.isClient && boss.TryGetOverride(out CultistBossAI bossOverride)
            && bossOverride.Context != null
            && bossOverride.Context.BrandTimers[(int)Projectile.ai[0]] <= 0) {
            Projectile.Kill();
            return;
        }

        Projectile.Center = target.Center;
        Projectile.velocity = Vector2.Zero;

        if (VaultUtils.isServer) {
            return;
        }

        if (Projectile.localAI[0] == 0f) {
            Projectile.localAI[0] = 1f;
            SoundEngine.PlaySound(SoundID.Item104 with { Volume = 0.85f, Pitch = -0.4f }, target.Center);
            SoundEngine.PlaySound(SoundID.Zombie89 with { Volume = 0.8f, Pitch = 0.3f, MaxInstances = 3 }, target.Center);
            for (int i = 0; i < 10; i++) {
                float angle = MathHelper.TwoPi * i / 10f;
                PRTLoader.NewParticle<PRT_CultistRune>(target.Center + angle.ToRotationVector2() * 60f,
                    Vector2.Zero, BrandRed, 1.1f)?.Configure(target.Center, 0.16f, 22);
            }
        }

        if (Main.rand.NextBool(5)) {
            float angle = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 pos = target.Center + angle.ToRotationVector2() * Main.rand.NextFloat(34f, 46f);
            PRTLoader.NewParticle<PRT_CultistEmber>(pos, -Vector2.UnitY * Main.rand.NextFloat(0.4f, 1.1f),
                BrandRed, Main.rand.NextFloat(0.5f, 0.8f))?.Configure(Main.rand.Next(12, 20));
        }

        Lighting.AddLight(target.Center, BrandRed.ToVector3() * 0.5f);
    }

    public override bool PreDraw(ref Color lightColor) {
        Player target = Target;
        if (target == null) {
            return false;
        }

        SpriteBatch sb = Main.spriteBatch;
        float pulseSpeed = Projectile.timeLeft < 180 ? 16f : 7f;
        float pulse = 0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * pulseSpeed);

        CultistRenderHelper.BeginAdditive(sb);
        Texture2D ring = CultistAssets.DiffusionCircle.Value;
        Texture2D glow = CultistAssets.SoftGlow.Value;
        Vector2 feet = target.Bottom + new Vector2(0f, 8f) - Main.screenPosition;
        Vector2 head = target.Top + new Vector2(0f, -22f) - Main.screenPosition;
        float ringHalf = ring.Width * 0.5f;

        sb.Draw(ring, feet, null, BrandRed * (0.4f + 0.25f * pulse), Main.GlobalTimeWrappedHourly * 2.6f,
            ring.Size() / 2f, 44f / ringHalf, SpriteEffects.None, 0f);
        sb.Draw(ring, feet, null, BrandGold * (0.28f + 0.18f * pulse), -Main.GlobalTimeWrappedHourly * 1.9f,
            ring.Size() / 2f, 58f / ringHalf, SpriteEffects.None, 0f);

        sb.Draw(glow, head, null, BrandRed * (0.55f + 0.35f * pulse), 0f, glow.Size() / 2f, 0.3f, SpriteEffects.None, 0f);
        sb.Draw(glow, head, null, BrandGold * (0.35f * pulse), 0f, glow.Size() / 2f, 0.16f, SpriteEffects.None, 0f);
        CultistRenderHelper.EndAdditive(sb);
        return false;
    }
}
