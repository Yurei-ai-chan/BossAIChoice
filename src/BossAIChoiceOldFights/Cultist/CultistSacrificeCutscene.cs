// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/CultistSacrificeCutscene.cs at commit b1e67bdfad.

using InnoVault.Cinematics;
using Terraria;

namespace BossAIChoiceOldFights.Cultist;

/// <summary>
/// The camera of the grab, only for the player who is held. It has no clock of its own but follows the one of the grab. InnoVault gives
/// the camera and the controls back when the clip stops, and <see cref="Follow"/> stops it as soon as nobody holds this player any more.
/// </summary>
internal sealed class CultistSacrificeCutscene : CutsceneClip<NPC>
{
    // The clip begins when the seal has closed.
    private const int Offset = CultistSacrificeGrabState.SealCloseEnd;
    private const int LiftTick = CultistSacrificeGrabState.LiftEnd - Offset;
    private const int Beat1Tick = CultistSacrificeGrabState.Beat1Hit - Offset;
    private const int Beat2Tick = CultistSacrificeGrabState.Beat2Hit - Offset;
    private const int ChargeTick = CultistSacrificeGrabState.FinaleChargeStart - Offset;
    private const int FinaleTick = CultistSacrificeGrabState.FinaleHit - Offset;
    private const int LaunchTick = CultistSacrificeGrabState.Launch - Offset;
    private const int TotalTick = CultistSacrificeGrabState.ReleaseEnd - Offset;

    private static int clock;

    public override int Priority => 90;

    /// <summary>Starts, continues or stops the clip for the player of this computer.</summary>
    /// <param name="holder">The cultist who holds this player now, or null.</param>
    internal static void Follow(CultistBossAI holder) {
        if (Main.dedServ) {
            return;
        }
        bool playing = CutsceneDirector.CurrentClip is CultistSacrificeCutscene;
        if (holder != null) {
            clock = holder.StateTimer - Offset;
            if (!playing) {
                CutsceneDirector.Play<CultistSacrificeCutscene, NPC>(holder.npc, restartSameClip: false);
            }
        }
        else if (playing) {
            CutsceneDirector.Stop();
        }
    }

    protected override void BuildTimeline(CutsceneTimeline timeline) {
        timeline.UseClock(_ => clock);
        timeline.Duration = TotalTick;

        timeline
            .Add(CameraFocusTrack.Follow(0, LaunchTick, SealFocus, new Vector2(0f, -10f), 0.09f))
            .Add(CameraFocusTrack.Follow(LaunchTick, TotalTick - LaunchTick,
                context => context.PlayerCenter, Vector2.Zero, 0.07f));

        timeline
            .Add(new CameraZoomTrack(0, LiftTick, 1f, 1.3f, 0.05f, CutsceneEase.CubicOut))
            .Add(new CameraZoomTrack(LiftTick, ChargeTick - LiftTick, 1.3f, 1.38f, 0.03f))
            .Add(new CameraZoomTrack(ChargeTick, FinaleTick - ChargeTick, 1.38f, 1.52f, 0.045f))
            .Add(new CameraZoomTrack(FinaleTick, TotalTick - FinaleTick, 1.52f, 1.08f, 0.05f, CutsceneEase.CubicOut));

        AddShake(1, 7f, 0.88f, 14);
        AddShake(Beat1Tick, 6f, 0.9f, 10);
        AddShake(Beat2Tick, 6f, 0.9f, 10);
        AddShake(FinaleTick, 12f, 0.9f, 20);

        timeline.Add(new InputLockTrack(0, LaunchTick, CutsceneInputLockFlags.All));

        void AddShake(int tick, float strength, float decay, int duration) {
            timeline.AddEvent(tick, _ => {
                if (OtherMods.ScreenMayShake) {
                    CutsceneDirector.Shake(Vector2.Zero, strength, decay, duration);
                }
            });
        }
    }

    private static Vector2 SealFocus(CutsceneContext context) {
        return context.TryGetSubject(out NPC npc) && npc.active && npc.TryGetOverride(out CultistBossAI boss)
            ? CultistSacrificeGrabState.SealCenter(boss.Context, boss.StateTimer)
            : context.PlayerCenter;
    }
}
