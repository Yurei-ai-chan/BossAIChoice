// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimeTeleportRecoverState.cs at commit 6e4c39c766.

using Terraria;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>After the storm: he floats up slowly with his arms close to him and does no damage. A pause for everybody.</summary>
[VaultState((int)PrimeStateIndex.TeleportRecover, typeof(PrimeStateContext))]
internal class PrimeTeleportRecoverState : PrimeStateBase
{
    public override string StateName => "TeleportRecover";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.TeleportRecover;

    public override void OnEnter(PrimeStateContext context) {
        base.OnEnter(context);
        context.Npc.velocity = new Vector2(0, -6);
    }

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        npc.damage = 0;
        context.FrameMode = 0;

        if (Timer < 30) {
            npc.velocity *= 0.98f;
        }
        else {
            npc.ChasingBehavior(context.Target.Center + new Vector2(0, -300), 20);
        }
        LeanByVelocity(npc);

        Timer++;
        if (context.TeleportTimer > 0) {
            context.TeleportTimer--;
        }

        if (context.TeleportTimer <= 0) {
            npc.damage = npc.defDamage * (context.NoArm ? 2 : 1);
            if (!VaultUtils.isClient) {
                return npc.ai[PrimeAiSlots.HeadPhase] >= PrimePhase.Rage
                    ? new PrimeRageHoverState()
                    : new PrimeCommandHoverState();
            }
        }
        return null;
    }
}
