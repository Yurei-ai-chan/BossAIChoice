// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/Arms/PrimeCannonStates.cs at commit 6e4c39c766.

using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.States.Arms;

/// <summary>Shoots one guided rocket after another. While the laser fires fast, the cannon stays with this.</summary>
[VaultState((int)PrimeArmStateIndex.CannonBombard, typeof(PrimeArmStateContext))]
internal class CannonBombardState : PrimeArmStateBase
{
    public override string StateName => "CannonBombard";
    public override PrimeArmStateIndex StateIndex => PrimeArmStateIndex.CannonBombard;

    private float fireCooldown;
    private float modeTimer;

    public override PrimeArmStateBase OnUpdate(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        Follow(ctx);
        SmoothAim(ctx, 0.2f);

        if (!VaultUtils.isClient && !ctx.DontAttack) {
            fireCooldown += 1f + ctx.MissingPartnerCount * PrimeDirector.MissingHeavyLimbChargeBonus;

            float interval = 120f;
            if (ctx.Death) {
                interval -= 20;
            }
            if (ctx.MasterMode) {
                interval -= 20;
            }
            if (ctx.BossRush) {
                interval = 60;
            }

            if (fireCooldown >= interval) {
                fireCooldown = 0f;
                FireSingleRocket(ctx);
                npc.TargetClosest();
                npc.netUpdate = true;
            }
        }

        Timer++;
        return EvaluateModeSwitch(ctx, wantSpreadWhenFree: true);
    }

    /// <summary>Goes with the laser: one rocket at a time while that one fires fast, otherwise the fan. Without the laser it changes after some time.</summary>
    private PrimeArmStateBase EvaluateModeSwitch(PrimeArmStateContext ctx, bool wantSpreadWhenFree) {
        if (VaultUtils.isClient) {
            return null;
        }

        if (ctx.LaserAlive) {
            bool laserRapid = IsLaserRapidFiring();
            if (laserRapid) {
                return null;
            }
            if (wantSpreadWhenFree) {
                return new CannonSpreadState();
            }
            return null;
        }

        modeTimer += 1f + ctx.MissingPartnerCount * PrimeDirector.MissingHeavyLimbChargeBonus;
        if (modeTimer >= (ctx.MasterMode ? 200f : 800f)) {
            return new CannonSpreadState();
        }
        return null;
    }

    internal static bool IsLaserRapidFiring() {
        int laser = PrimeFight.Laser;
        if (laser < 0 || laser >= Main.maxNPCs || !Main.npc[laser].active) {
            return false;
        }
        return (int)Main.npc[laser].ai[PrimeAiSlots.ArmStateSlot] == (int)PrimeArmStateIndex.LaserRapidFire;
    }

    internal static void Follow(PrimeArmStateContext ctx) {
        AnchoredFollow(ctx, -130f, -170f, 160f, 200f);
    }

    private void FireSingleRocket(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        npc.TargetClosest();
        int damage = ScaleDamage(HeadPrimeAI.ProjectileDamage(npc));

        Vector2 rocketVelocity = ctx.AimDirection * 10f;
        Vector2 spawnPos = npc.Center + ctx.AimDirection * 40f;

        int proj = Projectile.NewProjectile(npc.GetSource_FromAI(),
            spawnPos, rocketVelocity,
            ModContent.ProjectileType<PrimeCannonOnSpan>(), damage, 0f,
            Main.myPlayer, npc.whoAmI, npc.target, 0);
        // How long the line that shows the way is there before the rocket starts.
        Main.projectile[proj].timeLeft = (ctx.Death && ctx.MasterMode) || ctx.BossRush ? 60 : 80;
        // The clients know of it already, with the usual time. Its first update would forget netUpdate, so it is sent here.
        if (VaultUtils.isServer) {
            NetMessage.SendData(MessageID.SyncProjectile, -1, -1, null, proj);
        }

        ctx.ApplyRecoil(12f);
        SoundEngine.PlaySound(SoundID.Item62 with { Volume = 0.9f, Pitch = -0.2f }, npc.Center);
    }
}

/// <summary>Shoots a fan of three to five rockets, after a longer wait and with a hard kick.</summary>
[VaultState((int)PrimeArmStateIndex.CannonSpread, typeof(PrimeArmStateContext))]
internal class CannonSpreadState : PrimeArmStateBase
{
    public override string StateName => "CannonSpread";
    public override PrimeArmStateIndex StateIndex => PrimeArmStateIndex.CannonSpread;

    private float fireCooldown;
    private float modeTimer;

    public override PrimeArmStateBase OnUpdate(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        CannonBombardState.Follow(ctx);
        SmoothAim(ctx, 0.2f);

        if (!VaultUtils.isClient && !ctx.DontAttack) {
            fireCooldown += 1f + ctx.MissingPartnerCount * PrimeDirector.MissingHeavyLimbChargeBonus * 0.5f;

            if (fireCooldown >= 180f) {
                fireCooldown = 0f;
                FireSpreadRockets(ctx);
                npc.TargetClosest();
                npc.netUpdate = true;
            }
        }

        Timer++;

        if (!VaultUtils.isClient) {
            if (ctx.LaserAlive) {
                if (CannonBombardState.IsLaserRapidFiring()) {
                    return new CannonBombardState();
                }
            }
            else {
                modeTimer += 1f + ctx.MissingPartnerCount * PrimeDirector.MissingHeavyLimbChargeBonus * 0.5f;
                float timeLimit = 120f + ctx.MissingPartnerCount * 90f;
                if (modeTimer >= timeLimit) {
                    return new CannonBombardState();
                }
            }
        }
        return null;
    }

    private void FireSpreadRockets(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        npc.TargetClosest();
        int damage = ScaleDamage(HeadPrimeAI.ProjectileDamage(npc));

        Vector2 baseVelocity = ctx.AimDirection * 10f;
        int numProj = ctx.BossRush ? 5 : (ctx.Death ? 4 : 3);
        float rotation = MathHelper.ToRadians(ctx.BossRush ? 15 : 9);

        for (int i = 0; i < numProj; i++) {
            float rotOffset = MathHelper.Lerp(-rotation, rotation, i / (float)(numProj - 1));
            Vector2 perturbedSpeed = baseVelocity.RotatedBy(rotOffset);
            Vector2 spawnPos = npc.Center + ctx.AimDirection * 40f;

            Projectile.NewProjectile(npc.GetSource_FromAI(),
                spawnPos, perturbedSpeed,
                ModContent.ProjectileType<PrimeCannonOnSpan>(), damage, 0f,
                Main.myPlayer, npc.whoAmI, npc.target, rotOffset);
        }

        ctx.ApplyRecoil(18f);
        SoundEngine.PlaySound(SoundID.Item62 with { Volume = 1.0f }, npc.Center);
        SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode with { Volume = 0.6f, Pitch = 0.4f }, npc.Center);
    }
}
