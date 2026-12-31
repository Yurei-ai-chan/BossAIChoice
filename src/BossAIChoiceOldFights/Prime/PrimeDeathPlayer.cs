// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/PrimeDeathPerformancePlayer.cs at commit 6e4c39c766.

using Terraria;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime;

/// <summary>
/// The player whom Skeletron Prime catches in his death scene. In every update it is asked again whether a head of ours holds them
/// now. As soon as it does not, nothing is done to them: there is nothing that would have to be released.
/// </summary>
internal sealed class PrimeDeathPlayer : ModPlayer
{
    Vector2? _dragStart;

    // Not called while the player is dead.
    public override void PostUpdate()
    {
        if (!PrimeFight.IsOn || Player.whoAmI != Main.myPlayer)
            return;

        var head = PrimeFight.FindHead();
        if (head is not { InDeathPerformance: true } || head.DeathTargetIndex != Player.whoAmI)
        {
            _dragStart = null;
            return;
        }

        switch (head.CurrentDeathPhase)
        {
            case PrimeDeathPhase.Drag:
                _dragStart ??= Player.Center;
                float progress = (head.DeathTimer - PrimeDeathState.PhaseLungeEnd) / (float)(PrimeDeathState.PhaseDragEnd - PrimeDeathState.PhaseLungeEnd);
                Hold(Vector2.Lerp(_dragStart.Value, head.DeathLiftPoint, MathHelper.SmoothStep(0f, 1f, progress)));
                return;

            case PrimeDeathPhase.Roar:
                Hold(head.DeathLiftPoint);
                break;

            // The explosion throws them away.
            case PrimeDeathPhase.Finale when head.DeathTimer == PrimeDeathState.PhaseRoarEnd:
                Player.velocity = (Player.Center - head.npc.Center).SafeNormalize(Vector2.UnitY) * 24f;
                break;
        }
        _dragStart = null;
    }

    public override void UpdateDead() => _dragStart = null;

    void Hold(Vector2 center)
    {
        Player.Center = center;
        Player.velocity = Vector2.Zero;
        Player.fallStart = (int)(Player.position.Y / 16f);
        Player.gravity = 0f;
        Player.immune = true;
        if (Player.immuneTime < 2)
            Player.immuneTime = 2;
    }
}
