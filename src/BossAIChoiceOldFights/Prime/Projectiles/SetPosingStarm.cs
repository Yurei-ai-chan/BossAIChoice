// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/Projectiles/Boss/SkeletronPrime/SetPosingStarm.cs at commit 6e4c39c766.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.Projectiles;

/// <summary>
/// The middle of the storm. It calls two huge Destroyers, draws a ring of probes that gets smaller, and burns everybody outside of
/// the ring. At the end it puts Skeletron Prime into its middle and scatters probes that shoot.
/// </summary>
internal class SetPosingStarm : ModProjectile
{
    // Never drawn. The game wants a picture for each projectile.
    public override string Texture => $"Terraria/Images/NPC_{NPCID.Probe}";
    private const int Duration = 380;
    private const float StartRadius = 5000;
    private const float EndRadius = 1200;
    /// <summary>The radius of the ring</summary>
    private float modeings = StartRadius;
    /// <summary>How red the screen is for somebody outside</summary>
    private float sengs;
    private float drawTime;
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 99999;
    public override void SetDefaults() {
        Projectile.width = 10;
        Projectile.height = 10;
        Projectile.hostile = true;
        Projectile.scale = 1f;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Duration;
        Projectile.alpha = 0;
        Projectile.netImportant = true; // so that somebody who joins now gets it too
        sengs = 0;
    }

    public override bool? CanDamage() => false;

