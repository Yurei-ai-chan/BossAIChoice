// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Rendering/CultistVeilRender.cs at commit b1e67bdfad.

using InnoVault.RenderHandles;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace BossAIChoiceOldFights.Cultist.Rendering;

/// <summary>Draws the veil of <see cref="CultistScreenFX"/> over the whole screen.</summary>
internal class CultistVeilRender : RenderHandle
{
    public override float Weight => 1.091f;

    // Otherwise the screen is not copied for us.
    public override bool Active => CultistScreenFX.HasAny;

    public override void EndCaptureDraw(SpriteBatch sb, GraphicsDevice gd, RenderTarget2D screenSwap) {
        if (screenSwap == null || Main.screenTarget == null) {
            return;
        }
        Effect shader = CultistAssets.VeilShader.Value;

        Vector2 centerUV = WorldToScreenUV(CultistScreenFX.VeilCenter);
        centerUV.X = MathHelper.Clamp(centerUV.X, -0.4f, 1.4f);
        centerUV.Y = MathHelper.Clamp(centerUV.Y, -0.4f, 1.4f);

        float blend = CultistScreenFX.ElementBlend;
        Vector3 tint = SampleElementTint(blend);

        shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
        shader.Parameters["uIntensity"]?.SetValue(CultistScreenFX.VeilIntensity);
        shader.Parameters["uCenter"]?.SetValue(centerUV);
        shader.Parameters["uAspect"]?.SetValue(Main.screenWidth / (float)Main.screenHeight);
        shader.Parameters["uTint"]?.SetValue(tint);
        shader.Parameters["uFlash"]?.SetValue(CultistScreenFX.CurrentFlash());
        shader.Parameters["uBreak"]?.SetValue(CultistScreenFX.BreakGrade);
        shader.Parameters["uBandRadius"]?.SetValue(PixelsToHeightNorm(560f));
        gd.Textures[1] = CultistAssets.PerlinNoise.Value;
        gd.SamplerStates[1] = SamplerState.LinearWrap;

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

    private static Vector3 SampleElementTint(float blend) {
        Vector3 fire = CultistPalette.FireMain.ToVector3();
        Vector3 ice = CultistPalette.IceMain.ToVector3();
        Vector3 thunder = CultistPalette.ThunderMain.ToVector3();
        int a = (int)blend % 3;
        int b = (a + 1) % 3;
        float t = blend - (int)blend;
        Vector3 ca = a == 0 ? fire : a == 1 ? ice : thunder;
        Vector3 cb = b == 0 ? fire : b == 1 ? ice : thunder;
        return Vector3.Lerp(ca, cb, t);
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

    private static float PixelsToHeightNorm(float pixels) {
        float zoomY = Main.GameViewMatrix.Zoom.Y;
        if (zoomY <= 0f) {
            zoomY = 1f;
        }
        return pixels * zoomY / Main.screenHeight;
    }
}
