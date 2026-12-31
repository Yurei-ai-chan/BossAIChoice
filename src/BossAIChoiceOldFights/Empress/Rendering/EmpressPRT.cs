// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Rendering/EmpressPRT.cs at commit 0d48d1651f.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace BossAIChoiceOldFights.Empress.Rendering;

/// <summary>How the light of the particles below is mixed.</summary>
internal static class EmpressPRTDraw
{
    public static Color Tint(Color rgb, float envelope)
        => rgb with { A = (byte)(255f * MathHelper.Clamp(envelope, 0f, 1f)) };
}

/// <summary>A spark that slows down and changes its colour.</summary>
internal class PRT_EmpressSpark : BasePRT
{
    public override string Texture => EmpressAssets.StarPath;
    private float hue;
    private float baseScale;

    public override void SetProperty() {
        PRTDrawMode = PRTDrawModeEnum.AdditiveBlend;
        ShouldKillWhenOffScreen = true;
    }

    public PRT_EmpressSpark Configure(int lifeTime, float hueSeed) {
        Lifetime = lifeTime;
        hue = hueSeed;
        baseScale = Scale;
        return this;
    }

    public override void Reset() {
        base.Reset();
        hue = 0f;
        baseScale = 0f;
    }

    public override void AI() {
        Velocity *= 0.93f;
        float fade = 1f - LifetimeCompletion;
        Opacity = fade * fade;
        Color drift = Main.hslToRgb((hue + LifetimeCompletion * 0.22f) % 1f, 1f, 0.62f);
        Color = Color.Lerp(Color, drift, 0.2f);
        Scale = baseScale * (0.5f + fade * 0.5f);
        Rotation = Velocity.X * 0.04f;
    }

    public override bool PreDraw(SpriteBatch spriteBatch) {
        Texture2D tex = PRTLoader.PRT_IDToTexture[ID];
        Vector2 drawPos = Position - Main.screenPosition;
        Vector2 origin = tex.Size() / 2f;
        float speed = Velocity.Length();
        Vector2 stretch = new(Scale * 0.06f * (1f + speed * 0.14f), Scale * 0.05f);
        float rot = speed > 0.5f ? Velocity.ToRotation() : Rotation;
        spriteBatch.Draw(tex, drawPos, null, EmpressPRTDraw.Tint(Color, Opacity), rot, origin, stretch, SpriteEffects.None, 0);
        spriteBatch.Draw(tex, drawPos, null, EmpressPRTDraw.Tint(Color.White, Opacity * 0.55f), rot, origin, stretch * 0.45f, SpriteEffects.None, 0);
        return false;
    }
}

/// <summary>Dust like a small petal, which sways.</summary>
internal class PRT_EmpressPetalDust : BasePRT
{
    public override string Texture => EmpressAssets.GlowPath;
    private float hue;
    private float swayPhase;
    private float baseScale;

    public override void SetProperty() {
        PRTDrawMode = PRTDrawModeEnum.AdditiveBlend;
        ShouldKillWhenOffScreen = true;
    }

    public PRT_EmpressPetalDust Configure(int lifeTime, float hueSeed) {
        Lifetime = lifeTime;
        hue = hueSeed;
        swayPhase = hueSeed * MathHelper.TwoPi;
        baseScale = Scale;
        return this;
    }

    public override void Reset() {
        base.Reset();
        hue = 0f;
        swayPhase = 0f;
        baseScale = 0f;
    }

    public override void AI() {
        Velocity.X += (float)Math.Sin(Time * 0.11f + swayPhase) * 0.045f;
        Velocity *= 0.985f;
        float rise = (float)Math.Sin(LifetimeCompletion * MathHelper.Pi);
        Opacity = rise * 0.9f;
        Color = Main.hslToRgb((hue + LifetimeCompletion * 0.12f) % 1f, 0.92f, 0.66f);
        Scale = baseScale * (0.7f + rise * 0.4f);
    }

    public override bool PreDraw(SpriteBatch spriteBatch) {
        Texture2D tex = PRTLoader.PRT_IDToTexture[ID];
        Vector2 drawPos = Position - Main.screenPosition;
        Vector2 origin = tex.Size() / 2f;
        float flip = 0.55f + 0.45f * (float)Math.Abs(Math.Sin(Time * 0.11f + swayPhase));
        spriteBatch.Draw(tex, drawPos, null, EmpressPRTDraw.Tint(Color, Opacity), Rotation, origin,
            new Vector2(Scale * 0.42f, Scale * 0.42f * flip), SpriteEffects.None, 0);
        spriteBatch.Draw(tex, drawPos, null, EmpressPRTDraw.Tint(Color.White, Opacity * 0.35f), Rotation, origin,
            new Vector2(Scale * 0.2f, Scale * 0.2f * flip), SpriteEffects.None, 0);
        return false;
    }
}

