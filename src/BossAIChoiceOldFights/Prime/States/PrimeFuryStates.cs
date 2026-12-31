// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimeFuryStates.cs at commit 6e4c39c766.

using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>It is day: he hunts the target until it is night again or everybody is dead.</summary>
[VaultState((int)PrimeStateIndex.DayEnrage, typeof(PrimeStateContext))]
internal class PrimeDayEnrageState : PrimeStateBase
{
    public override string StateName => "DayEnrage";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.DayEnrage;

    public override void OnEnter(PrimeStateContext context) {
        base.OnEnter(context);
        if (!VaultUtils.isServer) {
            SoundEngine.PlaySound(SoundID.ForceRoar, context.Npc.Center);
        }
    }

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        context.FrameMode = 1;

        npc.damage = 1000;
        npc.defense = 9999;
        SpinRotation(npc);
        ChasePlayer(context);

        Timer++;
        if (!Main.IsItDay() && !VaultUtils.isClient) {
            npc.damage = npc.defDamage;
            return npc.ai[PrimeAiSlots.HeadPhase] >= PrimePhase.Rage
                ? new PrimeRageHoverState()
                : new PrimeCommandHoverState();
        }
        return null;
    }

    private static void ChasePlayer(PrimeStateContext context) {
        NPC npc = context.Npc;
        Vector2 toPlayer = context.Target.Center - npc.Center;
        float distance = toPlayer.Length();
        float speed = System.Math.Clamp(10f + distance / 100f, 8f, 32f);
        npc.velocity = toPlayer.SafeNormalize(Vector2.UnitY) * speed;
    }
}

/// <summary>Somebody holds a Coin Gun with platinum coins: he hunts them until they put it away.</summary>
[VaultState((int)PrimeStateIndex.CoinGunFury, typeof(PrimeStateContext))]
internal class PrimeCoinGunFuryState : PrimeStateBase
{
    public override string StateName => "CoinGunFury";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.CoinGunFury;

    public override void OnEnter(PrimeStateContext context) {
        base.OnEnter(context);
        if (!VaultUtils.isServer) {
            SoundStyle sound = OverhaulAssets.Enraged;
            SoundEngine.PlaySound(sound with { Pitch = -0.18f }, context.Npc.Center);
            SoundEngine.PlaySound(SoundID.ForceRoar, context.Npc.Center);
        }
    }

    /// <summary>Whether this player holds a Coin Gun that shoots platinum coins</summary>
    internal static bool IsProvoking(Player player) {
        if (player == null || !player.active || player.dead) {
            return false;
        }
        Item heldItem = player.GetItem();
        return heldItem.type == ItemID.CoinGun
            && player.GetShootState().AmmoTypes == ProjectileID.PlatinumCoin;
    }

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        context.FrameMode = 1;

        npc.damage = 999;
        npc.defense = 999;
        npc.ChasingBehavior(context.Target.Center, 33);
        npc.rotation += npc.velocity.X > 0 ? 0.42f : -0.42f;

        Timer++;
        if (!IsProvoking(context.Target) && !VaultUtils.isClient) {
            npc.damage = npc.defDamage;
            return npc.ai[PrimeAiSlots.HeadPhase] >= PrimePhase.Rage
                ? new PrimeRageHoverState()
                : new PrimeCommandHoverState();
        }
        return null;
    }
}
