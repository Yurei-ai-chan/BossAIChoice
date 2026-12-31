// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressConnectorState.cs at commit 0d48d1651f.

using System;
using Terraria;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>The moment between two attacks: she moves above her target, and the server chooses what comes next.</summary>
[VaultState((int)EmpressStateIndex.Connector, typeof(EmpressStateContext))]
internal class EmpressConnectorState : EmpressStateBase
{
    public override string StateName => "EmpressConnector";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.Connector;

    private int Duration => Context.Scaled(30);
    private EmpressStateContext Context;

    public override void OnEnter(EmpressStateContext context) {
        base.OnEnter(context);
        Context = context;
    }

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        Context = context;
        NPC npc = context.Npc;
        Player target = context.Target;
        Timer++;

        context.Pose = EmpressPose.Idle;
        context.PoseTimer = 0f;

        if (target.Alives()) {
            Vector2 dest = target.Center + new Vector2(0f, -380f);
            if (npc.Distance(dest) > 200f) {
                dest -= npc.DirectionTo(dest) * 100f;
            }
            Vector2 toDest = dest - npc.Center;
            float lerpValue = Utils.GetLerpValue(100f, 600f, toDest.Length(), clamped: true);
            float speed = Math.Min(toDest.Length(), context.IsDeathMode ? 24f : 21f);
            Vector2 desired = Vector2.Lerp(toDest.SafeNormalize(Vector2.Zero) * speed, toDest / 6f, lerpValue);
            npc.velocity = Vector2.Lerp(npc.velocity, desired, 0.2f);
        }
        else {
            npc.velocity *= 0.92f;
        }

        EmpressMotion.AmbientGlow(npc, context.DayFormBlend);

        if (Timer < Duration) {
            return null;
        }

        if (VaultUtils.isClient) {
            return null;
        }

        return PickNext(context, npc, target);
    }

    private IEmpressState PickNext(EmpressStateContext context, NPC npc, Player target) {
        if (IsTooFar(npc, target)) {
            // The target went home, but others may still be fighting.
            npc.TargetClosest();
            target = Main.player[npc.target];
            if (IsTooFar(npc, target)) {
                return new EmpressDespawnState();
            }
            context.Target = target;
        }

        if (!context.IsSecondPhase && EmpressNumbers.IsTransitionDue(npc.life, npc.lifeMax)) {
            return new EmpressPhaseTransitionState();
        }

        if (context.IsSecondPhase && !context.OverdriveUsed && EmpressNumbers.IsOverdriveDue(npc.life, npc.lifeMax, context.IsDeathMode)) {
            return new EmpressPrismOverdriveState();
        }

        EmpressStateIndex pick = EmpressOrder.Attack(context.IsSecondPhase, context.AttackCounter);
        context.AttackCounter++;

        if (pick != EmpressStateIndex.RadiantDance && pick != EmpressStateIndex.EverlastingBloom) {
            int side = target.Center.X > npc.Center.X ? 1 : -1;
            npc.velocity = npc.DirectionFrom(target.Center).SafeNormalize(Vector2.Zero)
                .RotatedBy(MathHelper.PiOver2 * side) * 19f;
        }

        return CreateState(pick);
    }

    private static bool IsTooFar(NPC npc, Player target) => !target.Alives() || npc.Distance(target.Center) > EmpressNumbers.LeavesAt;

    internal static IEmpressState CreateState(EmpressStateIndex index) {
        return index switch {
            EmpressStateIndex.PrismRings => new EmpressPrismRingsState(),
            EmpressStateIndex.LanceGrid => new EmpressLanceGridState(),
            EmpressStateIndex.SwordRain => new EmpressSwordRainState(),
            EmpressStateIndex.RadiantDance => new EmpressRadiantDanceState(),
            EmpressStateIndex.ConvergingCage => new EmpressConvergingCageState(),
            EmpressStateIndex.InterferenceWeave => new EmpressInterferenceWeaveState(),
            EmpressStateIndex.CrescentDash => new EmpressCrescentDashState(),
            EmpressStateIndex.EverlastingBloom => new EmpressEverlastingBloomState(),
            EmpressStateIndex.PrismOverdrive => new EmpressPrismOverdriveState(),
            _ => new EmpressConnectorState(),
        };
    }
}
