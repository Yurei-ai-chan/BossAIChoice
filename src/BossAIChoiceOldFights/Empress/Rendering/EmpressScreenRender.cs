// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Rendering/EmpressScreenRender.cs at commit 0d48d1651f.

using InnoVault.RenderHandles;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace BossAIChoiceOldFights.Empress.Rendering;

/// <summary>Draws <see cref="EmpressScreenFX"/> over the whole screen.</summary>
internal class EmpressScreenRender : RenderHandle
{
    public override float Weight => 1.088f;

    // Otherwise the screen is not copied for us.
    public override bool Active => EmpressScreenFX.HasAny;

    public override void EndCaptureDraw(SpriteBatch sb, GraphicsDevice gd, RenderTarget2D screenSwap) {
        if (screenSwap == null || Main.screenTarget == null) {
            return;
        }
        Effect shader = EmpressAssets.ScreenPrismShader.Value;
        if (shader == null) {
            return;
        }

        float pulseP = EmpressScreenFX.PulseActive
            ? MathHelper.Clamp(EmpressScreenFX.PulseAge / (float)EmpressScreenFX.PulseLife, 0f, 1f)
            : 1f;
        float pulseI = EmpressScreenFX.PulseActive ? EmpressScreenFX.PulseIntensity : 0f;

        Vector2 centerUV = WorldToScreenUV(EmpressScreenFX.PulseWorldCenter);
        if (centerUV.X < -0.6f || centerUV.X > 1.6f || centerUV.Y < -0.6f || centerUV.Y > 1.6f) {
            pulseI = 0f;
        }

        if (pulseI <= 0.01f && EmpressScreenFX.AmbientGrade <= 0.012f) {
            return;
        }

        shader.Parameters["uTime"]?.SetValue((float)Main.timeForVisualEffects * 0.016f);
        shader.Parameters["uProgress"]?.SetValue(pulseP);
        shader.Parameters["uIntensity"]?.SetValue(pulseI);
        shader.Parameters["uAmbient"]?.SetValue(EmpressScreenFX.AmbientGrade);
        shader.Parameters["uCenter"]?.SetValue(centerUV);
        shader.Parameters["uAspect"]?.SetValue(Main.screenWidth / (float)Main.screenHeight);

        PingPong(sb, gd, screenSwap, shader);
    }

    private static void PingPong(SpriteBatch sb, GraphicsDevice gd, RenderTarget2D screenSwap, Effect shader) {
        gd.SetRenderTarget(screenSwap);
        gd.Clear(Color.Transparent);
        sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque);
        sb.Draw(Main.screenTarget, Vector2.Zero, Color.White);
        sb.End();

        gd.SetRenderTarget(Main.screenTarget);
        gd.Clear(Color.Transparent);
        sb.Begin(SpriteSortMode.Immediate, BlendState.Opaque);
        shader.CurrentTechnique.Passes[0].Apply();
        sb.Draw(screenSwap, Vector2.Zero, Color.White);
        sb.End();
    }

    private static Vector2 WorldToScreenUV(Vector2 worldPos) {
        float screenW = Main.screenWidth;
        float screenH = Main.screenHeight;
        Vector2 zoom = Main.GameViewMatrix.Zoom;
        if (zoom.X <= 0f) {
            zoom.X = 1f;
        }
        if (zoom.Y <= 0f) {
            zoom.Y = 1f;
        }
        Vector2 screenCenterPx = new(screenW * 0.5f, screenH * 0.5f);
        Vector2 viewWorldCenter = Main.screenPosition + screenCenterPx;
        Vector2 screenPx = screenCenterPx + (worldPos - viewWorldCenter) * zoom;
        return new Vector2(screenPx.X / screenW, screenPx.Y / screenH);
    }
}
