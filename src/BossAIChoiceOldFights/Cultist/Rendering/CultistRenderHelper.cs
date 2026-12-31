// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Rendering/CultistRenderHelper.cs at commit b1e67bdfad.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace BossAIChoiceOldFights.Cultist.Rendering;

/// <summary>What several of his states and projectiles draw, and the particles and sounds that go with it. On a server the second half does nothing.</summary>
internal static class CultistRenderHelper
{
    /// <summary>Adds light until <see cref="EndAdditive"/>.</summary>
    internal static void BeginAdditive(SpriteBatch spriteBatch) {
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.AnisotropicClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
    }

    internal static void EndAdditive(SpriteBatch spriteBatch) {
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
            DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
    }

    /// <summary>A magic circle of three rings with signs. It is drawn by a shader.</summary>
    public static void DrawSigil(SpriteBatch sb, Vector2 worldPos, float radiusPx, CultistElement element,
        float progress, float spin, float flash, float breakGrade, float alpha, bool cloneTint = false) {
        if (alpha <= 0.01f || progress <= 0.01f) {
            return;
        }

        Effect effect = CultistAssets.SigilShader.Value;
        effect.Parameters["uProgress"]?.SetValue(MathHelper.Clamp(progress, 0f, 1f));
        effect.Parameters["uBreak"]?.SetValue(MathHelper.Clamp(breakGrade, 0f, 1f));
        effect.Parameters["uFlash"]?.SetValue(MathHelper.Clamp(flash, 0f, 1f));
        effect.Parameters["uElement"]?.SetValue((float)(int)element);
        effect.Parameters["uSpin"]?.SetValue(spin);
        effect.Parameters["uAlpha"]?.SetValue(MathHelper.Clamp(alpha, 0f, 1f));
        DrawQuad(sb, effect, SamplerState.LinearWrap, worldPos, new Vector2(radiusPx * 2.3f), 0f, Color.White,
            element, cloneTint ? CultistPalette.CloneMain(element) : CultistPalette.Main(element));
    }

    /// <summary>The glow around a ball of an element. It is drawn by a shader.</summary>
    public static void DrawOrb(SpriteBatch sb, Vector2 worldPos, float radiusPx, CultistElement element,
        float charge, float flash, float seed) {
        if (charge <= 0.01f) {
            return;
        }

        Effect effect = CultistAssets.ElementOrbShader.Value;
        effect.Parameters["uElement"]?.SetValue((float)(int)element);
        effect.Parameters["uCharge"]?.SetValue(MathHelper.Clamp(charge, 0f, 1f));
        effect.Parameters["uFlash"]?.SetValue(MathHelper.Clamp(flash, 0f, 1f));
        effect.Parameters["uSeed"]?.SetValue(seed);
        DrawQuad(sb, effect, SamplerState.LinearWrap, worldPos, new Vector2(radiusPx * 3.4f), 0f, Color.White,
            element, CultistPalette.Main(element));
    }

    /// <summary>The shine on a lance of ice. It is drawn by a shader.</summary>
    public static void DrawCrystal(SpriteBatch sb, Vector2 worldPos, float lengthPx, float rotation,
        float grow, float flash, float seed, float alpha = 1f) {
        if (grow <= 0.01f || alpha <= 0.01f) {
            return;
        }

        Effect effect = CultistAssets.CrystalShader.Value;
        effect.Parameters["uGrow"]?.SetValue(MathHelper.Clamp(grow, 0f, 1f));
        effect.Parameters["uFlash"]?.SetValue(MathHelper.Clamp(flash, 0f, 1f));
        effect.Parameters["uSeed"]?.SetValue(seed);
        DrawQuad(sb, effect, SamplerState.LinearClamp, worldPos, new Vector2(lengthPx, lengthPx * 0.40f), rotation, Color.White * alpha,
            CultistElement.Ice, CultistPalette.IceMain);
    }

