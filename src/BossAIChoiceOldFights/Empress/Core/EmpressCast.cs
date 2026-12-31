// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Core/EmpressCast.cs at commit 0d48d1651f.

using Terraria;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Empress.Core;

/// <summary>Calls her projectiles, only where the game runs: in a single game and on a server.</summary>
internal static class EmpressCast
{
    private static bool Authority => !VaultUtils.isClient;

    public static void Bolt(NPC npc, Vector2 pos, Vector2 vel, int damage, int mode, float hue, float param = 0f) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), pos, vel,
            ModContent.ProjectileType<EmpressPrismBolt>(), damage, 0f, Main.myPlayer, mode, hue % 1f, param);
    }

    public static void Lance(NPC npc, Vector2 pos, float angle, int damage, float hue, int telegraph) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), pos, Vector2.Zero,
            ModContent.ProjectileType<EmpressLance>(), damage, 0f, Main.myPlayer, angle, hue % 1f, telegraph);
    }

    public static void Blade(NPC npc, Vector2 pos, int hover, int damage, float hue, int targetIndex) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), pos, Vector2.Zero,
            ModContent.ProjectileType<EmpressBlade>(), damage, 0f, Main.myPlayer, hover, hue % 1f, targetIndex);
    }

    public static void Sunray(NPC npc, float baseAngle, float sweep, int damage) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, Vector2.Zero,
            ModContent.ProjectileType<EmpressSunray>(), damage, 0f, Main.myPlayer, baseAngle, npc.whoAmI, sweep);
    }

    public static void Petal(NPC npc, Vector2 pos, Vector2 vel, int damage, float curve, float hue, float gain = 1f) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), pos, vel,
            ModContent.ProjectileType<EmpressPetal>(), damage, 0f, Main.myPlayer, curve, hue % 1f, gain);
    }

    public static void Aurora(NPC npc, Vector2 pos, float phase, float drift, int life, int damage) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), pos, Vector2.Zero,
            ModContent.ProjectileType<EmpressAuroraVeil>(), damage, 0f, Main.myPlayer, phase, drift, life);
    }

    public static void SnareSigil(NPC npc, Vector2 pos, int closure, float radius, float hue) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), pos, Vector2.Zero,
            ModContent.ProjectileType<EmpressSnareSigil>(), 0, 0f, Main.myPlayer, closure, hue % 1f, radius);
    }

    public static void LightBind(NPC npc, Vector2 pos, int victim, int life, float hue) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), pos, Vector2.Zero,
            ModContent.ProjectileType<EmpressLightBind>(), 0, 0f, Main.myPlayer, victim, life, hue % 1f);
    }

    public static void KillLightBind(int victim) {
        if (!Authority) {
            return;
        }
        int type = ModContent.ProjectileType<EmpressLightBind>();
        for (int i = 0; i < Main.maxProjectiles; i++) {
            Projectile p = Main.projectile[i];
            if (p.active && p.type == type && (int)p.ai[0] == victim) {
                p.Kill();
            }
        }
    }

    public static void Radiance(NPC npc, Vector2 pos, float radius, int life, float hue) {
        if (!Authority) {
            return;
        }
        Projectile.NewProjectile(npc.GetSource_FromAI(), pos, Vector2.Zero,
            ModContent.ProjectileType<EmpressRadiance>(), 0, 0f, Main.myPlayer, radius, life, hue % 1f);
    }

    /// <summary>Everything of hers that hurts or catches. Light that is only there to be seen stays.</summary>
    public static void ClearHostileProjectiles() {
        if (!Authority) {
            return;
        }
        string ours = typeof(EmpressPrismBolt).Namespace;
        int sigil = ModContent.ProjectileType<EmpressSnareSigil>();
        foreach (var p in Main.ActiveProjectiles) {
            if ((p.hostile || p.type == sigil) && p.ModProjectile?.GetType().Namespace == ours) {
                p.Kill();
            }
        }
    }
}
