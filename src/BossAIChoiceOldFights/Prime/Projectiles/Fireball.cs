// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/Projectiles/Boss/MechanicalEye/Fireball.cs at commit 6e4c39c766.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.Projectiles;

/// <summary>What Spazmatism shoots: slow at first, then faster and faster.</summary>
internal class Fireball : ModProjectile
{
    public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.CursedFlameHostile}";
    public override void SetDefaults() {
        Projectile.width = Projectile.height = 32;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.timeLeft = 800;
        Projectile.extraUpdates = 1;
        Projectile.tileCollide = false;
        Projectile.maxPenetrate = Projectile.penetrate = 1;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    public override void AI() {
        if (Projectile.ai[0] == 0) {
            SoundEngine.PlaySound(SoundID.Item8, Projectile.Center);
            Projectile.velocity /= 2;
        }
        if (Projectile.ai[0] <= 60) {
            Projectile.velocity *= 0.99f;
        }
        if (Projectile.ai[0] > 60 && Projectile.ai[0] < 360) {
            Projectile.velocity *= 1.025f;
        }
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.Pi;
        VaultUtils.ClockFrame(ref Projectile.frame, 5, 3);
        Lighting.AddLight(Projectile.Center, Color.Red.ToVector3());
        if (Math.Abs(Projectile.position.X - Main.LocalPlayer.position.X) <= Main.screenWidth / 2
            || Math.Abs(Projectile.position.Y - Main.LocalPlayer.position.Y) <= Main.screenWidth / 2) {
            PRTLoader.NewParticle<PRT_LavaFire>(
                Projectile.Center + VaultUtils.RandVr(6),
                Projectile.velocity * 0.2f,
                Color.White, Main.rand.NextFloat(0.8f, 1.2f)).SetLifetime(8, 20);
        }

        Projectile.ai[0]++;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) {
        target.AddBuff(BuffID.OnFire3, 60);
    }

    public override bool PreDraw(ref Color lightColor) {
        Texture2D mainValue = OverhaulAssets.Fireball.Value;
        Rectangle rectangle = mainValue.GetRectangle(Projectile.frame, 4);
        Main.EntitySpriteDraw(mainValue, Projectile.Center - Main.screenPosition, rectangle, Color.White
            , Projectile.rotation, rectangle.Size() / 2, Projectile.scale, SpriteEffects.None, 0);
        return false;
    }
}