    /// <summary>An empty picture of this size, which the shader fills.</summary>
    private static void DrawQuad(SpriteBatch sb, Effect effect, SamplerState sampler, Vector2 worldPos, Vector2 size, float rotation, Color color,
        CultistElement element, Color main) {
        effect.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
        effect.Parameters["uColDeep"]?.SetValue(CultistPalette.Deep(element).ToVector3());
        effect.Parameters["uColMain"]?.SetValue(main.ToVector3());
        effect.Parameters["uColBright"]?.SetValue(CultistPalette.Bright(element).ToVector3());

        sb.End();
        sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, sampler,
            DepthStencilState.None, RasterizerState.CullNone, effect, Main.GameViewMatrix.TransformationMatrix);
        effect.CurrentTechnique.Passes[0].Apply();

        Texture2D pixel = VaultAsset.placeholder2.Value;
        sb.Draw(pixel, worldPos - Main.screenPosition, null, color, rotation,
            pixel.Size() / 2f, size / pixel.Size(), SpriteEffects.None, 0f);

        EndAdditive(sb);
    }

    /// <summary>The same number between 0 and 1 for the same input, so that lightning does not depend on how fast the screen is.</summary>
    public static float JitterHash(int seed, int i) {
        float h = (float)Math.Sin(seed * 12.9898f + i * 78.233f) * 43758.5453f;
        return h - (float)Math.Floor(h);
    }

    public static void DrawElementCore(SpriteBatch sb, Vector2 worldPos, CultistElement element,
        float scale, float alpha, float animTick, float rotation = 0f) {
        if (alpha <= 0.01f || scale <= 0.01f) {
            return;
        }
        Vector2 drawPos = worldPos - Main.screenPosition;
        switch (element) {
            case CultistElement.Fire: {
                Main.instance.LoadProjectile(ProjectileID.CultistBossFireBall);
                Texture2D tex = TextureAssets.Projectile[ProjectileID.CultistBossFireBall].Value;
                int fh = tex.Height / 4;
                Rectangle src = new(0, (int)(animTick / 4f) % 4 * fh, tex.Width, fh);
                sb.Draw(tex, drawPos, src, Color.White * alpha, rotation,
                    new Vector2(tex.Width / 2f, fh / 2f), scale, SpriteEffects.None, 0f);
                break;
            }
            case CultistElement.Thunder: {
                Main.instance.LoadProjectile(ProjectileID.CultistBossLightningOrb);
                Texture2D tex = TextureAssets.Projectile[ProjectileID.CultistBossLightningOrb].Value;
                int fh = tex.Height / 4;
                Rectangle src = new(0, (int)(animTick / 5f) % 4 * fh, tex.Width, fh);
                sb.Draw(tex, drawPos, src, Color.White * alpha, rotation,
                    new Vector2(tex.Width / 2f, fh / 2f), scale, SpriteEffects.None, 0f);
                break;
            }
            default: {
                Main.instance.LoadProjectile(ProjectileID.FrostShard);
                Texture2D tex = TextureAssets.Projectile[ProjectileID.FrostShard].Value;
                int fh = tex.Height / 5;
                for (int k = 0; k < 3; k++) {
                    Rectangle src = new(0, k * 2 % 5 * fh, tex.Width, fh);
                    float ang = rotation + k * MathHelper.TwoPi / 3f + animTick * 0.02f;
                    sb.Draw(tex, drawPos, src, Color.White * alpha, ang - MathHelper.PiOver2,
                        new Vector2(tex.Width / 2f, 4f), scale, SpriteEffects.None, 0f);
                }
                break;
            }
        }
    }

    public static void DrawLightningBetween(SpriteBatch sb, Vector2 a, Vector2 b,
        Color main, Color bright, int seed, float intensity, float widthScale = 1f) {
        if (intensity <= 0.01f) {
            return;
        }
        Texture2D bolt = CultistAssets.ThunderTrail.Value;
        Texture2D glow = CultistAssets.SoftGlow.Value;
        Vector2 span = b - a;
        float dist = span.Length();
        if (dist < 8f) {
            return;
        }
        int segs = (int)MathHelper.Clamp(dist / 30f, 4f, 16f);
        Vector2 normal = span.SafeNormalize(Vector2.UnitY).RotatedBy(MathHelper.PiOver2);
        int slice = (int)(Main.GameUpdateCount / 2u) * 31 + seed;

        float flicker = 0.62f + 0.38f * JitterHash(slice, 3);
        if (JitterHash(slice, 11) < 0.08f) {
            flicker *= 0.3f;
        }
        float amp = MathHelper.Clamp(dist * 0.06f, 8f, 26f);

        for (int strand = 0; strand < 2; strand++) {
            Vector2 prev = a;
            float strandAmp = strand == 0 ? amp : amp * 0.55f;
            Color col = strand == 0 ? main * (0.8f * intensity * flicker) : bright * (0.55f * intensity * flicker);
            float thick = (strand == 0 ? 0.20f : 0.11f) * widthScale;
            for (int i = 1; i <= segs; i++) {
                float t = i / (float)segs;
                float envelope = (float)Math.Sin(t * MathHelper.Pi);
                float off = (JitterHash(slice + strand * 97, i) - 0.5f) * 2f * strandAmp * envelope;
                Vector2 node = i == segs ? b : a + span * t + normal * off;
                Vector2 segSpan = node - prev;
                sb.Draw(bolt, prev - Main.screenPosition, null, col,
                    segSpan.ToRotation(), new Vector2(0f, bolt.Height / 2f),
                    new Vector2(segSpan.Length() / bolt.Width, thick), SpriteEffects.None, 0f);
                prev = node;
            }
        }

        Color anchorCol = main * (0.5f * intensity * flicker);
        sb.Draw(glow, a - Main.screenPosition, null, anchorCol, 0f, glow.Size() / 2f, 0.24f * widthScale, SpriteEffects.None, 0f);
        sb.Draw(glow, b - Main.screenPosition, null, anchorCol, 0f, glow.Size() / 2f, 0.24f * widthScale, SpriteEffects.None, 0f);
    }

    public static void BlinkOut(Vector2 pos, CultistElement element) {
        if (VaultUtils.isServer) {
            return;
        }
        Color main = CultistPalette.Main(element);
        for (int i = 0; i < 10; i++) {
            Vector2 start = pos + Main.rand.NextVector2CircularEdge(70f, 70f);
            PRTLoader.NewParticle<PRT_CultistRune>(start, Vector2.Zero, main, Main.rand.NextFloat(0.8f, 1.3f))
                ?.Configure(pos, 0.24f, 18);
        }
        PRTLoader.NewParticle<PRT_CultistShard>(pos, -Vector2.UnitY * 2f, main, 1f)?.Configure(14);
        SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.2f, Volume = 0.65f, MaxInstances = 4 }, pos);
        Lighting.AddLight(pos, main.ToVector3() * 0.8f);
    }

    public static void BlinkIn(Vector2 pos, CultistElement element) {
        if (VaultUtils.isServer) {
            return;
        }
        Color main = CultistPalette.Main(element);
        Color bright = CultistPalette.Bright(element);
        for (int i = 0; i < 12; i++) {
            Vector2 vel = Main.rand.NextVector2Unit() * Main.rand.NextFloat(3f, 9f);
            SpawnElementMote(pos, vel, element, Main.rand.NextFloat(0.7f, 1.2f), Main.rand.Next(14, 24));
        }
        PRTLoader.NewParticle<PRT_StarPulseRing>(pos, Vector2.Zero, bright, 0.08f)?.Configure(0.08f, 0.9f, 16);
        SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.25f, Volume = 0.6f, MaxInstances = 4 }, pos);
        Lighting.AddLight(pos, main.ToVector3() * 1.2f);
    }

    public static void SpawnElementMote(Vector2 pos, Vector2 vel, CultistElement element, float scale, int life) {
        if (VaultUtils.isServer) {
            return;
        }
        switch (element) {
            case CultistElement.Fire:
                PRTLoader.NewParticle<PRT_CultistEmber>(pos, vel, CultistPalette.FireBright, scale)?.Configure(life);
                break;
            case CultistElement.Ice:
                PRTLoader.NewParticle<PRT_CultistFrost>(pos, vel * 0.6f, CultistPalette.IceBright, scale)?.Configure(life + 8);
                break;
            default:
                PRTLoader.NewParticle<PRT_CultistVolt>(pos, vel * 1.3f, CultistPalette.ThunderBright, scale)?.Configure(Math.Max(life - 4, 8));
                break;
        }
    }

    public static void CastBurst(Vector2 handPos, Vector2 aimDir, CultistElement element, float strength = 1f) {
        if (VaultUtils.isServer) {
            return;
        }
        Color main = CultistPalette.Main(element);
        int count = (int)(6 * strength);
        for (int i = 0; i < count; i++) {
            Vector2 vel = aimDir.RotatedBy(Main.rand.NextFloat(-0.5f, 0.5f)) * Main.rand.NextFloat(2f, 7f) * strength;
            SpawnElementMote(handPos, vel, element, Main.rand.NextFloat(0.6f, 1.1f) * strength, Main.rand.Next(12, 22));
        }
        Lighting.AddLight(handPos, main.ToVector3() * strength);
    }

    public static void ConvergeRunes(Vector2 center, float radius, CultistElement element, float density) {
        if (VaultUtils.isServer || density <= 0f) {
            return;
        }
        if (Main.rand.NextFloat() > density) {
            return;
        }
        Color main = CultistPalette.Main(element);
        Vector2 start = center + Main.rand.NextVector2CircularEdge(radius, radius * 0.8f);
        Vector2 tangent = (center - start).SafeNormalize(Vector2.UnitY).RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(2f, 5f);
        PRTLoader.NewParticle<PRT_CultistRune>(start, tangent, main, Main.rand.NextFloat(0.7f, 1.4f))
            ?.Configure(center, 0.085f, 46);
    }

    public static void ElementImpact(Vector2 pos, CultistElement element, float strength = 1f) {
        if (VaultUtils.isServer) {
            return;
        }
        Color main = CultistPalette.Main(element);
        Color bright = CultistPalette.Bright(element);
        int count = (int)(10 * strength);
        for (int i = 0; i < count; i++) {
            Vector2 vel = Main.rand.NextVector2Unit() * Main.rand.NextFloat(2.5f, 8.5f) * strength;
            SpawnElementMote(pos, vel, element, Main.rand.NextFloat(0.7f, 1.3f) * strength, Main.rand.Next(14, 26));
        }
        PRTLoader.NewParticle<PRT_StarPulseRing>(pos, Vector2.Zero, bright, 0.06f * strength)
            ?.Configure(0.06f * strength, 0.7f * strength, 14);
        Lighting.AddLight(pos, main.ToVector3() * 1.1f * strength);
    }

    public static void CloneBurst(Vector2 pos, CultistElement element) {
        if (VaultUtils.isServer) {
            return;
        }
        Color main = CultistPalette.CloneMain(element);
        for (int i = 0; i < 8; i++) {
            Vector2 vel = Main.rand.NextVector2Unit() * Main.rand.NextFloat(2f, 6f);
            PRTLoader.NewParticle<PRT_CultistShard>(pos + Main.rand.NextVector2Circular(16f, 24f), vel, main,
                Main.rand.NextFloat(0.6f, 1.1f))?.Configure(Main.rand.Next(20, 34));
        }
        SoundEngine.PlaySound(SoundID.Shatter with { Pitch = 0.3f, Volume = 0.5f, MaxInstances = 5 }, pos);
    }

    public static void ChantVoice(Vector2 pos, float volume = 0.8f, float pitch = 0f) {
        if (VaultUtils.isServer) {
            return;
        }
        SoundStyle s = Main.rand.Next(4) switch {
            0 => SoundID.Zombie88,
            1 => SoundID.Zombie89,
            2 => SoundID.Zombie90,
            _ => SoundID.Zombie91,
        };
        SoundEngine.PlaySound(s with { Volume = volume, Pitch = pitch, MaxInstances = 3 }, pos);
    }
}
