// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/Core/IPrimeArmState.cs at commit 6e4c39c766.

using InnoVault.StateMachines;
using Terraria;

namespace BossAIChoiceOldFights.Prime.Core;

/// <summary>The states of the arms. The number goes to the clients in npc.ai[2]. 100: laser, 200: cannon, 300: saw, 400: vice.</summary>
internal enum PrimeArmStateIndex : int
{
    LaserAim = 100,
    LaserRapidFire = 101,
    LaserChargedShot = 102,
    LaserRing = 103,
    CannonBombard = 200,
    CannonSpread = 201,
    SawIdle = 300,
    SawSpinUp = 301,
    SawDash = 302,
    SawOrbit = 303,
    SawDrill = 304,
    SawRecovery = 305,
    ViceIdle = 400,
    ViceWindUp = 401,
    ViceStrike = 402,
    ViceRecovery = 403,
    ViceCombo = 404,
    ViceReturn = 405,
}

/// <summary>A state of an arm. Only the server changes the state, the clients follow.</summary>
internal abstract class PrimeArmStateBase : VaultState<PrimeArmStateContext>, IVaultState<PrimeArmStateContext>
{
    public override int StateId => (int)StateIndex;
    public abstract override string StateName { get; }
    public abstract PrimeArmStateIndex StateIndex { get; }

    public virtual void OnEnter(PrimeArmStateContext context) {
        Timer = 0;
        Counter = 0;
    }

    public abstract PrimeArmStateBase OnUpdate(PrimeArmStateContext context);

    public virtual void OnExit(PrimeArmStateContext context) { }

    public sealed override void OnEnter(VaultStateMachine<PrimeArmStateContext> machine, PrimeArmStateContext ctx) {
        OnEnter(ctx);
    }

    public sealed override IVaultState<PrimeArmStateContext> OnUpdate(VaultStateMachine<PrimeArmStateContext> machine, PrimeArmStateContext ctx) {
        return OnUpdate(ctx);
    }

    public sealed override void OnExit(VaultStateMachine<PrimeArmStateContext> machine, PrimeArmStateContext ctx) {
        OnExit(ctx);
    }

    /// <summary>Pulls the arm to a point like a spring</summary>
    protected static void SpringMove(PrimeArmStateContext ctx, Vector2 target, float speedMult,
        float stiffness = 0.17f, float damping = 0.83f, float maxSpeed = 29f) {
        Vector2 toTarget = target - ctx.Npc.Center;
        Vector2 velocity = ctx.SpringVelocity;
        velocity += toTarget * stiffness * speedMult;
        velocity *= damping;
        if (velocity.LengthSquared() > maxSpeed * maxSpeed) {
            velocity = velocity.SafeNormalize(Vector2.Zero) * maxSpeed;
        }
        ctx.SpringVelocity = velocity;
        ctx.Npc.velocity = velocity;
    }

    /// <summary>Turns by at most this much, the short way</summary>
    protected static void ServoRotate(NPC npc, float targetRotation, float maxStep) {
        float diff = MathHelper.WrapAngle(targetRotation - npc.rotation);
        npc.rotation += MathHelper.Clamp(diff, -maxStep, maxStep);
    }

    /// <summary>Points the tool at a point. It looks down when the rotation is 0.</summary>
    protected static void ServoAimAt(NPC npc, Vector2 worldTarget, float maxStep) {
        float targetRotation = (worldTarget - npc.Center).ToRotation() - MathHelper.PiOver2;
        ServoRotate(npc, targetRotation, maxStep);
    }

    /// <summary>Aims at the target, with a jitter after a shot</summary>
    protected static void SmoothAim(PrimeArmStateContext ctx, float smoothness) {
        NPC npc = ctx.Npc;
        Vector2 toPlayer = ctx.Target.Center - npc.Center;
        ctx.AimDirection = Vector2.Lerp(ctx.AimDirection, toPlayer.SafeNormalize(Vector2.UnitX), smoothness);
        if (ctx.AimDirection == Vector2.Zero) {
            ctx.AimDirection = Vector2.UnitX;
        }

        float targetRotation = ctx.AimDirection.ToRotation() - MathHelper.PiOver2;
        if (ctx.RecoilIntensity > 1f) {
            float jitter = (float)System.Math.Sin(Main.GameUpdateCount * 0.83f + npc.whoAmI) * 0.1f;
            targetRotation += jitter * (ctx.RecoilIntensity / 10f);
        }
        ServoRotate(npc, targetRotation, smoothness * 1.2f);
    }

    /// <summary>Stays in a box beside the head. Faster when other arms are gone.</summary>
    protected static void AnchoredFollow(PrimeArmStateContext ctx, float anchorYTop, float anchorYBottom,
        float anchorXLeft, float anchorXRight) {
        NPC npc = ctx.Npc;
        NPC head = ctx.Head;

        float acceleration = ctx.BossRush ? 0.6f
            : ctx.Death ? (ctx.MasterMode ? 0.375f : 0.3f)
            : (ctx.MasterMode ? 0.3125f : 0.25f);
        float accelerationMult = 1f;
        int missing = ctx.MissingPartnerCount;
        acceleration += missing * 0.025f;
        if (missing > 0) {
            accelerationMult += 0.5f;
        }
        if (ctx.MasterMode) {
            acceleration *= accelerationMult;
        }

        if (ctx.RecoilIntensity > 0.5f) {
            npc.velocity -= ctx.AimDirection * (ctx.RecoilIntensity * 0.3f);
        }

        float topVelocity = acceleration * 100f;
        float deceleration = ctx.MasterMode ? 0.6f : 0.8f;

        if (npc.position.Y > head.position.Y + anchorYTop) {
            if (npc.velocity.Y > 0f) {
                npc.velocity.Y *= deceleration;
            }
            npc.velocity.Y -= acceleration;
            if (npc.velocity.Y > topVelocity) {
                npc.velocity.Y = topVelocity;
            }
        }
        else if (npc.position.Y < head.position.Y + anchorYBottom) {
            if (npc.velocity.Y < 0f) {
                npc.velocity.Y *= deceleration;
            }
            npc.velocity.Y += acceleration;
            if (npc.velocity.Y < -topVelocity) {
                npc.velocity.Y = -topVelocity;
            }
        }

        if (npc.Center.X > head.Center.X + anchorXRight) {
            if (npc.velocity.X > 0f) {
                npc.velocity.X *= deceleration;
            }
            npc.velocity.X -= acceleration;
            if (npc.velocity.X > topVelocity) {
                npc.velocity.X = topVelocity;
            }
        }
        if (npc.Center.X < head.Center.X + anchorXLeft) {
            if (npc.velocity.X < 0f) {
                npc.velocity.X *= deceleration;
            }
            npc.velocity.X += acceleration;
            if (npc.velocity.X < -topVelocity) {
                npc.velocity.X = -topVelocity;
            }
        }
    }

    /// <summary>How far the arm is from its place beside the head</summary>
    protected static float IdleAnchorDistance(PrimeArmStateContext ctx) {
        Vector2 anchor = ctx.Head.Center + new Vector2(-200f * ctx.Side, 230f - ctx.Head.height * 0.5f);
        return ctx.Npc.Distance(anchor);
    }

    protected static int ScaleDamage(int damage) => HeadPrimeAI.SetMultiplier(damage);
}
