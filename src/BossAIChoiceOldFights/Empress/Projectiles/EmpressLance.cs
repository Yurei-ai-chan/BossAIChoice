// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Projectiles/EmpressLance.cs at commit 0d48d1651f.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Empress.Projectiles;

/// <summary>Shows its lane and then flies along it. ai[0]: direction. ai[1]: colour. ai[2]: for how long it only shows the lane.</summary>
internal class EmpressLance : ModProjectile, IEmpressPrimitive
{
    public override string Texture => EmpressAssets.NoPicture;

    private const float FlySpeed = 40f;
    private const float SpearLength = 320f;
    private const float TelegraphLength = 2800f;
    private const int FlyLife = 86;

    private ref float Timer => ref Projectile.localAI[0];
    private float Angle => Projectile.ai[0];
    private float Hue => Projectile.ai[1];
    private int TelegraphTime => Math.Max((int)Projectile.ai[2], 12);

    private bool Launched => Timer >= TelegraphTime;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2400;

    public override void SetDefaults() {
        Projectile.width = Projectile.height = 24;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 600;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    public override void AI() {
        if (Timer == 0f) {
            Projectile.timeLeft = TelegraphTime + FlyLife;
            Projectile.rotation = Angle;
            Projectile.velocity = Vector2.Zero;
        }
        Timer++;

        if (!Launched) {
            Projectile.velocity = Vector2.Zero;
            Projectile.Opacity = MathHelper.Clamp(Timer / 14f, 0f, 1f);

            if (!VaultUtils.isServer && Timer > TelegraphTime - 4 && Main.rand.NextBool(2)) {
                Vector2 gather = Projectile.Center + Main.rand.NextVector2CircularEdge(60f, 60f);
                PRTLoader.NewParticle<PRT_EmpressSpark>(gather, (Projectile.Center - gather) * 0.16f,
                    Main.hslToRgb(Hue, 1f, 0.7f), Main.rand.NextFloat(0.6f, 1f))?.Configure(10, Hue);
            }
        }
        else {
            if (Timer == TelegraphTime + 1) {
                Projectile.velocity = Angle.ToRotationVector2() * FlySpeed;
                if (!VaultUtils.isServer) {
                    PRTLoader.NewParticle<PRT_EmpressRipple>(Projectile.Center, Vector2.Zero, Color.White, 0.62f)?
                        .Configure(14, Hue);
                    Vector2 fireDir = Angle.ToRotationVector2();
                    for (int i = 0; i < 5; i++) {
                        PRTLoader.NewParticle<PRT_EmpressSpark>(Projectile.Center,
                            fireDir * Main.rand.NextFloat(4f, 11f) + Main.rand.NextVector2Circular(2f, 2f),
                            Main.hslToRgb(Hue, 1f, 0.72f), Main.rand.NextFloat(0.7f, 1.1f))?.Configure(13, Hue);
                    }
                }
            }
            Projectile.Opacity = MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f);

            if (!VaultUtils.isServer && Main.rand.NextBool(3)) {
                PRTLoader.NewParticle<PRT_EmpressSpark>(
                    Projectile.Center - Angle.ToRotationVector2() * Main.rand.NextFloat(SpearLength * 0.6f),
                    Main.rand.NextVector2Circular(1.2f, 1.2f), Main.hslToRgb(Hue, 1f, 0.62f),
                    Main.rand.NextFloat(0.5f, 0.9f))?.Configure(14, Hue);
            }
        }

        Lighting.AddLight(Projectile.Center, Main.hslToRgb(Hue, 1f, 0.55f).ToVector3() * 0.5f * Projectile.Opacity);
    }

