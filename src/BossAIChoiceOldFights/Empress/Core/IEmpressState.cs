// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Core/IEmpressState.cs at commit 0d48d1651f.

using System;
using Terraria;
using Terraria.Audio;

namespace BossAIChoiceOldFights.Empress.Core;

internal interface IEmpressState : IVaultState<EmpressStateContext>
{
    EmpressStateIndex StateIndex { get; }
    void OnEnter(EmpressStateContext context);
    IEmpressState OnUpdate(EmpressStateContext context);
    void OnExit(EmpressStateContext context);
}

internal abstract class EmpressStateBase : VaultState<EmpressStateContext>, IEmpressState
{
    public override int StateId => (int)StateIndex;
    public abstract override string StateName { get; }
    public abstract EmpressStateIndex StateIndex { get; }

    // A client counts by itself. Messages take a moment, so a small difference is normal.
    private const int ToleratedDifference = 10;

    public virtual void OnEnter(EmpressStateContext context) {
        Counter = 0;
        if (VaultUtils.isClient) {
            // Somebody who joins now goes on where the server is. The server also says how fast she is.
            Timer = context.StateClock;
            return;
        }
        Timer = 0;
        context.Tempo = EmpressNumbers.Tempo(context.DayEmpowered, context.IsDeathMode);
    }

    /// <summary>For a client that is too far away from the server, after a pause of one of them for example.</summary>
    internal void FollowServer(int clock) {
        if (Math.Abs(Timer - clock) > ToleratedDifference) {
            Timer = clock;
        }
    }

    public abstract IEmpressState OnUpdate(EmpressStateContext context);

    public virtual void OnExit(EmpressStateContext context) {
        context.ResetChargeState();
    }

    public override void OnEnter(VaultStateMachine<EmpressStateContext> machine, EmpressStateContext ctx) {
        OnEnter(ctx);
    }

    public override IVaultState<EmpressStateContext> OnUpdate(VaultStateMachine<EmpressStateContext> machine, EmpressStateContext ctx) {
        return OnUpdate(ctx);
    }

    public override void OnExit(VaultStateMachine<EmpressStateContext> machine, EmpressStateContext ctx) {
        OnExit(ctx);
    }

    protected static void GlideTo(NPC npc, Vector2 target, float stiffness = 0.016f, float damping = 0.085f, float maxSpeed = 26f) {
        EmpressMotion.SpringGlide(npc, target, stiffness, damping, maxSpeed);
    }

    protected static void PlayLocal(SoundStyle style, Vector2 pos) {
        if (!VaultUtils.isServer) {
            SoundEngine.PlaySound(style, pos);
        }
    }
}
