// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimeCommandHoverState.cs at commit 6e4c39c766.

using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>Floats above the target and leaves the attacks to his arms. At the end he glows as a warning, then he dashes or calls the storm, in turn.</summary>
[VaultState((int)PrimeStateIndex.CommandHover, typeof(PrimeStateContext))]
internal class PrimeCommandHoverState : PrimeStateBase
{
    public override string StateName => "CommandHover";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.CommandHover;

    private const int TelegraphTime = 60;

    private int HoverDuration(PrimeStateContext ctx) {
        int duration = ctx.MasterMode ? 540 : 660;
        if (ctx.DeathMode) {
            duration -= 120;
        }
        if (ctx.BossRush) {
            duration -= 120;
        }
        return System.Math.Max(duration, 300);
    }

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        npc.damage = 0;
        context.FrameMode = 0;

        // A storm that is still there, after joining for example.
        if (context.StormCount > 0 && !VaultUtils.isClient) {
            return new PrimeMechStormState();
        }

        Movement(context);
        LeanByVelocity(npc);

        int duration = HoverDuration(context);

        int remaining = duration - Timer;
        if (remaining <= TelegraphTime) {
            context.SetChargeState(1, 1f - remaining / (float)TelegraphTime);
        }

        Timer++;
        if (Timer >= duration && !VaultUtils.isClient) {
            npc.TargetClosest();
            npc.netUpdate = true;
            return ChooseNextAttack(context);
        }
        return null;
    }

    /// <summary>Dash, storm, dash, storm. The storm needs one of the Twins and no real Destroyer. Without that it is a dash.</summary>
    private IPrimeState ChooseNextAttack(PrimeStateContext context) {
        bool wantStorm = context.AttackPhaseIndex % 2 == 1;
        context.AttackPhaseIndex++;

        if (wantStorm && !context.NoEye && context.StormCount == 0
            && !NPC.AnyNPCs(NPCID.TheDestroyer)) {
            return new PrimeMechStormState();
        }
        return new PrimeSpinDashState();
    }

    private void Movement(PrimeStateContext context) {
        float vAccel = 0.1f;
        float vMax = 2f;
        float hAccel = 0.1f;
        float hMax = 8f;
        float decel = Main.masterMode ? 0.94f : Main.expertMode ? 0.96f : 0.98f;

        if (Main.expertMode) {
            vAccel = Main.masterMode ? 0.04f : 0.03f;
            vMax = Main.masterMode ? 5f : 4f;
            hAccel = Main.masterMode ? 0.1f : 0.08f;
            hMax = Main.masterMode ? 10f : 9.5f;
            if (context.DeathMode) {
                vAccel += 0.01f;
                vMax += 0.3f;
                hAccel += 0.1f;
                hMax += 1f;
            }
            if (context.BossRush) {
                vAccel += 0.01f;
                vMax += 0.5f;
                hAccel += 0.1f;
                hMax += 1f;
            }
        }

        HoverMovement(context, vAccel, vMax, hAccel, hMax, decel, 200, 500);
    }
}