    public override void OnKill(int timeLeft) {
        if (VaultUtils.isServer || !Launched) {
            return;
        }
        Vector2 dir = Angle.ToRotationVector2();
        if (timeLeft > 4) {
            if (Main.rand.NextBool(2)) {
                PRTLoader.NewParticle<PRT_EmpressSpark>(Projectile.Center - dir * SpearLength * 0.3f,
                    VaultUtils.RandVr(1f, 3f), Main.hslToRgb(Hue, 1f, 0.62f),
                    Main.rand.NextFloat(0.5f, 0.8f))?.Configure(14, Hue);
            }
            return;
        }
        for (int i = 0; i < 6; i++) {
            float along = i / 6f;
            Vector2 pos = Projectile.Center - dir * SpearLength * along;
            PRTLoader.NewParticle<PRT_EmpressSpark>(pos,
                dir * (3f - along * 2.4f) + Main.rand.NextVector2Circular(1.6f, 1.6f),
                Main.hslToRgb((Hue + along * 0.12f) % 1f, 1f, 0.62f),
                Main.rand.NextFloat(0.5f, 0.9f))?.Configure(16, Hue);
        }
    }

    public override bool? CanDamage() => Launched ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
        if (!Launched) {
            return false;
        }
        float p = 0f;
        Vector2 dir = Angle.ToRotationVector2();
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Projectile.Center, Projectile.Center - dir * SpearLength, 22f, ref p);
    }

    public override bool PreDraw(ref Color lightColor) => false;

    void IEmpressPrimitive.DrawPrimitives() {
        Effect effect = EmpressAssets.LanceBeamShader.Value;

        GraphicsDevice device = Main.graphics.GraphicsDevice;
        BlendState origBlend = device.BlendState;
        RasterizerState origRaster = device.RasterizerState;
        device.BlendState = BlendState.Additive;
        device.RasterizerState = RasterizerState.CullNone;

        effect.Parameters["transformMatrix"]?.SetValue(VaultUtils.GetTransfromMatrix());
        effect.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
        effect.Parameters["uHue"]?.SetValue(Hue);

        Vector2 dir = Angle.ToRotationVector2();
        Vector2 perp = dir.RotatedBy(MathHelper.PiOver2);

        if (!Launched) {
            float progress = Timer / (float)TelegraphTime;
            effect.Parameters["uProgress"]?.SetValue(progress);
            effect.Parameters["uOpacity"]?.SetValue(Projectile.Opacity);
            float laneHalf = 26f;
            Vector2 start = Projectile.Center - dir * 200f;
            Vector2 end = Projectile.Center + dir * TelegraphLength;
            DrawQuad(device, effect, "TelegraphTech", start, end, perp, laneHalf);
        }
        else {
            effect.Parameters["uProgress"]?.SetValue(1f);
            effect.Parameters["uOpacity"]?.SetValue(Projectile.Opacity);
            float spearHalf = 46f;
            Vector2 tip = Projectile.Center + dir * 30f;
            Vector2 tail = Projectile.Center - dir * SpearLength;
            DrawQuad(device, effect, "LanceTech", tail, tip, perp, spearHalf);
        }

        device.BlendState = origBlend;
        device.RasterizerState = origRaster;
    }

    private static void DrawQuad(GraphicsDevice device, Effect effect, string technique,
        Vector2 tail, Vector2 head, Vector2 perp, float halfWidth) {
        EffectTechnique tech = effect.Techniques[technique];
        if (tech == null) {
            return;
        }
        effect.CurrentTechnique = tech;
        VertexPositionColorTexture[] verts = new VertexPositionColorTexture[4];
        verts[0] = new VertexPositionColorTexture((tail + perp * halfWidth).ToVector3(), Color.White, new Vector2(0f, 0f));
        verts[1] = new VertexPositionColorTexture((tail - perp * halfWidth).ToVector3(), Color.White, new Vector2(0f, 1f));
        verts[2] = new VertexPositionColorTexture((head + perp * halfWidth).ToVector3(), Color.White, new Vector2(1f, 0f));
        verts[3] = new VertexPositionColorTexture((head - perp * halfWidth).ToVector3(), Color.White, new Vector2(1f, 1f));
        foreach (EffectPass pass in tech.Passes) {
            pass.Apply();
            device.DrawUserPrimitives(PrimitiveType.TriangleStrip, verts, 0, 2);
        }
    }
}
