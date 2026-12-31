// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Common/ShockRingDraw.cs at commit 0d48d1651f.

using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace BossAIChoiceOldFights.Empress.Rendering;

/// <summary>Draws a ring of light with the shader of Calamity Overhaul.</summary>
internal static class ShockRingDraw
{
    public static void Draw(SpriteBatch sb, Vector2 worldPos, float radiusPx, float thicknessPx,
        Color bright, Color main, Color deep, float alpha,
        float tearPx = -1f, float squish = 1f, float innerGlow = 0f, float timeSeed = 0f) {
        if (alpha <= 0.01f || radiusPx < 2f) {
            return;
        }

        thicknessPx = MathHelper.Max(thicknessPx, 2f);
        if (tearPx < 0f) {
            tearPx = thicknessPx * 0.9f;
        }
        squish = MathHelper.Clamp(squish, 0.05f, 1f);

        Effect effect = EmpressAssets.ShockRingShader.Value;
        Texture2D canvas = VaultAsset.placeholder2.Value;
        Texture2D noise = EmpressAssets.PerlinNoise.Value;
        float halfPx = (radiusPx + thicknessPx * 2.4f + tearPx) / 0.82f;
        effect.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly + timeSeed);
        effect.Parameters["uRadius"]?.SetValue(radiusPx / halfPx);
        effect.Parameters["uThickness"]?.SetValue(thicknessPx / halfPx);
        effect.Parameters["uTear"]?.SetValue(tearPx / halfPx);
        effect.Parameters["uSquish"]?.SetValue(squish);
        effect.Parameters["uAlpha"]?.SetValue(MathHelper.Clamp(alpha, 0f, 1f));
        effect.Parameters["uInnerGlow"]?.SetValue(MathHelper.Clamp(innerGlow, 0f, 1f));
        effect.Parameters["uColBright"]?.SetValue(bright.ToVector3());
        effect.Parameters["uColMain"]?.SetValue(main.ToVector3());
        effect.Parameters["uColDeep"]?.SetValue(deep.ToVector3());

        sb.End();
        sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap,
            DepthStencilState.None, RasterizerState.CullNone, effect, Main.GameViewMatrix.TransformationMatrix);
        GraphicsDevice gd = Main.instance.GraphicsDevice;
        gd.Textures[1] = noise;
        gd.SamplerStates[1] = SamplerState.LinearWrap;
        effect.CurrentTechnique.Passes[0].Apply();

        float quadSize = halfPx * 2f;
        sb.Draw(canvas, worldPos - Main.screenPosition, null, Color.White, 0f, canvas.Size() * 0.5f,
            quadSize / canvas.Width, SpriteEffects.None, 0f);

        sb.End();
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
            DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
    }
}