    public override void AI() {
        // Somebody who has joined in the middle of it is late: his game gets it some time before it lets anything move. So the server
        // tells its age again and again, and the rest follows from that.
        if (VaultUtils.isClient) {
            Projectile.timeLeft = Math.Max(Duration - (int)Projectile.ai[0], 1);
            modeings = Math.Max(StartRadius - 15 * Projectile.ai[0], EndRadius);
        }
        else if (Projectile.ai[0] > 0 && Projectile.ai[0] % 60 == 0) {
            Projectile.netUpdate = true;
        }

        if (Projectile.ai[0] == 0) {
            int worm = ModContent.ProjectileType<Mechanicalworm>();
            foreach (var p in Main.projectile) {
                if (!p.active) {
                    continue;
                }
                // The worms of the server can be here before the first update of this one.
                if (p.hostile && p.type != Type && p.type != worm) {
                    p.timeLeft = 2;
                    p.Kill();
                }
            }

            // In the old mod each client made its own worms and sent them to all others.
            if (!VaultUtils.isClient) {
                Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center + new Vector2(-2200, 0)
                        , new Vector2(53, 0), worm, Projectile.damage, 2, -1);
                Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center + new Vector2(0, 2200)
                    , new Vector2(0, -53), worm, Projectile.damage, 2, -1);

                Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center
                    , new Vector2(0, 10), ModContent.ProjectileType<CrossPrediction>(), Projectile.damage, 2, -1);
            }
        }

        if (Projectile.ai[0] % 15 == 0 && Projectile.ai[0] > 45 && Projectile.ai[0] <= 365) {
            Vector2 pos = Projectile.Center;
            for (int i = 0; i < 4; i++) {
                float rot1 = MathHelper.PiOver2 * i;
                Vector2 vr = rot1.ToRotationVector2();
                for (int j = 0; j < 23; j++) {
                    PRTLoader.NewParticle<PRT_SparkAlpha>(pos, vr * (0.1f + j * 0.34f), Color.Red, 0.1f + j * 0.34f).Configure(false, 13);
                }
            }
        }

        if (Projectile.timeLeft <= 30) {
            modeings = EndRadius * (Projectile.timeLeft / 30f);
        }
        else {
            if (modeings > EndRadius) {
                modeings -= 15;
            }
            foreach (var p in Main.player) {
                if (!p.active) {
                    continue;
                }

                if (!VaultUtils.isServer && !p.dead) {
                    OtherMods.GiveInfiniteFlight(p);
                }

                if (p.Distance(Projectile.Center) > modeings) {
                    p.AddBuff(OverhaulAssets.HellburnType, 2);
                    // Each client does this for all players, so nobody has to send it.
                    p.HealEffect(-1, false);
                }
            }
        }

        if (Main.LocalPlayer.Distance(Projectile.Center) > modeings && Projectile.timeLeft > 30) {
            if (sengs < 1f) {
                sengs += 0.02f;
            }
        }
        else {
            if (sengs > 0f) {
                sengs -= 0.02f;
            }
        }

        Projectile.ai[0]++;
    }

    public override void OnKill(int timeLeft) {
        NPC boss = Main.npc[(int)Projectile.ai[1]];
        // He does not come back when he is already leaving.
        if (boss.type == NPCID.SkeletronPrime && boss.active && !HeadPrimeAI.IsDespawnState(boss)) {
            SoundEngine.PlaySound(SoundID.Item78 with { Pitch = 1.24f });

            boss.Center = Projectile.Center;
            boss.damage = 0;

            Take(PrimeFight.Cannon, NPCID.PrimeCannon);
            Take(PrimeFight.Vice, NPCID.PrimeVice);
            Take(PrimeFight.Saw, NPCID.PrimeSaw);
            Take(PrimeFight.Laser, NPCID.PrimeLaser);

            if (!VaultUtils.isServer) {
                for (int i = 0; i < 333; i++) {
                    PRTLoader.NewParticle<PRT_Light>(Projectile.Center + VaultUtils.RandVr(0, boss.width)
                        , new Vector2(0, -3), Color.Red, Main.rand.Next(1, 3)).Configure(62);
                }
            }

            if (!VaultUtils.isClient) {
                float maxProjSanShootNum = 28;
                if (OtherMods.InfernumMode) {
                    maxProjSanShootNum += 4;
                }
                if (OtherMods.BossRush) {
                    maxProjSanShootNum += 4;
                }

                int type = ModContent.ProjectileType<Probe>();
                for (int i = 0; i < maxProjSanShootNum; i++) {
                    Vector2 ver = (MathHelper.TwoPi / maxProjSanShootNum * i).ToRotationVector2() * (maxProjSanShootNum / -2 + i);
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, ver
                            , type, Projectile.damage, 0f, Main.myPlayer, 0, Main.rand.Next(30, 60));
                }

                // The head sees this and pauses (PrimeTeleportRecoverState).
                if (boss.TryGetOverride<HeadPrimeAI>(out var head)) {
                    head.ai[PrimeAiSlots.OverrideTeleportTimer] = 180;
                    boss.netUpdate = true;
                }
            }
        }
    }

    private void Take(int arm, int type) {
        if (PrimeFacts.IsAlive(arm, type)) {
            Main.npc[arm].Center = Projectile.Center;
        }
    }

    public override bool PreDraw(ref Color lightColor) => false;

    public override void PostDraw(Color lightColor) {
        Texture2D mainValue = OverhaulAssets.Probe.Value;
        Vector2 orig = Projectile.Center - Main.screenPosition;
        for (int i = 0; i < 33; i++) {
            float rot = MathHelper.TwoPi / 33f * i + Projectile.ai[0] * 0.03f;
            Vector2 drawPos = orig + rot.ToRotationVector2() * modeings;
            float rot2 = drawPos.To(Main.LocalPlayer.Center - Main.screenPosition).ToRotation();
            Main.EntitySpriteDraw(mainValue, drawPos, null, Color.White
            , rot2, mainValue.Size() / 2, 3, SpriteEffects.FlipHorizontally, 0);
        }

        drawTime++;
        Texture2D white = VaultAsset.placeholder2.Value;
        Effect shader = OverhaulAssets.StormHalo.Value;
        shader.Parameters["colorMult"]?.SetValue(11);
        shader.Parameters["time"]?.SetValue(drawTime * 0.1f);
        shader.Parameters["radius"]?.SetValue(modeings - 50);
        shader.Parameters["anchorPoint"]?.SetValue(Projectile.Center);
        shader.Parameters["screenPosition"]?.SetValue(Main.screenPosition);
        shader.Parameters["screenSize"]?.SetValue(Main.ScreenSize.ToVector2());
        shader.Parameters["playerPosition"]?.SetValue(Main.LocalPlayer.Center);
        shader.Parameters["maxOpacity"]?.SetValue(1f);
        shader.Parameters["isVmos"]?.SetValue(Projectile.timeLeft <= 30);
        shader.Parameters["projTime"]?.SetValue(Projectile.timeLeft);
        Main.spriteBatch.GraphicsDevice.Textures[1] = white;

        Main.spriteBatch.End();
        Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap
            , DepthStencilState.None, Main.Rasterizer, shader, Main.GameViewMatrix.TransformationMatrix);
        Rectangle rekt = new(Main.screenWidth / 2, Main.screenHeight / 2, Main.screenWidth, Main.screenHeight);
        Main.spriteBatch.Draw(white, rekt, null, default, 0f, white.Size() / 2, 0, 0f);
        Main.spriteBatch.End();
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None
            , Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

        Color fireColor = Color.DarkRed;
        Main.spriteBatch.Draw(white, new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), fireColor * sengs * 0.8f);
    }
}
