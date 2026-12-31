// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/PRTTypes/PRT_StarPulseRing.cs at commit b1e67bdfad.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace BossAIChoiceOldFights.Cultist.Rendering;

/// <summary>A ring of light that grows.</summary>
internal class PRT_StarPulseRing : BasePRT
{
    public override string Texture => CultistAssets.RingPath;
    private float OriginalScale;
    private float FinalScale;
    private Color BaseColor;
    public override bool CanPool => true;
    public void Configure(float originalScale, float finalScale, int lifeTime) {
        BaseColor = Color;
        OriginalScale = originalScale;
        FinalScale = finalScale;
        Scale = originalScale;
        Lifetime = lifeTime;
        Rotation = Main.rand.NextFloat(MathHelper.TwoPi);
    }

    public override void Reset() {
        base.Reset();
        OriginalScale = 0f;
        FinalScale = 0f;
        BaseColor = default;
    }

    public override void SetProperty() => PRTDrawMode = PRTDrawModeEnum.AdditiveBlend;
    public override void AI() {
        float pulseProgress = LifetimeCompletion;
        Scale = MathHelper.Lerp(OriginalScale, FinalScale, pulseProgress);

        Opacity = (float)Math.Sin(MathHelper.PiOver2 + LifetimeCompletion * MathHelper.PiOver2);
        Color = BaseColor * Opacity;
        Lighting.AddLight(Position, Color.R / 255f, Color.G / 255f, Color.B / 255f);
        Velocity *= 0.95f;
    }

    public override bool PreDraw(SpriteBatch spriteBatch) {
        Texture2D tex = PRTLoader.PRT_IDToTexture[ID];
        Vector2 pos = Position - Main.screenPosition;
        spriteBatch.Draw(tex, pos, null, Color * Opacity, Rotation, tex.Size() / 2f, Scale, SpriteEffects.None, 0);
        if (CultistAssets.Sparkle is not { } star || CultistAssets.Bloom is not { } bloom) {
            return false;
        }
        float properBloomSize = star.Height / (float)bloom.Height;
        spriteBatch.Draw(bloom, pos, null, Color * 0.5f, 0, bloom.Size() / 2f, Scale * properBloomSize * 3, SpriteEffects.None, 0);
        spriteBatch.Draw(star, pos, null, Color, 0, star.Size() / 2f, Scale * 3, SpriteEffects.None, 0);
        return false;
    }
}
