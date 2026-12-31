// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Projectiles/CultistSigilProj.cs at commit b1e67bdfad.

using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.Projectiles;

/// <summary>A sigil that opens in the air and shoots at the nearest player.</summary>
/// <remarks>ai[0]: its element, [1]: how long it waits before the first shot, [2]: how many shots</remarks>
internal class CultistSigilProj : ModProjectile
{
    public override string Texture => CultistAssets.NoPicture;

    private const int GrowTime = 30;
    private const int ShotInterval = 26;
    private const int FadeTime = 22;

    private CultistElement Element => (CultistElement)(int)Projectile.ai[0];
    private int FireDelay => (int)Projectile.ai[1];
    private int ShotCount => Math.Max((int)Projectile.ai[2], 1);

    private float spin;

    public override void SetDefaults() {
        Projectile.width = Projectile.height = 60;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = GrowTime + 600;
    }

    private float GrowProgress => MathHelper.Clamp(Projectile.localAI[0] / GrowTime, 0f, 1f);

    public override void AI() {
        Projectile.localAI[0]++;
        float t = Projectile.localAI[0];
        spin += 0.03f + GrowProgress * 0.02f;

        int volleyEnd = GrowTime + FireDelay + ShotCount * ShotInterval;
        if (t > volleyEnd && Projectile.timeLeft > FadeTime) {
            Projectile.timeLeft = FadeTime;
        }

        if (t == 1 && !VaultUtils.isServer) {
            SoundEngine.PlaySound(SoundID.Item78 with { Volume = 0.55f, Pitch = 0.3f, MaxInstances = 5 }, Projectile.Center);
        }

        Player nearest = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
        if (nearest.Alives()) {
            Vector2 aim = (nearest.Center - Projectile.Center).SafeNormalize(Vector2.UnitY);
            Projectile.rotation = Projectile.rotation.AngleLerp(aim.ToRotation(), 0.1f);
        }

        if (!VaultUtils.isClient && t > GrowTime + FireDelay) {
            int shotTimer = (int)(t - GrowTime - FireDelay);
            if (shotTimer % ShotInterval == 0 && shotTimer / ShotInterval < ShotCount) {
                FireBolt(nearest);
            }
        }

        if (!VaultUtils.isServer && t > GrowTime + FireDelay) {
            int shotTimer = (int)(t - GrowTime - FireDelay);
            bool volleyActive = shotTimer / ShotInterval < ShotCount;
            if (shotTimer % ShotInterval == 0 && volleyActive) {
                CultistRenderHelper.CastBurst(Projectile.Center, Projectile.rotation.ToRotationVector2(), Element, 1.1f);
                SoundEngine.PlaySound(SoundID.Item72 with { Volume = 0.6f, Pitch = 0.15f, MaxInstances = 6 }, Projectile.Center);
                Projectile.localAI[1] = 1f;
            }
            int untilShot = ShotInterval - shotTimer % ShotInterval;
            if (volleyActive && untilShot <= 8 && Main.rand.NextBool(2)) {
                Vector2 start = Projectile.Center + Main.rand.NextVector2CircularEdge(80f, 80f);
                PRTLoader.NewParticle<PRT_CultistRune>(start, Vector2.Zero,
                    CultistPalette.Main(Element), Main.rand.NextFloat(0.5f, 0.9f))
                    ?.Configure(Projectile.Center, 0.3f, 8);
            }
        }
        Projectile.localAI[1] = Math.Max(Projectile.localAI[1] - 0.09f, 0f);

        if (!VaultUtils.isServer && Main.rand.NextBool(GrowProgress > 0.95f ? 7 : 3)) {
            CultistRenderHelper.ConvergeRunes(Projectile.Center, 110f, Element, 0.8f);
        }

        Lighting.AddLight(Projectile.Center, CultistPalette.Main(Element).ToVector3() * 0.6f * GrowProgress);
    }

    private void FireBolt(Player target) {
        if (!target.Alives()) {
            return;
        }
        Vector2 aim = (target.Center + target.velocity * 14f - Projectile.Center).SafeNormalize(Vector2.UnitY);
        int damage = Projectile.damage;
        var source = Projectile.GetSource_FromAI();
        switch (Element) {
            case CultistElement.Fire:
                Projectile.NewProjectile(source, Projectile.Center, aim * 6.4f,
                    ModContent.ProjectileType<CultistFireBolt>(), damage, 0f, Main.myPlayer, 0f, 0f);
                break;
            case CultistElement.Ice:
                Projectile.NewProjectile(source, Projectile.Center, aim,
                    ModContent.ProjectileType<CultistIceLance>(), damage, 0f, Main.myPlayer, 14f, 19f);
                break;
            default:
                Projectile.NewProjectile(source, Projectile.Center, aim * 7.4f,
                    ModContent.ProjectileType<CultistArcSpark>(), damage, 0f, Main.myPlayer,
                    (float)CultistElement.Thunder, 0f);
                break;
        }
    }

    public override bool PreDraw(ref Color lightColor) {
        float fade = Projectile.timeLeft < FadeTime ? Projectile.timeLeft / (float)FadeTime : 1f;
        float flash = 0f;
        float chargeOrb = 0f;
        float t = Projectile.localAI[0];
        if (t > GrowTime + FireDelay) {
            int shotTimer = (int)(t - GrowTime - FireDelay);
            bool volleyActive = shotTimer / ShotInterval < ShotCount;
            int phase = shotTimer % ShotInterval;
            if (phase < 5) {
                flash = 1f - phase / 5f;
            }
            int untilShot = ShotInterval - phase;
            if (volleyActive && untilShot <= 8) {
                chargeOrb = 1f - untilShot / 8f;
            }
        }

        float recoil = Projectile.localAI[1];
        Vector2 recoilOff = -Projectile.rotation.ToRotationVector2() * (recoil * 8f);
        float radius = 92f * (1f - 0.08f * recoil);

        CultistRenderHelper.DrawSigil(Main.spriteBatch, Projectile.Center + recoilOff, radius, Element,
            GrowProgress, spin, flash, 0f, fade);

        if (chargeOrb > 0.05f) {
            CultistRenderHelper.DrawElementCore(Main.spriteBatch, Projectile.Center + recoilOff, Element,
                0.2f + 0.35f * chargeOrb, chargeOrb, Projectile.localAI[0], Projectile.identity * 1.31f);
        }
        return false;
    }
}
