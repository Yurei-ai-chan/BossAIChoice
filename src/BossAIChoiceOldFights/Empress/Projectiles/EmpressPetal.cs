// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Projectiles/EmpressPetal.cs at commit 0d48d1651f.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Empress.Projectiles;

/// <summary>Flies in a curve. The newest part of its trail hurts too. ai[0]: curve. ai[1]: colour. ai[2]: how fast it speeds up.</summary>
internal class EmpressPetal : ModProjectile
{
    public override string Texture => EmpressAssets.NoPicture;

    private const int Life = 260;
    private const int TrailLen = 34;
    private const int HazardTrailPoints = 7;

    private ref float Timer => ref Projectile.localAI[0];
    private float CurveRate => Projectile.ai[0];
    private float Hue => Projectile.ai[1];

    public override void SetStaticDefaults() {
        ProjectileID.Sets.TrailCacheLength[Projectile.type] = TrailLen;
        ProjectileID.Sets.TrailingMode[Projectile.type] = 2;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 900;
    }

    public override void SetDefaults() {
        Projectile.width = Projectile.height = 16;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Life;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    public override void AI() {
        Timer++;

        Projectile.velocity = Projectile.velocity.RotatedBy(CurveRate);
        float gain = 1f + Projectile.ai[2] * 0.0016f;
        if (Projectile.velocity.Length() < 9f) {
            Projectile.velocity *= gain;
        }

        Projectile.rotation = Projectile.velocity.ToRotation();
        float fadeIn = MathHelper.Clamp(Timer / 10f, 0f, 1f);
        float fadeOut = MathHelper.Clamp(Projectile.timeLeft / 26f, 0f, 1f);
        Projectile.Opacity = fadeIn * fadeOut;

        Lighting.AddLight(Projectile.Center, Main.hslToRgb(Hue, 1f, 0.55f).ToVector3() * 0.36f * Projectile.Opacity);

        if (!VaultUtils.isServer && Main.rand.NextBool(9)) {
            PRTLoader.NewParticle<PRT_EmpressPetalDust>(Projectile.Center, Main.rand.NextVector2Circular(0.6f, 0.6f),
                Main.hslToRgb(Hue, 0.9f, 0.66f), Main.rand.NextFloat(0.4f, 0.7f))?.Configure(30, Hue);
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
        if (projHitbox.Intersects(targetHitbox)) {
            return true;
        }
        float p = 0f;
        for (int i = 1; i < HazardTrailPoints && i < Projectile.oldPos.Length; i++) {
            if (Projectile.oldPos[i - 1] == Vector2.Zero || Projectile.oldPos[i] == Vector2.Zero) {
                break;
            }
            Vector2 a = Projectile.oldPos[i - 1] + Projectile.Size / 2f;
            Vector2 b = Projectile.oldPos[i] + Projectile.Size / 2f;
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), a, b, 14f, ref p)) {
                return true;
            }
        }
        return false;
    }

    public override bool PreDraw(ref Color lightColor) {
        Texture2D glow = EmpressAssets.SoftGlow.Value;
        Texture2D star = EmpressAssets.StarTexture_White.Value;
        Vector2 half = Projectile.Size / 2f;
        Vector2 glowOrigin = glow.Size() / 2f;
        Vector2 starOrigin = star.Size() / 2f;

        for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
            Vector2 pos = Projectile.oldPos[i] + half;
            if (pos == half) {
                continue;
            }
            float k = 1f - i / (float)Projectile.oldPos.Length;
            bool hazard = i < HazardTrailPoints;
            float alpha = hazard ? 0.55f : 0.16f * k;
            float scale = hazard ? 0.46f : 0.34f * (0.4f + k);
            Color c = Main.hslToRgb((Hue + i * 0.012f) % 1f, 1f, hazard ? 0.62f : 0.5f) with { A = 0 };
            Main.EntitySpriteDraw(glow, pos - Main.screenPosition, null, c * (alpha * Projectile.Opacity),
                0f, glowOrigin, scale, SpriteEffects.None, 0);

            if (hazard && Projectile.oldPos[i - 1] != Vector2.Zero) {
                Vector2 prev = Projectile.oldPos[i - 1] + half;
                Vector2 seg = prev - pos;
                float segLen = seg.Length();
                if (segLen > 0.5f) {
                    Main.EntitySpriteDraw(star, (pos + prev) * 0.5f - Main.screenPosition, null,
                        Color.White with { A = 0 } * (0.5f * Projectile.Opacity), seg.ToRotation(),
                        starOrigin, new Vector2(segLen / star.Width * 1.4f, 0.02f), SpriteEffects.None, 0);
                }
            }
        }

        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        Color prism = Main.hslToRgb(Hue, 1f, 0.66f) with { A = 0 };
        float flutter = (float)Math.Sin(Timer * 0.11f + Projectile.identity * 0.83f);
        float petalWide = 0.055f + 0.035f * Math.Abs(flutter);
        Main.EntitySpriteDraw(glow, drawPos, null, prism * (0.85f * Projectile.Opacity), 0f, glowOrigin, 0.5f, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(star, drawPos, null, prism * Projectile.Opacity, Projectile.rotation + 0.2f * flutter,
            starOrigin, new Vector2(0.105f, petalWide), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(star, drawPos, null, Main.hslToRgb((Hue + 0.06f) % 1f, 1f, 0.6f) with { A = 0 } * (0.5f * Projectile.Opacity),
            Projectile.rotation + 0.2f * flutter - 0.15f, starOrigin, new Vector2(0.085f, petalWide * 0.8f), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(star, drawPos, null, Color.White with { A = 0 } * (0.85f * Projectile.Opacity),
            Projectile.rotation, starOrigin, new Vector2(0.05f, 0.035f), SpriteEffects.None, 0);
        return false;
    }

    public override void OnKill(int timeLeft) {
        if (VaultUtils.isServer) {
            return;
        }
        if (timeLeft > 4 && !Main.rand.NextBool(3)) {
            return;
        }
        for (int i = 0; i < 4; i++) {
            PRTLoader.NewParticle<PRT_EmpressPetalDust>(Projectile.Center, VaultUtils.RandVr(0.8f, 2.4f),
                Main.hslToRgb((Hue + i * 0.05f) % 1f, 0.9f, 0.64f), Main.rand.NextFloat(0.45f, 0.8f))?.Configure(28, Hue);
        }
    }
}