/// <summary>A ring that grows, with a coloured rim on both sides.</summary>
internal class PRT_EmpressRipple : BasePRT
{
    public override string Texture => EmpressAssets.RipplePath;
    private float hue;
    private float baseScale;

    public override void SetProperty() {
        PRTDrawMode = PRTDrawModeEnum.AdditiveBlend;
        ShouldKillWhenOffScreen = true;
    }

    public PRT_EmpressRipple Configure(int lifeTime, float hueSeed) {
        Lifetime = lifeTime;
        hue = hueSeed;
        baseScale = Scale;
        Rotation = Main.rand.NextFloat(MathHelper.TwoPi);
        return this;
    }

    public override void Reset() {
        base.Reset();
        hue = 0f;
        baseScale = 0f;
    }

    public override void AI() {
        float p = LifetimeCompletion;
        Scale = baseScale * (0.15f + VaultUtils.EaseOutCubic(p) * 0.85f);
        Opacity = (1f - p) * (1f - p);
        Color prism = Main.hslToRgb(hue, 0.85f, 0.7f);
        Color = Color.Lerp(Color.White, prism, p);
        Velocity *= 0.9f;
    }

    public override bool PreDraw(SpriteBatch spriteBatch) {
        Texture2D tex = PRTLoader.PRT_IDToTexture[ID];
        Vector2 drawPos = Position - Main.screenPosition;
        float bodyScale = Scale * 1.06f;
        spriteBatch.Draw(tex, drawPos, null, EmpressPRTDraw.Tint(Color, Opacity), Rotation,
            tex.Size() / 2f, bodyScale, SpriteEffects.None, 0);
        Texture2D rim = EmpressAssets.DiffusionCircle4.Value;
        float rimScale = Scale * 0.72f;
        Color outerC = Main.hslToRgb((hue + 0.06f) % 1f, 0.85f, 0.66f);
        Color innerC = Main.hslToRgb((hue + 0.94f) % 1f, 0.85f, 0.66f);
        spriteBatch.Draw(rim, drawPos, null, EmpressPRTDraw.Tint(outerC, Opacity * 0.55f), 0f,
            rim.Size() / 2f, rimScale * 1.07f, SpriteEffects.None, 0);
        spriteBatch.Draw(rim, drawPos, null, EmpressPRTDraw.Tint(innerC, Opacity * 0.55f), 0f,
            rim.Size() / 2f, rimScale * 0.93f, SpriteEffects.None, 0);
        return false;
    }
}

/// <summary>A butterfly of light that flaps upwards.</summary>
internal class PRT_EmpressButterfly : BasePRT
{
    public override string Texture => EmpressAssets.StarPath;
    private float hue;
    private float flapPhase;
    private float baseScale;

    public override void SetProperty() {
        PRTDrawMode = PRTDrawModeEnum.AdditiveBlend;
        ShouldKillWhenOffScreen = false;
    }

    public PRT_EmpressButterfly Configure(int lifeTime, float hueSeed) {
        Lifetime = lifeTime;
        hue = hueSeed;
        flapPhase = hueSeed * MathHelper.TwoPi;
        baseScale = Scale;
        return this;
    }

    public override void Reset() {
        base.Reset();
        hue = 0f;
        flapPhase = 0f;
        baseScale = 0f;
    }

    public override void AI() {
        float flap = (float)Math.Sin(Time * 0.23f + flapPhase);
        Velocity.Y -= 0.062f + Math.Max(0f, flap) * 0.075f;
        Velocity.X += (float)Math.Cos(Time * 0.09f + flapPhase) * 0.05f;
        Velocity *= 0.96f;
        float p = LifetimeCompletion;
        Opacity = MathHelper.Clamp(Time / 12f, 0f, 1f) * (1f - p * p);
        Color = Main.hslToRgb((hue + p * 0.3f) % 1f, 1f, 0.68f);
        Lighting.AddLight(Position, Color.ToVector3() * 0.22f * Opacity);
    }

    public override bool PreDraw(SpriteBatch spriteBatch) {
        Texture2D tex = PRTLoader.PRT_IDToTexture[ID];
        Vector2 drawPos = Position - Main.screenPosition;
        Vector2 origin = tex.Size() / 2f;
        float flap = (float)Math.Abs(Math.Sin(Time * 0.23f + flapPhase));
        Vector2 wing = new(baseScale * 0.05f * (0.35f + flap * 0.65f), baseScale * 0.038f);
        spriteBatch.Draw(tex, drawPos, null, EmpressPRTDraw.Tint(Color, Opacity), 0.6f, origin, wing, SpriteEffects.None, 0);
        spriteBatch.Draw(tex, drawPos, null, EmpressPRTDraw.Tint(Color, Opacity), -0.6f, origin, wing, SpriteEffects.FlipHorizontally, 0);
        spriteBatch.Draw(tex, drawPos, null, EmpressPRTDraw.Tint(Color.White, Opacity * 0.6f), 0f, origin, wing * 0.4f, SpriteEffects.None, 0);
        return false;
    }
}
