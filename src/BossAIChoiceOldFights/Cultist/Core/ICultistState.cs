// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Core/ICultistState.cs at commit b1e67bdfad.

using System;
using Terraria;

namespace BossAIChoiceOldFights.Cultist.Core;

/// <summary>His states, as they are in npc.ai[2]</summary>
internal enum CultistStateIndex : int
{
    Intro = 0,
    Weave = 1,
    ElementBarrage = 2,
    SigilVolley = 3,
    MirrorBlink = 4,
    ElementWheel = 5,
    AncientAssault = 6,
    GrandRitual = 7,
    PhaseTransition = 8,
    Cataclysm = 9,
    Despawn = 10,
    Death = 11,
    SacrificeGrab = 12,
}

internal interface ICultistState : IVaultState<CultistStateContext>
{
    CultistStateIndex StateIndex { get; }
    void OnEnter(CultistStateContext context);
    ICultistState OnUpdate(CultistStateContext context);
    void OnExit(CultistStateContext context);
}

internal abstract class CultistStateBase : VaultState<CultistStateContext>, ICultistState
{
    // A client counts by itself. Messages take a moment, so a small difference is normal.
    private const int ToleratedDifference = 10;

    public override int StateId => (int)StateIndex;
    public abstract override string StateName { get; }
    public abstract CultistStateIndex StateIndex { get; }

    public virtual void OnEnter(CultistStateContext context) {
        // Somebody who joins now goes on where the server is.
        Timer = VaultUtils.isClient ? context.StateClock : 0;
        Counter = 0;
    }

    /// <summary>For a client that is too far away from the server, after a pause of one of them for example.</summary>
    internal void FollowServer(int clock) {
        if (Math.Abs(Timer - clock) > ToleratedDifference) {
            Timer = clock;
        }
    }

    public abstract ICultistState OnUpdate(CultistStateContext context);

    public virtual void OnExit(CultistStateContext context) {
        context.SkipDefaultHover = false;
    }

    public override void OnEnter(VaultStateMachine<CultistStateContext> machine, CultistStateContext ctx) {
        OnEnter(ctx);
    }

    public override IVaultState<CultistStateContext> OnUpdate(VaultStateMachine<CultistStateContext> machine, CultistStateContext ctx) {
        return OnUpdate(ctx);
    }

    public override void OnExit(VaultStateMachine<CultistStateContext> machine, CultistStateContext ctx) {
        OnExit(ctx);
    }

    protected static void SetHover(CultistStateContext context, Vector2 anchor) {
        context.HoverAnchor = anchor;
    }

    protected static void FaceTarget(CultistStateContext context) {
        NPC npc = context.Npc;
        if (context.Target == null) {
            return;
        }
        int sign = Math.Sign(context.Target.Center.X - npc.Center.X);
        if (sign != 0) {
            npc.direction = npc.spriteDirection = sign;
        }
    }

    protected static Vector2 HandPos(NPC npc) {
        return npc.Center + new Vector2(npc.direction * 30f, 12f);
    }

    protected static Vector2 AimWithLead(NPC npc, Player player, float lead = 16f) {
        Vector2 vec = player.Center + player.velocity * lead - npc.Center;
        return vec.SafeNormalize(new Vector2(npc.direction, 0f));
    }

    /// <summary>The game multiplies the damage of hostile projectiles again.</summary>
    protected static int ProjDamage(NPC npc, float normal, float expert) {
        bool angry = npc.TryGetOverride(out CultistBossAI boss) && boss.Context.Enraged;
        return CultistNumbers.ProjectileDamage(npc.GetAttackDamage_ForProjectiles(normal, expert), angry);
    }
}
