// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimeMechStormState.cs at commit 6e4c39c766.

using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>
/// Goes up, pulls in his arms and calls the storm: two huge Destroyers and a ring of probes (<see cref="SetPosingStarm"/>).
/// The Twins circle it and shoot. When the storm ends, it puts him into its middle and he goes on with <see cref="PrimeTeleportRecoverState"/>.
/// </summary>
[VaultState((int)PrimeStateIndex.MechStorm, typeof(PrimeStateContext))]
internal class PrimeMechStormState : PrimeStateBase
{
    public override string StateName => "MechStorm";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.MechStorm;

    private const int SummonTick = 30;

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        npc.damage = 0;
        context.FrameMode = 0;

        npc.ChasingBehavior(context.Target.Center + new Vector2(0, -300), 20);
        LeanByVelocity(npc);

        if (Timer == SummonTick && !VaultUtils.isClient
            && context.StormCount == 0
            && !NPC.AnyNPCs(NPCID.TheDestroyer)) {
            SoundEngine.PlaySound(SoundID.Roar, npc.Center);
            int damage = ScaleDamage(npc.defDamage / 3);
            Projectile.NewProjectile(npc.GetSource_FromAI(), context.Target.Center, Vector2.Zero,
                ModContent.ProjectileType<SetPosingStarm>(), damage, 2, -1, 0, npc.whoAmI);
            npc.netUpdate = true;
        }

        Timer++;

        // The storm is over, or could not be called.
        if (Timer > SummonTick + 30 && context.StormCount == 0 && !VaultUtils.isClient) {
            return new PrimeCommandHoverState();
        }
        return null;
    }
}
