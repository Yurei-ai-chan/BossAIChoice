// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/Common/MechBossVisualState.cs at commit 6e4c39c766.

using System.Collections.Generic;
using Terraria;

namespace BossAIChoiceOldFights.Prime.Rendering;

/// <summary>How hot each boss looks now. An entry that is not renewed for five updates does not count any more.</summary>
internal static class MechBossVisualState
{
    private struct Entry
    {
        public MechBossVisualMode Mode;
        public float Intensity;
        public float Progress;
        public long Frame;
    }

    private static readonly Dictionary<int, Entry> _states = new();

    public static void Push(int controllerNpcId, MechBossVisualMode mode, float intensity, float progress = 0f) {
        _states[controllerNpcId] = new Entry {
            Mode = mode,
            Intensity = MathHelper.Clamp(intensity, 0f, 1f),
            Progress = MathHelper.Clamp(progress, 0f, 1f),
            Frame = Main.GameUpdateCount,
        };
    }

    public static (MechBossVisualMode mode, float intensity, float progress) Read(int controllerNpcId) {
        if (!_states.TryGetValue(controllerNpcId, out var e)) {
            return (MechBossVisualMode.Idle, 0f, 0f);
        }
        if (Main.GameUpdateCount - e.Frame > 5) {
            return (MechBossVisualMode.Idle, 0f, 0f);
        }
        return (e.Mode, e.Intensity, e.Progress);
    }

    public static void Clear() => _states.Clear();
}
