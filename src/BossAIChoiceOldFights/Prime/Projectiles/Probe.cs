// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/Projectiles/Boss/SkeletronPrime/Probe.cs at commit 6e4c39c766.

using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.Projectiles;

/// <summary>One of the probes that the storm scatters. It slows down, waits, and then aims three rockets.</summary>
internal class Probe : ModProjectile
{
    // Never drawn. The game wants a picture for each projectile.
    public override string Texture => $"Terraria/Images/NPC_{NPCID.Probe}";
    public override void SetDefaults() {
        Projectile.width = Projectile.height = 22;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.extraUpdates = 4;
        if (OtherMods.InfernumMode) {
            Projectile.extraUpdates += 1;
        }
        if (OtherMods.BossRush || Main.getGoodWorld || Main.zenithWorld) {
            Projectile.extraUpdates += 1;
        }
        Projectile.tileCollide = false;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    public override bool? CanDamage() => false;

    public override void AI() {
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Projectile.ai[0] < Projectile.ai[1] + 60) {
            Projectile.scale += 0.01f;
            Projectile.velocity *= 0.99f;
        }
        else if (Projectile.ai[0] < Projectile.ai[1] + 320) {
            Projectile.velocity *= 0.96f;
        }
        else {
            if (Projectile.ai[0] == Projectile.ai[1] + 380 && !VaultUtils.isClient) {
                int type = ModContent.ProjectileType<PrimeCannonOnSpan>();
                int maxProjSanShootNum = 3;
                for (int i = 0; i < maxProjSanShootNum; i++) {
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center
                        , (MathHelper.TwoPi / maxProjSanShootNum * i + Projectile.rotation).ToRotationVector2() * 3
                        , type, Projectile.damage, 0f, Main.myPlayer, -1, -1, 0);
                }
            }
            if (Projectile.ai[0] == Projectile.ai[1] + 420) {
                Projectile.Kill();
            }
        }
        Projectile.ai[0]++;
    }

    public override bool PreDraw(ref Color lightColor) {
        if (Projectile.ai[0] < Projectile.ai[1] + 420 && Projectile.ai[0] > Projectile.ai[1]) {
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.AnisotropicWrap
                , DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.ZoomMatrix);
            Texture2D value = OverhaulAssets.Circle.Value;
            float sengs = Math.Abs(MathF.Sin(Projectile.ai[0] * 0.04f));
            float slp = sengs * 0.2f + 0.6f;
            Main.EntitySpriteDraw(value, Projectile.Center - Main.screenPosition, null, Color.Red * (0.3f + sengs)
            , Projectile.rotation, value.GetOrig(), slp, SpriteEffects.FlipHorizontally, 0);
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState
                , DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        Texture2D mainValue = OverhaulAssets.Probe.Value;
        Main.EntitySpriteDraw(mainValue, Projectile.Center - Main.screenPosition, null, Color.White
            , Projectile.rotation, mainValue.Size() / 2, Projectile.scale, SpriteEffects.FlipHorizontally, 0);
        return false;
    }
}
