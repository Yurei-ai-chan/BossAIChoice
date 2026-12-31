// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Projectiles/EmpressAuroraVeil.cs at commit 0d48d1651f.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Empress.Projectiles;

/// <summary>A high curtain of light that drifts. Without damage it is only there to be seen. ai[0]: phase. ai[1]: drift. ai[2]: life.</summary>
internal class EmpressAuroraVeil : ModProjectile, IEmpressPrimitive
{
    public override string Texture => EmpressAssets.NoPicture;

    private const float VeilHalfHeight = 1500f;
    private const float VisualHalfWidth = 190f;
    private const float CoreHalfWidth = 34f;
    private const int GraceTime = 110;
    private const int FadeOut = 55;

    private ref float Timer => ref Projectile.localAI[0];
    private float Phase => Projectile.ai[0];
    private float DriftSpeed => Projectile.ai[1];
    private int LifeFrames => Math.Max((int)Projectile.ai[2], GraceTime + FadeOut + 30);

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2600;

    public override void SetDefaults() {
        Projectile.width = 60;
        Projectile.height = 60;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 900;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    private float Envelope() {
        float fadeIn = MathHelper.Clamp(Timer / GraceTime, 0f, 1f);
        float fadeOut = MathHelper.Clamp((LifeFrames - Timer) / (float)FadeOut, 0f, 1f);
        return VaultUtils.EaseOutQuad(fadeIn) * fadeOut;
    }

    private float SwayOffset(float yNorm) {
        float t = Timer * 0.016f + Phase;
        return (float)(Math.Sin(t + yNorm * 2.6f) * 46f + Math.Sin(t * 1.7f + yNorm * 5.2f) * 22f);
    }

    public override void AI() {
        if (Timer == 0f) {
            Projectile.timeLeft = LifeFrames;
            if (Projectile.damage <= 0) {
                Projectile.hostile = false;
            }
        }
        Timer++;

        Projectile.velocity = new Vector2(DriftSpeed, 0f);
        Projectile.Opacity = Envelope();

        float env = Envelope();
        if (env > 0.2f) {
            for (int i = -3; i <= 3; i++) {
                float yNorm = i / 3f;
                Vector2 pos = Projectile.Center + new Vector2(SwayOffset(yNorm), yNorm * VeilHalfHeight * 0.8f);
                Lighting.AddLight(pos, Main.hslToRgb((Phase * 0.2f + yNorm * 0.24f + 1f) % 1f, 0.9f, 0.5f).ToVector3() * 0.5f * env);
            }
            if (!VaultUtils.isServer && Main.rand.NextBool(3)) {
                float yNorm = Main.rand.NextFloat(-1f, 1f);
                Vector2 pos = Projectile.Center + new Vector2(SwayOffset(yNorm) + Main.rand.NextFloat(-40f, 40f), yNorm * VeilHalfHeight);
                PRTLoader.NewParticle<PRT_EmpressPetalDust>(pos, new Vector2(DriftSpeed * 0.4f, Main.rand.NextFloat(-0.7f, -0.2f)),
                    Main.hslToRgb(Main.rand.NextFloat(), 0.85f, 0.62f), Main.rand.NextFloat(0.4f, 0.75f))?.Configure(36, Phase % 1f);
            }
        }
    }

    public override bool? CanDamage() => Timer > GraceTime && Timer < LifeFrames - FadeOut ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
        float yNorm = MathHelper.Clamp((targetHitbox.Center.Y - Projectile.Center.Y) / VeilHalfHeight, -1f, 1f);
        float coreX = Projectile.Center.X + SwayOffset(yNorm);
        return Math.Abs(targetHitbox.Center.X - coreX) < CoreHalfWidth + targetHitbox.Width * 0.5f
            && Math.Abs(targetHitbox.Center.Y - Projectile.Center.Y) < VeilHalfHeight * 0.78f;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) {
        target.AddBuff(BuffID.Confused, 60);
    }

    public override bool PreDraw(ref Color lightColor) => false;

    void IEmpressPrimitive.DrawPrimitives() {
        float env = Envelope();
        if (env <= 0.01f) {
            return;
        }
        Effect effect = EmpressAssets.AuroraShader.Value;
        Texture2D noise = EmpressAssets.PerlinNoise.Value;

        GraphicsDevice device = Main.graphics.GraphicsDevice;
        BlendState origBlend = device.BlendState;
        RasterizerState origRaster = device.RasterizerState;
        device.BlendState = BlendState.Additive;
        device.RasterizerState = RasterizerState.CullNone;

        effect.Parameters["transformMatrix"]?.SetValue(VaultUtils.GetTransfromMatrix());
        effect.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
        effect.Parameters["uIntensity"]?.SetValue(env);
        effect.Parameters["uPhase"]?.SetValue(Phase);
        effect.Parameters["uSwayTime"]?.SetValue(Timer * 0.016f + Phase);
        effect.Parameters["uCoreRatio"]?.SetValue(CoreHalfWidth / VisualHalfWidth);
        device.Textures[1] = noise;
        device.SamplerStates[1] = SamplerState.LinearWrap;

        Vector2 top = Projectile.Center - new Vector2(0f, VeilHalfHeight);
        Vector2 bottom = Projectile.Center + new Vector2(0f, VeilHalfHeight);

        VertexPositionColorTexture[] verts = new VertexPositionColorTexture[4];
        verts[0] = new VertexPositionColorTexture((top - new Vector2(VisualHalfWidth, 0f)).ToVector3(), Color.White, new Vector2(0f, 0f));
        verts[1] = new VertexPositionColorTexture((top + new Vector2(VisualHalfWidth, 0f)).ToVector3(), Color.White, new Vector2(1f, 0f));
        verts[2] = new VertexPositionColorTexture((bottom - new Vector2(VisualHalfWidth, 0f)).ToVector3(), Color.White, new Vector2(0f, 1f));
        verts[3] = new VertexPositionColorTexture((bottom + new Vector2(VisualHalfWidth, 0f)).ToVector3(), Color.White, new Vector2(1f, 1f));
        foreach (EffectPass pass in effect.CurrentTechnique.Passes) {
            pass.Apply();
            device.DrawUserPrimitives(PrimitiveType.TriangleStrip, verts, 0, 2);
        }

        device.BlendState = origBlend;
        device.RasterizerState = origRaster;
    }
}
