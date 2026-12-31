// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimeLaserWallState.cs at commit 6e4c39c766.

using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>Two walls of guided rockets cross the screen, one from below and one from the left. Everybody can fly without end meanwhile (with Calamity).</summary>
[VaultState((int)PrimeStateIndex.LaserWall, typeof(PrimeStateContext))]
internal class PrimeLaserWallState : PrimeStateBase
{
    public override string StateName => "LaserWall";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.LaserWall;

    private const int WallTick = 30;
    private const int StateDuration = 150;
    private const int WallShootNum = 40;

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        npc.damage = 0;
        context.FrameMode = 2;

        Vector2 anchor = context.Target.Center + new Vector2(0, -320);
        npc.velocity = Vector2.Lerp(npc.velocity, (anchor - npc.Center) * 0.035f, 0.2f);
        LeanByVelocity(npc);

        if (Timer < WallTick) {
            context.SetChargeState(3, Timer / (float)WallTick);
        }

        if (Timer == WallTick) {
            context.ResetChargeState();
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.3f }, npc.Center);
            }
            if (!VaultUtils.isClient) {
                npc.TargetClosest();
                SpawnWalls(context);
                npc.netUpdate = true;
            }
        }

        // The wall is to be dodged, not to be outrun with the flight time that is left.
        if (!VaultUtils.isServer) {
            foreach (Player p in Main.player) {
                if (p.dead || !p.active) {
                    continue;
                }
                OtherMods.GiveInfiniteFlight(p);
            }
        }

        Timer++;
        if (Timer >= StateDuration) {
            npc.damage = npc.defDamage * 2;
            if (!VaultUtils.isClient) {
                return new PrimeRageHoverState();
            }
        }
        return null;
    }

    private void SpawnWalls(PrimeStateContext context) {
        NPC npc = context.Npc;
        Vector2 origin = context.Target.Center;
        int damage = ScaleDamage(HeadPrimeAI.ProjectileDamage(npc));
        const int spacing = 200;
        int half = spacing * WallShootNum / -2;

        for (int i = 0; i < WallShootNum; i++) {
            Vector2 spawnPos = origin + new Vector2(half + spacing * i, 1800);
            Vector2 velocity = new Vector2(0, -6);
            Projectile.NewProjectile(npc.GetSource_FromAI(), spawnPos, velocity,
                ModContent.ProjectileType<PrimeCannonOnSpan>(), damage, 0f,
                Main.myPlayer, -1, -1, velocity.ToRotation());
        }
        for (int i = 0; i < WallShootNum; i++) {
            Vector2 spawnPos = origin + new Vector2(-1800, half + spacing * i);
            Vector2 velocity = new Vector2(6, 0);
            Projectile.NewProjectile(npc.GetSource_FromAI(), spawnPos, velocity,
                ModContent.ProjectileType<PrimeCannonOnSpan>(), damage, 0f,
                Main.myPlayer, -1, -1, velocity.ToRotation());
        }
    }
}
