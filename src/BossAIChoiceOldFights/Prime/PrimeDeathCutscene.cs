// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/PrimeDeathPerformancePlayer.cs at commit 6e4c39c766.

using InnoVault.Cinematics;
using Terraria;

namespace BossAIChoiceOldFights.Prime;

/// <summary>
/// The camera of the death scene. It has no clock of its own but follows the one of the head. InnoVault gives the camera back when
/// the clip stops, and <see cref="Follow"/> stops it as soon as there is no reason for it any more.
/// </summary>
internal sealed class PrimeDeathCutscene : CutsceneClip<NPC>
{
    // Somebody who is farther away than this is not part of the fight and keeps their own camera.
    const float Range = 6000f;

    static int _clock;

    public override int Priority => 100;

    /// <summary>Starts, continues or stops the scene for the player of this computer. For each update of the fight, and once with null after it.</summary>
    internal static void Follow(HeadPrimeAI head)
    {
        if (Main.dedServ)
            return;

        bool playing = CutsceneDirector.CurrentClip is PrimeDeathCutscene;
        if (head is { InDeathPerformance: true, CurrentDeathPhase: not PrimeDeathPhase.Done }
            && Main.LocalPlayer.Alives() && Main.LocalPlayer.Distance(head.npc.Center) < Range)
        {
            _clock = head.DeathTimer;
            if (!playing)
                CutsceneDirector.Play<PrimeDeathCutscene, NPC>(head.npc, restartSameClip: false);
        }
        else if (playing)
        {
            CutsceneDirector.Stop();
        }
    }

    internal static void Shake(float intensity, int duration)
    {
        if (!Main.dedServ && CutsceneDirector.CurrentClip is PrimeDeathCutscene && OtherMods.ScreenMayShake)
            CutsceneDirector.Shake(Vector2.Zero, intensity, 0.9f, duration);
    }

    protected override void BuildTimeline(CutsceneTimeline timeline)
    {
        timeline.UseClock(_ => _clock);

        // Closer and closer until the roar. Only the last explosion shows everything again.
        Add(0, PrimeDeathState.PhaseFakeDeathEnd, 0f, 0.045f, 1f, 1.3f, 0.03f, CutsceneEase.CubicOut);
        Add(PrimeDeathState.PhaseFakeDeathEnd, PrimeDeathState.PhaseSummonEnd, 20f, 0.05f, 1.3f, 1.45f, 0.045f);
        Add(PrimeDeathState.PhaseSummonEnd, PrimeDeathState.PhaseLungeEnd, 45f, 0.07f, 1.45f, 1.6f, 0.05f);
        Add(PrimeDeathState.PhaseLungeEnd, PrimeDeathState.PhaseDragEnd, PrimeDeathState.DeathLiftDistance * 0.5f, 0.08f, 1.6f, 1.8f, 0.055f);
        Add(PrimeDeathState.PhaseDragEnd, PrimeDeathState.PhaseRoarEnd, PrimeDeathState.DeathLiftDistance * 0.45f, 0.1f, 1.8f, 2.1f, 0.07f);
        Add(PrimeDeathState.PhaseRoarEnd, PrimeDeathState.PhaseFinaleEnd, PrimeDeathState.DeathLiftDistance * 0.25f, 0.06f, 2.1f, 1.4f, 0.05f, CutsceneEase.CubicOut);

        timeline.Add(new InputLockTrack(0, PrimeDeathState.PhaseFinaleEnd,
            CutsceneInputLockFlags.Movement | CutsceneInputLockFlags.Jump | CutsceneInputLockFlags.UseItem));

        void Add(int start, int end, float below, float speed, float fromZoom, float toZoom, float zoomSpeed, CutsceneEase ease = CutsceneEase.QuadInOut)
        {
            timeline.Add(CameraFocusTrack.Follow(start, end - start, HeadCenter, new Vector2(0f, below), speed));
            timeline.Add(new CameraZoomTrack(start, end - start, fromZoom, toZoom, zoomSpeed, ease));
        }
    }

    static Vector2 HeadCenter(CutsceneContext context) =>
        context.TryGetSubject<NPC>(out var head) && head.active ? head.Center : context.PlayerCenter;
}
