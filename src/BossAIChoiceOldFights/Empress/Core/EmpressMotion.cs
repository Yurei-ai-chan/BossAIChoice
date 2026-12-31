// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Core/EmpressMotion.cs at commit 0d48d1651f.

using InnoVault.Cinematics;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Graphics.CameraModifiers;

namespace BossAIChoiceOldFights.Empress.Core;

/// <summary>How she moves, and the small lights around her.</summary>
internal static class EmpressMotion
{
    public static Color Prism(float hue, float lum = 0.62f) => Main.hslToRgb(hue % 1f, 1f, lum);

    public static Color FormPrism(float hue, float dayBlend, float lum = 0.62f) {
        Color night = Prism(hue, lum);
        Color day = Color.Lerp(Prism(hue, 0.78f), new Color(255, 244, 214), 0.35f);
        return Color.Lerp(night, day, MathHelper.Clamp(dayBlend, 0f, 1f));
    }

    public static void SpringGlide(NPC npc, Vector2 target, float stiffness = 0.016f, float damping = 0.085f, float maxSpeed = 26f) {
        npc.velocity += (target - npc.Center) * stiffness;
        npc.velocity *= 1f - damping;
        if (npc.velocity.Length() > maxSpeed) {
            npc.velocity = npc.velocity.SafeNormalize(Vector2.Zero) * maxSpeed;
        }
    }

    /// <param name="clock">In updates. The old code took the time of the computer, which is another one for each player.</param>
    public static Vector2 Breathing(float clock, float seed, float amplitude = 12f) {
        float t = clock * 0.03f + seed;
        return new Vector2((float)Math.Sin(t * 0.63f) * amplitude * 0.5f, (float)Math.Sin(t) * amplitude);
    }

    public static Vector2 ReelBack(Vector2 awayDir, float progress, float maxDist = 220f) {
        float p = MathHelper.Clamp(progress, 0f, 1f);
        return awayDir * (float)Math.Pow(p, 8) * maxDist;
    }

    public static void PrismStep(NPC npc, Vector2 newCenter) {
        Vector2 oldCenter = npc.Center;
        npc.Center = newCenter;
        if (VaultUtils.isServer) {
            return;
        }
        for (int i = 0; i < 14; i++) {
            float hue = i / 14f;
            PRTLoader.NewParticle<PRT_EmpressSpark>(oldCenter + Main.rand.NextVector2Circular(38f, 52f),
                Main.rand.NextVector2Circular(4f, 4f), Prism(hue), Main.rand.NextFloat(0.8f, 1.3f))?.Configure(24, hue);
            PRTLoader.NewParticle<PRT_EmpressSpark>(newCenter + Main.rand.NextVector2Circular(38f, 52f),
                Main.rand.NextVector2Circular(2f, 2f), Prism(hue, 0.75f), Main.rand.NextFloat(0.7f, 1.1f))?.Configure(20, hue);
        }
        PRTLoader.NewParticle<PRT_EmpressRipple>(oldCenter, Vector2.Zero, Color.White, 0.8f)?.Configure(18, Main.rand.NextFloat());
        PRTLoader.NewParticle<PRT_EmpressRipple>(newCenter, Vector2.Zero, Color.White, 1.1f)?.Configure(22, Main.rand.NextFloat());
    }

    public static void Shake(Vector2 worldPos, float strength, int frames) {
        if (VaultUtils.isServer || !OtherMods.ScreenMayShake) {
            return;
        }
        float dist = Main.LocalPlayer.Distance(worldPos);
        if (dist > 1600f) {
            return;
        }
        float fade = MathHelper.Clamp(1f - dist / 1600f, 0.2f, 1f);
        PunchCameraModifier modifier = new(worldPos, Main.rand.NextVector2Unit(), strength * fade, 8f, frames, 1400f, "BrutalEmpress");
        Main.instance.CameraModifiers.Add(modifier);
    }

    public static void CinematicShake(Vector2 worldPos, float strength, int frames) {
        if (VaultUtils.isServer || !OtherMods.ScreenMayShake) {
            return;
        }
        if (CutsceneDirector.CurrentClip is EmpressDeathCutscene or EmpressGrabCutscene) {
            CutsceneDirector.Shake(Vector2.Zero, strength, 0.9f, frames);
            return;
        }
        Shake(worldPos, strength, frames);
    }

    public static void HandChargeDust(Vector2 hand, float progress, float dayBlend) {
        if (VaultUtils.isServer || progress <= 0.02f) {
            return;
        }
        if (progress > 0.72f) {
            return;
        }
        if (!Main.rand.NextBool(2)) {
            return;
        }
        float hue = Main.rand.NextFloat();
        Vector2 spawn = hand + Main.rand.NextVector2CircularEdge(90f, 90f) * (0.5f + progress * 0.5f);
        Vector2 vel = (hand - spawn) * 0.09f;
        PRTLoader.NewParticle<PRT_EmpressSpark>(spawn, vel, FormPrism(hue, dayBlend, 0.7f),
            Main.rand.NextFloat(0.6f, 1f))?.Configure(16, hue);
    }

    public static void AmbientGlow(NPC npc, float dayBlend) {
        if (VaultUtils.isServer || !Main.rand.NextBool(6)) {
            return;
        }
        float hue = Main.rand.NextFloat();
        PRTLoader.NewParticle<PRT_EmpressPetalDust>(npc.Center + Main.rand.NextVector2Circular(60f, 70f),
            new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(-0.9f, -0.2f)),
            FormPrism(hue, dayBlend, 0.68f), Main.rand.NextFloat(0.5f, 0.9f))?.Configure(46, hue);
    }
}
