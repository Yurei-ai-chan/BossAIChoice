// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Core/CultistScreenFX.cs at commit b1e67bdfad.

using System;
using Terraria;
using Terraria.Graphics.CameraModifiers;

namespace BossAIChoiceOldFights.Cultist.Core;

/// <summary>The veil over the screen, its flashes and the shaking, for the player of this computer. <see cref="CultistVeilRender"/> draws it.</summary>
internal static class CultistScreenFX
{
    internal static float VeilIntensity { get; private set; }
    internal static Vector2 VeilCenter { get; private set; }
    /// <summary>0 fire, 1 ice, 2 thunder, 3 fire again, and everything in between</summary>
    internal static float ElementBlend { get; private set; }
    /// <summary>How far the veil has cracked in the death scene</summary>
    internal static float BreakGrade { get; private set; }

    private static float veilTarget;
    private static float elementTarget;
    private static float breakTarget;
    private static bool declared;

    private static float flashIntensity;
    private static int flashAge;
    private static int flashLife = 1;

    /// <summary>For this update. When nobody asks for the veil any more it goes away slowly.</summary>
    public static void DeclareVeil(Vector2 worldCenter, float intensity, CultistElement element, float breakGrade = 0f) {
        if (VaultUtils.isServer) {
            return;
        }
        VeilCenter = worldCenter;
        veilTarget = MathHelper.Clamp(intensity, 0f, 1f);
        elementTarget = (int)element;
        breakTarget = MathHelper.Clamp(breakGrade, 0f, 1f);
        declared = true;
    }

    /// <summary>A weaker flash does not replace a stronger one.</summary>
    public static void PushFlash(float intensity, int lifeFrames) {
        if (VaultUtils.isServer) {
            return;
        }
        if (intensity < flashIntensity * (1f - flashAge / (float)flashLife)) {
            return;
        }
        flashIntensity = MathHelper.Clamp(intensity, 0f, 1f);
        flashAge = 0;
        flashLife = Math.Max(lifeFrames, 4);
    }

    public static void Punch(Vector2 pos, float strength, int frames, string id = "CultistFX") {
        if (VaultUtils.isServer || !OtherMods.ScreenMayShake) {
            return;
        }
        Main.instance.CameraModifiers.Add(new PunchCameraModifier(pos, Main.rand.NextVector2Unit(), strength, 8f, frames, 2600f, id));
    }

    /// <summary>Once in each update of the game. The old code did this when it drew, so the veil was faster on fast screens.</summary>
    public static void Update() {
        if (!declared) {
            veilTarget = 0f;
            breakTarget = 0f;
        }
        declared = false;

        float rate = veilTarget > VeilIntensity ? 0.08f : 0.03f;
        VeilIntensity = MathHelper.Lerp(VeilIntensity, veilTarget, rate);
        if (VeilIntensity < 0.004f) {
            VeilIntensity = 0f;
        }

        // The short way around
        float diff = elementTarget - ElementBlend;
        if (diff > 1.5f) {
            diff -= 3f;
        }
        else if (diff < -1.5f) {
            diff += 3f;
        }
        ElementBlend += diff * 0.06f;
        if (ElementBlend < 0f) {
            ElementBlend += 3f;
        }
        else if (ElementBlend >= 3f) {
            ElementBlend -= 3f;
        }

        BreakGrade = MathHelper.Lerp(BreakGrade, breakTarget, 0.05f);

        if (flashAge < flashLife) {
            flashAge++;
        }
    }

    public static float CurrentFlash() {
        if (flashAge >= flashLife) {
            return 0f;
        }
        float t = flashAge / (float)flashLife;
        return flashIntensity * (1f - t) * (1f - t);
    }

    public static bool HasAny => VeilIntensity > 0.004f || CurrentFlash() > 0.004f;

    /// <summary>For the next world.</summary>
    public static void Reset() {
        VeilIntensity = veilTarget = ElementBlend = elementTarget = BreakGrade = breakTarget = flashIntensity = 0f;
        VeilCenter = Vector2.Zero;
        declared = false;
        flashAge = 0;
        flashLife = 1;
    }
}
