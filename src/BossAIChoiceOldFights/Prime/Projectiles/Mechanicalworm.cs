// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/Projectiles/Boss/SkeletronPrime/Mechanicalworm.cs at commit 6e4c39c766.

using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.Projectiles;

/// <summary>One of the two huge Destroyers of the storm. It flies straight through the middle and only hurts at the start.</summary>
internal class Mechanicalworm : ModProjectile
{
    // Never drawn. The game wants a picture for each projectile.
    public override string Texture => $"Terraria/Images/NPC_{NPCID.TheDestroyer}";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 10000;
    /// <summary>For so long the whole body hurts. Then it fades and only the head does.</summary>
    public const int DontAttackTime = 90;
    private const int Duration = 380;
    public override void SetDefaults() {
        Projectile.width = 80;
        Projectile.height = 80;
        Projectile.scale = 2f;
        Projectile.friendly = false;
        Projectile.hostile = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Duration;
        Projectile.alpha = 0;
        Projectile.netImportant = true; // so that somebody who joins now gets it too
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    public override void AI() {
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Math.Abs(Projectile.velocity.X) > 13 || Math.Abs(Projectile.velocity.Y) > 13) {
            Projectile.velocity *= 0.99f;
        }
        // For somebody who has joined in the middle of it, as with the ring.
        if (!VaultUtils.isClient && Projectile.ai[0] > 0 && Projectile.ai[0] % 60 == 0) {
            Projectile.netUpdate = true;
        }
        Projectile.ai[0]++;
        VaultUtils.ClockFrame(ref Projectile.frame, 5, 3);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
        if (Projectile.ai[0] < DontAttackTime) {
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size()
                , Projectile.Center, Projectile.rotation.ToRotationVector2() * -3000 + Projectile.Center, 124, ref point);
        }
        return base.Colliding(projHitbox, targetHitbox);
    }

    public override bool PreDraw(ref Color lightColor) {
        Rectangle rectangle;
        Vector2 toD = Projectile.rotation.ToRotationVector2();
        Color drawColor = Color.White;
        float drawRot = Projectile.rotation + MathHelper.PiOver2 + MathHelper.Pi;
        if (Projectile.ai[0] >= DontAttackTime) {
            drawColor = Color.White * 0.3f;
        }

        Texture2D head = OverhaulAssets.WormHead.Value;
        Texture2D headGlow = OverhaulAssets.WormHeadGlow.Value;
        Texture2D tail = OverhaulAssets.WormTail.Value;
        for (int i = 0; i < 122; i++) {
            Texture2D body = OverhaulAssets.WormBody.Value;
            rectangle = body.GetRectangle(Projectile.frame, 4);
            if (Projectile.ai[0] >= DontAttackTime) {
                body = OverhaulAssets.WormBodyWithoutProbe.Value;
                rectangle = body.GetRectangle();
            }
            if (i == 121) {
                body = tail;
                rectangle = tail.GetRectangle(Projectile.frame, 4);
            }
            Vector2 drawPos = Projectile.Center - Main.screenPosition + toD * -(30 + i * 60) * Projectile.scale;
            Main.EntitySpriteDraw(body, drawPos, rectangle, drawColor
            , drawRot, rectangle.Size() / 2, Projectile.scale, SpriteEffects.None, 0);
        }

        rectangle = head.GetRectangle(0, 4);
        Main.EntitySpriteDraw(head, Projectile.Center - Main.screenPosition, rectangle, drawColor
        , drawRot, rectangle.Size() / 2, Projectile.scale, SpriteEffects.None, 0);
        rectangle = headGlow.GetRectangle(Projectile.frame, 4);
        Main.EntitySpriteDraw(headGlow, Projectile.Center - Main.screenPosition, rectangle, drawColor
        , drawRot, rectangle.Size() / 2, Projectile.scale, SpriteEffects.None, 0);
        return false;
    }
}
