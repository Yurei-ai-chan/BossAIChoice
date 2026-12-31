// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/Core/IPrimeState.cs at commit 6e4c39c766.

using InnoVault.StateMachines;
using Terraria;

namespace BossAIChoiceOldFights.Prime.Core;

/// <summary>The states of the head. The number goes to the clients in npc.ai[2].</summary>
internal enum PrimeStateIndex : int
{
    Intro = 0,
    CommandHover = 1,
    SpinDash = 2,
    MechStorm = 3,
    TeleportRecover = 4,
    PhaseTransition = 5,
    RageHover = 6,
    RageDash = 7,
    RadialBurst = 8,
    LaserWall = 9,
    DayEnrage = 10,
    CoinGunFury = 11,
    Despawn = 12,
    Death = 13,
}

internal interface IPrimeState : IVaultState<PrimeStateContext>
{
    PrimeStateIndex StateIndex { get; }
    void OnEnter(PrimeStateContext context);
    IPrimeState OnUpdate(PrimeStateContext context);
    void OnExit(PrimeStateContext context);
}

/// <summary>A state of the head. Only the server changes the state, the clients follow.</summary>
internal abstract class PrimeStateBase : VaultState<PrimeStateContext>, IPrimeState
{
    public override int StateId => (int)StateIndex;
    public abstract override string StateName { get; }
    public abstract PrimeStateIndex StateIndex { get; }

    public virtual void OnEnter(PrimeStateContext context) {
        Timer = 0;
        Counter = 0;
    }

    public abstract IPrimeState OnUpdate(PrimeStateContext context);

    public virtual void OnExit(PrimeStateContext context) {
        context.ResetChargeState();
    }

    public sealed override void OnEnter(VaultStateMachine<PrimeStateContext> machine, PrimeStateContext ctx) {
        OnEnter(ctx);
    }

    public sealed override IVaultState<PrimeStateContext> OnUpdate(VaultStateMachine<PrimeStateContext> machine, PrimeStateContext ctx) {
        return OnUpdate(ctx);
    }

    public sealed override void OnExit(VaultStateMachine<PrimeStateContext> machine, PrimeStateContext ctx) {
        OnExit(ctx);
    }

    /// <summary>Floats above the target. Below vOffset he goes up, above vThreshold he goes down.</summary>
    protected static void HoverMovement(PrimeStateContext ctx, float vAccel, float vMax,
        float hAccel, float hMax, float decel, int vOffset, int vThreshold) {
        NPC npc = ctx.Npc;
        Player target = ctx.Target;

        if (npc.position.Y > target.position.Y - vOffset) {
            if (npc.velocity.Y > 0f) {
                npc.velocity.Y *= decel;
            }
            npc.velocity.Y -= vAccel;
            if (npc.velocity.Y > vMax) {
                npc.velocity.Y = vMax;
            }
        }
        else if (npc.position.Y < target.position.Y - vThreshold) {
            if (npc.velocity.Y < 0f) {
                npc.velocity.Y *= decel;
            }
            npc.velocity.Y += vAccel;
            if (npc.velocity.Y < -vMax) {
                npc.velocity.Y = -vMax;
            }
        }

        if (npc.Center.X > target.Center.X + 100f) {
            if (npc.velocity.X > 0f) {
                npc.velocity.X *= decel;
            }
            npc.velocity.X -= hAccel;
            if (npc.velocity.X > hMax) {
                npc.velocity.X = hMax;
            }
        }
        if (npc.Center.X < target.Center.X - 100f) {
            if (npc.velocity.X < 0f) {
                npc.velocity.X *= decel;
            }
            npc.velocity.X += hAccel;
            if (npc.velocity.X < -hMax) {
                npc.velocity.X = -hMax;
            }
        }
    }

    protected static void LeanByVelocity(NPC npc) {
        npc.rotation = npc.rotation.AngleLerp(npc.velocity.X / 15f * 0.5f, 0.75f);
    }

    /// <summary>Leans like LeanByVelocity, for a head that is moved without velocity</summary>
    protected static void LeanTowards(NPC npc, Vector2 targetCenter) {
        Vector2 toTarget = npc.Center.To(targetCenter);
        npc.rotation = npc.rotation.AngleLerp(toTarget.X / 115f * 0.5f, 0.75f);
    }

    protected static void SpinRotation(NPC npc, float speed = 0.3f) {
        npc.rotation += npc.direction * speed;
    }

    protected static Vector2 DirectionToTarget(PrimeStateContext ctx) {
        return (ctx.Target.Center - ctx.Npc.Center).SafeNormalize(Vector2.UnitY);
    }

    protected static int ScaleDamage(int damage) => HeadPrimeAI.SetMultiplier(damage);
}
