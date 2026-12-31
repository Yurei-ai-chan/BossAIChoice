// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Projectiles/CultistElementOrb.cs at commit b1e67bdfad.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.Projectiles;

/// <summary>One of the three balls that circle around him in the wheel, in the cataclysm and in his death scene. They only look like that: his state shoots from their places.</summary>
/// <remarks>ai[0]: its element, [1]: its place in the wheel, [2]: his place in Main.npc</remarks>
internal class CultistElementOrb : ModProjectile
{
    public override string Texture => CultistAssets.NoPicture;

    internal const float WheelMaxRadius = 260f;
    internal const int WheelGrowTime = 40;

    private CultistElement Element => (CultistElement)(int)Projectile.ai[0];
    private int OrbIndex => (int)Projectile.ai[1];

    private float age;
    private float charge;

    // localAI[0]: the flash after a shot, [1]: for how many updates it still swells before one. His state sets both.

    public override void SetDefaults() {
        Projectile.width = Projectile.height = 54;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 3600;
        // Also for somebody who joins now
        Projectile.netImportant = true;
    }

    /// <summary>They fly out a little too far and come back.</summary>
    internal static float WheelRadius(float orbAge) {
        float t = MathHelper.Clamp(orbAge / WheelGrowTime, 0f, 1f);
        float e = 1f - (float)(Math.Pow(2, -8 * t) * Math.Cos(t * 9.4));
        return WheelMaxRadius * MathHelper.Clamp(e, 0f, 1.12f);
    }

    /// <summary>They get faster for 300 updates.</summary>
    internal static float WheelAngle(int orbIndex, float orbAge) {
        const float w0 = 0.012f;
        const float w1 = 0.036f;
        const float rampTime = 300f;
        float angle;
        if (orbAge <= rampTime) {
            angle = w0 * orbAge + (w1 - w0) * orbAge * orbAge / (2f * rampTime);
        }
        else {
            float rampArea = w0 * rampTime + (w1 - w0) * rampTime * 0.5f;
            angle = rampArea + w1 * (orbAge - rampTime);
        }
        return orbIndex * MathHelper.TwoPi / 3f + angle - MathHelper.PiOver2;
    }

    internal static Vector2 WheelPos(Vector2 center, int orbIndex, float orbAge) {
        return center + WheelAngle(orbIndex, orbAge).ToRotationVector2() * WheelRadius(orbAge);
    }

    /// <summary>When his state calls them.</summary>
    private static int SpawnTime(CultistStateIndex state) => state switch {
        CultistStateIndex.ElementWheel => CultistElementWheelState.OrbSpawnMoment,
        CultistStateIndex.Cataclysm => CultistCataclysmState.OrbMoment,
        _ => CultistDeathState.OrbMoment,
    };

    private NPC Boss {
        get {
            int idx = (int)Projectile.ai[2];
            if (idx < 0 || idx >= Main.maxNPCs) {
                return null;
            }
            NPC boss = Main.npc[idx];
            return boss.active && boss.type == NPCID.CultistBoss ? boss : null;
        }
    }

    public override void AI() {
        NPC boss = Boss;
        if (boss == null) {
            Projectile.Kill();
            return;
        }

        // Somebody who joins now sees them where everybody does.
        if (age == 0f && VaultUtils.isClient && boss.TryGetOverride(out CultistBossAI bossAI)) {
            age = Math.Max(bossAI.StateTimer - SpawnTime((CultistStateIndex)(int)boss.ai[2]), 0);
        }
        age++;
        charge = MathHelper.Clamp(charge + 0.04f, 0f, 1f);

        if (Projectile.localAI[1] > 0f) {
            Projectile.localAI[1]--;
            if (!VaultUtils.isServer && Main.rand.NextBool(2)) {
                Vector2 start = Projectile.Center + Main.rand.NextVector2CircularEdge(66f, 66f);
                PRTLoader.NewParticle<PRT_CultistRune>(start, Vector2.Zero,
                    CultistPalette.Main(Element), Main.rand.NextFloat(0.5f, 0.9f))
                    ?.Configure(Projectile.Center, 0.28f, 10);
            }
        }
        if (Projectile.localAI[0] > 0f) {
            Projectile.localAI[0] = Math.Max(Projectile.localAI[0] - 0.12f, 0f);
        }

        CultistStateIndex bossState = (CultistStateIndex)(int)boss.ai[2];
        switch (bossState) {
            case CultistStateIndex.ElementWheel:
            case CultistStateIndex.Cataclysm:
                Projectile.Center = WheelPos(boss.Center, OrbIndex, age);
                Projectile.velocity = Vector2.Zero;
                break;
            case CultistStateIndex.Death: {
                float wobble = 1f + age * 0.004f;
                float r = 130f + (float)Math.Sin(age * 0.11f + OrbIndex * 2.1f) * 46f * wobble;
                float a = OrbIndex * MathHelper.TwoPi / 3f + age * (0.05f + age * 0.0001f);
                Projectile.Center = boss.Center + a.ToRotationVector2() * r;
                Projectile.velocity = Vector2.Zero;
                break;
            }
            default:
                Projectile.Kill();
                return;
        }

        if (!VaultUtils.isServer && Main.rand.NextBool(5)) {
            CultistRenderHelper.SpawnElementMote(Projectile.Center, Main.rand.NextVector2Circular(1.2f, 1.2f),
                Element, Main.rand.NextFloat(0.5f, 0.9f), Main.rand.Next(12, 22));
        }
        Lighting.AddLight(Projectile.Center, CultistPalette.Main(Element).ToVector3() * 0.8f * charge);
    }

    public override void OnKill(int timeLeft) {
        if (!VaultUtils.isServer) {
            CultistRenderHelper.ElementImpact(Projectile.Center, Element, 1.2f);
        }
    }

    public override bool PreDraw(ref Color lightColor) {
        SpriteBatch sb = Main.spriteBatch;
        float seed = Projectile.identity * 0.77f;

        NPC boss = Boss;
        if (boss != null) {
            CultistStateIndex bossState = (CultistStateIndex)(int)boss.ai[2];
            if (bossState is CultistStateIndex.ElementWheel or CultistStateIndex.Cataclysm) {
                for (int i = 2; i >= 1; i--) {
                    Vector2 ghost = WheelPos(boss.Center, OrbIndex, age - i * 3.5f);
                    CultistRenderHelper.DrawElementCore(sb, ghost, Element,
                        0.8f - i * 0.1f, charge * (0.3f / i), age - i * 3.5f, seed);
                }
            }
        }

        float swell = Projectile.localAI[1] > 0f ? 1f - Projectile.localAI[1] / 10f : 0f;
        float flash = Projectile.localAI[0];
        float scale = (0.55f + 0.45f * charge) * (1f + 0.28f * swell - 0.12f * flash);

        CultistRenderHelper.DrawOrb(sb, Projectile.Center, 34f * (1f + 0.2f * swell), Element,
            charge * 0.45f, flash * 0.6f, seed);
        CultistRenderHelper.DrawElementCore(sb, Projectile.Center, Element, scale, 1f, age, seed);
        return false;
    }
}
