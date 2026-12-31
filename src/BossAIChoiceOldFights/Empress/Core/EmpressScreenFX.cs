// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Core/EmpressScreenFX.cs at commit 0d48d1651f.

using System;

namespace BossAIChoiceOldFights.Empress.Core;

/// <summary>The pulse and the colours over the screen, for the player of this computer.</summary>
internal static class EmpressScreenFX
{
    internal static float PulseIntensity { get; private set; }
    internal static int PulseAge { get; private set; }
    internal static int PulseLife { get; private set; }
    internal static Vector2 PulseWorldCenter { get; private set; }
    internal static bool PulseActive => PulseAge < PulseLife && PulseIntensity > 0.01f;

    internal static float AmbientGrade { get; private set; }
    private static float ambientTarget;

    public static bool HasAny => PulseActive || AmbientGrade > 0.012f;

    public static void PushPrismPulse(Vector2 worldCenter, float intensity = 1f, int lifeFrames = 34) {
        if (VaultUtils.isServer) {
            return;
        }
        float remain = PulseActive ? PulseIntensity * (1f - PulseAge / (float)PulseLife) : 0f;
        if (intensity < remain) {
            return;
        }
        PulseIntensity = MathHelper.Clamp(intensity, 0f, 1f);
        PulseWorldCenter = worldCenter;
        PulseAge = 0;
        PulseLife = Math.Max(lifeFrames, 10);
    }

    public static void DeclareAmbient(float grade) {
        if (VaultUtils.isServer) {
            return;
        }
        ambientTarget = MathHelper.Clamp(grade, 0f, 1f);
    }

    /// <summary>Once in each update of the game. The old code did this when it drew, so it was faster on fast screens.</summary>
    public static void Update() {
        if (PulseAge < PulseLife) {
            PulseAge++;
        }
        AmbientGrade = MathHelper.Lerp(AmbientGrade, ambientTarget, 0.06f);
        ambientTarget = ambientTarget < 0.005f ? 0f : ambientTarget * 0.92f;
        if (AmbientGrade < 0.01f && ambientTarget <= 0f) {
            AmbientGrade = 0f;
        }
    }

    /// <summary>For the next world.</summary>
    public static void Clear() {
        PulseIntensity = 0f;
        PulseAge = PulseLife = 0;
        AmbientGrade = 0f;
        ambientTarget = 0f;
    }
}
