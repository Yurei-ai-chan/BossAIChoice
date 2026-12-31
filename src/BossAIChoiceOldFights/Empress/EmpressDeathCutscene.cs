// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/EmpressDeathCutscene.cs at commit 0d48d1651f.

using InnoVault.Cinematics;
using InnoVault.GameSystem;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Empress;

/// <summary>The camera of the death scene, for every player nearby. It works as <see cref="EmpressGrabCutscene"/>.</summary>
internal sealed class EmpressDeathCutscene : CutsceneClip<NPC>
{
    // Whoever is farther away does not look at it.
    private const float SeenFrom = 2600f;

    private static int clock;

    public override int Priority => 100;

    /// <summary>Starts, continues or stops the clip for the player of this computer.</summary>
    /// <param name="dying">The Empress whose death scene it is, or null.</param>
    internal static void Follow(EmpressOfLightAI dying) {
        if (Main.dedServ) {
            return;
        }
        bool playing = CutsceneDirector.CurrentClip is EmpressDeathCutscene;
        if (dying != null) {
            clock = dying.StateTimer;
            if (!playing && Main.LocalPlayer.Alives() && Main.LocalPlayer.Distance(dying.npc.Center) < SeenFrom) {
                CutsceneDirector.Play<EmpressDeathCutscene, NPC>(dying.npc, restartSameClip: false);
            }
        }
        else if (playing) {
            CutsceneDirector.Stop();
        }
    }

    protected override void BuildTimeline(CutsceneTimeline timeline) {
        timeline.UseClock(_ => clock);
        timeline.Duration = EmpressDeathState.TotalTime;

        int ascendLen = EmpressDeathState.AscendEnd - EmpressDeathState.StaggerEnd;
        int gatherLen = EmpressDeathState.GatherEnd - EmpressDeathState.AscendEnd;
        int dissolveLen = EmpressDeathState.TotalTime - EmpressDeathState.GatherEnd;

        timeline
            .Add(CameraFocusTrack.Follow(0, EmpressDeathState.StaggerEnd,
                BossCenter, new Vector2(0f, 10f), 0.05f))
            .Add(CameraFocusTrack.Follow(EmpressDeathState.StaggerEnd, ascendLen,
                BossCenter, new Vector2(0f, 40f), 0.06f))
            .Add(CameraFocusTrack.Follow(EmpressDeathState.AscendEnd, gatherLen,
                BossCenter, Vector2.Zero, 0.085f))
            .Add(CameraFocusTrack.Follow(EmpressDeathState.GatherEnd, dissolveLen,
                BossCenter, new Vector2(0f, -20f), 0.05f));

        timeline
            .Add(new CameraZoomTrack(0, EmpressDeathState.StaggerEnd, 1f, 1.25f, 0.035f, CutsceneEase.CubicOut))
            .Add(new CameraZoomTrack(EmpressDeathState.StaggerEnd, ascendLen, 1.25f, 1.35f, 0.045f))
            .Add(new CameraZoomTrack(EmpressDeathState.AscendEnd, gatherLen, 1.35f, 1.5f, 0.06f))
            .Add(new CameraZoomTrack(EmpressDeathState.GatherEnd, dissolveLen, 1.5f, 1.1f, 0.045f, CutsceneEase.CubicOut));

        timeline.Add(new InputLockTrack(0, EmpressDeathState.TotalTime,
            CutsceneInputLockFlags.Movement | CutsceneInputLockFlags.Jump | CutsceneInputLockFlags.UseItem));
    }

    private static Vector2 BossCenter(CutsceneContext context)
        => context.TryGetSubject(out NPC boss) && boss.active ? boss.Center : context.PlayerCenter;
}
