// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/Common/MechBossThermalRenderer.cs at commit 6e4c39c766.

using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace BossAIChoiceOldFights.Prime.Rendering;

/// <summary>Makes metal look hot: a glowing outline, and a shader over the body. Leaves the SpriteBatch as it found it.</summary>
internal static class MechBossThermalRenderer
{
    private static Color GetHaloColor(MechBossVisualMode mode, float progress, float pulse) {
        return mode switch {
            MechBossVisualMode.Dashing =>
                Color.Lerp(new Color(255, 110, 30), new Color(255, 240, 170), 0.45f + 0.55f * pulse),
            MechBossVisualMode.Warning =>
                Color.Lerp(new Color(220, 40, 10), new Color(255, 210, 60), 0.35f + 0.55f * pulse * progress),
            _ =>
                Color.Lerp(new Color(150, 30, 10), new Color(220, 80, 25), 0.40f + 0.30f * pulse),
        };
    }

    private static float GetHaloStrength(MechBossVisualMode mode, float progress, float intensity) {
        float baseStrength = mode switch {
            MechBossVisualMode.Dashing => 1.0f,
            MechBossVisualMode.Warning => 0.55f + 0.45f * progress,
            _ => 0.35f,
        };
        return baseStrength * intensity;
    }

    private static float GetHaloRadius(MechBossVisualMode mode, float progress) {
        return mode switch {
            MechBossVisualMode.Dashing => 5.5f,
            MechBossVisualMode.Warning => 3.5f + 2.5f * progress,
            _ => 2.0f,
        };
    }

    public static void DrawOutlineHalo(SpriteBatch spriteBatch, Texture2D texture, Vector2 drawPos,
        Rectangle? sourceRect, float rotation, Vector2 origin, float scale, SpriteEffects effects,
        MechBossVisualMode mode, float intensity, float progress) {
        if (intensity <= 0.01f) return;

        float pulseSpeed = mode == MechBossVisualMode.Idle ? 2.2f : 6.5f;
        float pulse = 0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * pulseSpeed);
        float radius = GetHaloRadius(mode, progress);
        float strength = GetHaloStrength(mode, progress, intensity);
        Color haloColor = GetHaloColor(mode, progress, pulse) * strength;

        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);

        int steps = mode == MechBossVisualMode.Idle ? 6 : 8;
        for (int i = 0; i < steps; i++) {
            float angle = MathHelper.TwoPi / steps * i;
            Vector2 offset = angle.ToRotationVector2() * radius;
            spriteBatch.Draw(texture, drawPos + offset, sourceRect, haloColor,
                rotation, origin, scale, effects, 0f);
        }

        // While dashing, a second and wider ring.
        if (mode == MechBossVisualMode.Dashing) {
            Color softColor = haloColor * 0.45f;
            for (int i = 0; i < 6; i++) {
                float angle = MathHelper.TwoPi / 6 * i + MathHelper.PiOver4;
                Vector2 offset = angle.ToRotationVector2() * (radius + 4f);
                spriteBatch.Draw(texture, drawPos + offset, sourceRect, softColor,
                    rotation, origin, scale, effects, 0f);
            }
        }

        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
    }

    public static bool BeginThermalShader(SpriteBatch spriteBatch, Texture2D texture, Rectangle sourceRect,
        MechBossVisualMode mode, float intensity, float progress, float seed = 0f) {
        if (intensity <= 0.01f) return false;

        Effect shader = OverhaulAssets.Thermal.Value;
        if (shader == null) return false;

        float invW = 1f / texture.Width;
        float invH = 1f / texture.Height;
        // The shader must not read the frames above and below.
        Vector4 frameUV = new Vector4(
            (sourceRect.X + 0.5f) * invW,
            (sourceRect.Y + 0.5f) * invH,
            (sourceRect.X + sourceRect.Width - 0.5f) * invW,
            (sourceRect.Y + sourceRect.Height - 0.5f) * invH);

        shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
        shader.Parameters["intensity"]?.SetValue(intensity);
        shader.Parameters["mode"]?.SetValue((float)mode);
        shader.Parameters["progress"]?.SetValue(progress);
        shader.Parameters["texelSize"]?.SetValue(new Vector2(invW, invH));
        shader.Parameters["frameUV"]?.SetValue(frameUV);
        shader.Parameters["seed"]?.SetValue(seed);

        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        shader.CurrentTechnique.Passes[0].Apply();
        return true;
    }

    public static void EndThermalShader(SpriteBatch spriteBatch) {
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
    }

    /// <summary>The look comes from what the head has said about itself, so the arms glow like the head.</summary>
    public static void DrawOutlineHaloByController(SpriteBatch spriteBatch, Texture2D texture, Vector2 drawPos,
        Rectangle? sourceRect, float rotation, Vector2 origin, float scale, SpriteEffects effects,
        int controllerNpcId) {
        var (mode, intensity, progress) = MechBossVisualState.Read(controllerNpcId);
        DrawOutlineHalo(spriteBatch, texture, drawPos, sourceRect, rotation, origin, scale, effects,
            mode, intensity, progress);
    }

    public static bool BeginThermalShaderByController(SpriteBatch spriteBatch, Texture2D texture, Rectangle sourceRect,
        int controllerNpcId, float seed = 0f) {
        var (mode, intensity, progress) = MechBossVisualState.Read(controllerNpcId);
        return BeginThermalShader(spriteBatch, texture, sourceRect, mode, intensity, progress, seed);
    }
}
