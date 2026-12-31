// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/Projectiles/Boss/SkeletronPrime/DeadLaser.cs at commit 6e4c39c766.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.Projectiles;

/// <summary>A red laser of the head and of the laser arm.</summary>
internal class DeadLaser : ModProjectile
{
    // Never drawn. The game wants a picture for each projectile.
    public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.DeathLaser}";
    private const float timeLeft = 900;
    private bool onSound;
    private const int MaxPos = 22;
    // Two corners for each point of the trail, and two triangles between each two points.
    private static readonly VertexPositionColorTexture[] vertices = new VertexPositionColorTexture[MaxPos * 2];
    private static readonly short[] indices = MakeIndices();
    public override void SetDefaults() {
        Projectile.width = Projectile.height = 22;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.timeLeft = (int)timeLeft;
        Projectile.extraUpdates = 2;
        if (OtherMods.BossRush || Main.zenithWorld || Main.getGoodWorld) {
            Projectile.extraUpdates += 1;
        }
        Projectile.tileCollide = false;
        Projectile.maxPenetrate = Projectile.penetrate = 1;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    public override void AI() {
        if (!onSound) {
            SoundEngine.PlaySound(SoundID.Item33 with { Pitch = 0.3f }, Projectile.Center);
            onSound = true;
        }
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        Lighting.AddLight(Projectile.Center, Color.Red.ToVector3());
        if (Projectile.Opacity < 0) {
            Projectile.Opacity += 0.1f;
        }
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) {
        target.AddBuff(OverhaulAssets.HellburnType, 60);
        for (int i = 0; i < 13; i++) {
            PRTLoader.NewParticle<PRT_Spark>(Projectile.Center, VaultUtils.RandVr(13, 23), Color.Gold, Main.rand.NextFloat(2.6f, 2.8f)).Configure(false, 26);
        }
        Projectile.timeLeft = 30;
        Projectile.netUpdate = true;
    }

    private float GetWidth(float completionRatio) {
        float sengs = 1f;
        if (Projectile.timeLeft < (timeLeft / 3f)) {
            sengs = Projectile.timeLeft / (timeLeft / 3f);
        }
        return (float)Math.Sin(completionRatio * Math.PI) * 15f * sengs;
    }

    // The old mod drew all trails after the projectiles, with a hook. This one draws its own.
    public override bool PreDraw(ref Color lightColor) {
        Vector2 norlVer = Projectile.velocity.UnitVector();
        Vector2 side = norlVer.RotatedBy(MathHelper.PiOver2);
        Color color = Color.DarkRed * Projectile.Opacity;
        for (int i = 0; i < MaxPos; i++) {
            float completionRatio = i / (float)(MaxPos - 1);
            Vector2 pos = Projectile.Center + norlVer * i * 10 - norlVer * 200;
            Vector2 width = side * GetWidth(completionRatio);
            vertices[i] = new VertexPositionColorTexture(new Vector3(pos + width, 0f), color, new Vector2(completionRatio, 0f));
            vertices[i + MaxPos] = new VertexPositionColorTexture(new Vector3(pos - width, 0f), color, new Vector2(completionRatio, 1f));
        }

        Effect effect = OverhaulAssets.GradientTrail.Value;
        effect.Parameters["transformMatrix"]?.SetValue(VaultUtils.GetTransfromMatrix());
        effect.Parameters["uTime"]?.SetValue((float)Main.timeForVisualEffects * 0.08f);
        effect.Parameters["uTimeG"]?.SetValue(Main.GlobalTimeWrappedHourly * 0.2f);
        effect.Parameters["udissolveS"]?.SetValue(1f);
        effect.Parameters["uBaseImage"]?.SetValue(OverhaulAssets.SlashBlur.Value);
        effect.Parameters["uFlow"]?.SetValue(VaultAsset.placeholder2.Value);
        effect.Parameters["uGradient"]?.SetValue(OverhaulAssets.BloodRed.Value);
        effect.Parameters["uDissolve"]?.SetValue(OverhaulAssets.Dissolve.Value);

        Main.spriteBatch.End();
        GraphicsDevice device = Main.graphics.GraphicsDevice;
        device.BlendState = BlendState.Additive;
        device.DepthStencilState = DepthStencilState.None;
        device.RasterizerState = RasterizerState.CullNone;
        foreach (EffectPass pass in effect.CurrentTechnique.Passes) {
            pass.Apply();
            device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, 0, vertices.Length, indices, 0, indices.Length / 3);
        }
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState
            , DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        return false;
    }

    private static short[] MakeIndices() {
        short[] made = new short[(MaxPos - 1) * 6];
        for (int i = 0; i < MaxPos - 1; i++) {
            made[i * 6] = (short)(i + MaxPos);
            made[i * 6 + 1] = (short)(i + MaxPos + 1);
            made[i * 6 + 2] = (short)(i + 1);
            made[i * 6 + 3] = (short)(i + 1);
            made[i * 6 + 4] = (short)i;
            made[i * 6 + 5] = (short)(i + MaxPos);
        }
        return made;
    }
}
