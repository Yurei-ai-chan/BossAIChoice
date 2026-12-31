// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimeDespawnState.cs at commit 6e4c39c766.

using Terraria;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>All targets are dead or far away: he gets his life back and is gone with a flash.</summary>
[VaultState((int)PrimeStateIndex.Despawn, typeof(PrimeStateContext))]
internal class PrimeDespawnState : PrimeStateBase
{
    public override string StateName => "Despawn";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.Despawn;

    private const int DespawnTime = 60;

    public override void OnEnter(PrimeStateContext context) {
        base.OnEnter(context);

        // He won against somebody with a Coin Gun.
        if (context.DespawnFromCoinFury) {
            for (int i = 0; i < 5; i++) {
                PrimeTexts.Say(PrimeTexts.CoinGun, Color.Red);
            }
        }
        context.DespawnFromCoinFury = false;
    }

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        npc.damage = 0;
        npc.dontTakeDamage = true;
        npc.velocity = Vector2.Zero;
        context.FrameMode = 0;

        int addNum = (npc.lifeMax - npc.life) / DespawnTime;
        npc.life = System.Math.Min(npc.life + addNum, npc.lifeMax);

        Timer++;
        if (Timer >= DespawnTime) {
            if (!VaultUtils.isServer) {
                context.Owner.SpawnHouengEffect();
            }
            if (!VaultUtils.isClient) {
                npc.active = false;
                npc.netUpdate = true;
            }
        }
        return null;
    }
}
