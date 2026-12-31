// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/Arms/PrimeLaserStates.cs at commit 6e4c39c766.

using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.States.Arms;

/// <summary>Aims slowly and gets ready. Then, in turn: one heavy shot, a ring, fast fire.</summary>
[VaultState((int)PrimeArmStateIndex.LaserAim, typeof(PrimeArmStateContext))]
internal class LaserAimState : PrimeArmStateBase
{
    public override string StateName => "LaserAim";
    public override PrimeArmStateIndex StateIndex => PrimeArmStateIndex.LaserAim;

    public override PrimeArmStateBase OnUpdate(PrimeArmStateContext ctx) {
        ctx.ChargeGlow = 0f;
        Follow(ctx);
        SmoothAim(ctx, 0.08f);

        float chargeRate = 1f + ctx.MissingPartnerCount * PrimeDirector.MissingHeavyLimbChargeBonus;
        ctx.ChargeTimer += chargeRate;

        int threshold = ctx.MasterMode ? 120 : 300;
        if (ctx.ChargeTimer >= threshold && !VaultUtils.isClient && !ctx.DontAttack) {
            ctx.ChargeTimer = 0f;
            ctx.Npc.TargetClosest();
            ctx.Npc.netUpdate = true;

            int cycle = ctx.AttackCycle;
            ctx.AttackCycle = (cycle + 1) % 3;
            if (cycle == 0) {
                return new LaserChargedShotState();
            }
            if (cycle == 1) {
                return new LaserRingState();
            }
            return new LaserRapidFireState();
        }
        return null;
    }

    internal static void Follow(PrimeArmStateContext ctx) {
        int side = ctx.Side;
        AnchoredFollow(ctx, -80f, -120f, -200f * side, -160f * side);
    }
}

/// <summary>Follows the target and fires lasers, each one faster than the last.</summary>
[VaultState((int)PrimeArmStateIndex.LaserRapidFire, typeof(PrimeArmStateContext))]
internal class LaserRapidFireState : PrimeArmStateBase
{
    public override string StateName => "LaserRapidFire";
    public override PrimeArmStateIndex StateIndex => PrimeArmStateIndex.LaserRapidFire;

    private int fireCooldown;

    public override PrimeArmStateBase OnUpdate(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        LaserAimState.Follow(ctx);
        SmoothAim(ctx, 0.15f);

        if (!VaultUtils.isClient && !ctx.DontAttack) {
            int interval = ctx.MasterMode ? 28 : 38;
            interval -= ctx.MissingPartnerCount * 4;
            if (ctx.BossRush) {
                interval = 10;
            }
            interval = Math.Max(interval, 8);

            if (++fireCooldown >= interval) {
                fireCooldown = 0;
                FireLaser(ctx);
                Counter++;
                npc.velocity -= ctx.AimDirection * 2f;
            }
        }

        Timer++;
        int duration = ctx.MasterMode ? 180 : 240;
        if (Timer >= duration && !VaultUtils.isClient) {
            return new LaserAimState();
        }
        return null;
    }

    private void FireLaser(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        npc.TargetClosest();
        // Slow at first: this laser gets faster by itself.
        float laserSpeed = (ctx.BossRush ? 5f : 4f) * (1f + Counter * 0.1f) * (ctx.Death ? 0.65f : 0.8f);
        int type = ModContent.ProjectileType<DeadLaser>();
        int damage = ScaleDamage(HeadPrimeAI.ProjectileDamage(npc));

        HeadPrimeAI.SpanFireLerterDustEffect(npc, 3);

        Vector2 laserVelocity = ctx.AimDirection * laserSpeed;
        Vector2 spawnPos = npc.Center + ctx.AimDirection * 100f;

        Projectile.NewProjectile(npc.GetSource_FromAI(), spawnPos, laserVelocity, type, damage, 0f, Main.myPlayer, 1f, 0f);
    }
}

/// <summary>Locks on, gets brighter, and fires one fast laser with a fan of two or four beside it.</summary>
[VaultState((int)PrimeArmStateIndex.LaserChargedShot, typeof(PrimeArmStateContext))]
internal class LaserChargedShotState : PrimeArmStateBase
{
    public override string StateName => "LaserChargedShot";
    public override PrimeArmStateIndex StateIndex => PrimeArmStateIndex.LaserChargedShot;

    private const float ChargeTime = 45f;
    private float chargeProgress;
    private bool hasFired;

    public override void OnEnter(PrimeArmStateContext ctx) {
        base.OnEnter(ctx);
        chargeProgress = 0f;
        hasFired = false;
    }

    public override PrimeArmStateBase OnUpdate(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        LaserAimState.Follow(ctx);

        if (chargeProgress < ChargeTime) {
            chargeProgress += 1f + (ctx.Death ? 0.5f : 0f);
            ctx.ChargeGlow = chargeProgress / ChargeTime;

            // Shortly before the shot it stops aiming, so there is time to get away.
            if (chargeProgress < ChargeTime * 0.7f) {
                SmoothAim(ctx, 0.06f);
            }

            if (!VaultUtils.isServer) {
                if (Timer % 3 == 0) {
                    SpawnChargeParticles(ctx);
                }
                if (Timer == 1) {
                    SoundEngine.PlaySound(SoundID.Item13 with { Volume = 0.7f, Pitch = -0.4f }, npc.Center);
                }
                if ((int)chargeProgress == (int)(ChargeTime * 0.7f)) {
                    SoundEngine.PlaySound(SoundID.MaxMana with { Volume = 0.8f }, npc.Center);
                }
            }
        }
        else {
            if (!hasFired) {
                hasFired = true;
                if (!VaultUtils.isClient) {
                    FireChargedLaser(ctx);
                    ctx.ApplyRecoil(12f);
                }
                if (!VaultUtils.isServer) {
                    SoundEngine.PlaySound(SoundID.Item33 with { Volume = 1.2f, Pitch = -0.3f }, npc.Center);
                }
            }

            chargeProgress++;
            ctx.ChargeGlow = MathHelper.Clamp(2f - (chargeProgress - ChargeTime) / 15f, 0f, 1f);

            if (chargeProgress >= ChargeTime + 30 && !VaultUtils.isClient) {
                return new LaserAimState();
            }
        }

        Timer++;
        return null;
    }

    public override void OnExit(PrimeArmStateContext ctx) {
        ctx.ChargeGlow = 0f;
    }

    private void FireChargedLaser(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        int type = ModContent.ProjectileType<DeadLaser>();
        int damage = ScaleDamage(npc.defDamage / 2);

        float laserSpeed = ctx.Death ? 12f : 15f;
        Vector2 laserVelocity = ctx.AimDirection * laserSpeed;
        Vector2 spawnPos = npc.Center + ctx.AimDirection * 100f;

        Projectile.NewProjectile(npc.GetSource_FromAI(), spawnPos, laserVelocity, type, damage, 0f, Main.myPlayer, 1f, 0f);

        int spreadPairs = (ctx.MasterMode || ctx.Death) ? 2 : 1;
        for (int i = -spreadPairs; i <= spreadPairs; i++) {
            if (i == 0) {
                continue;
            }
            Vector2 spreadVel = laserVelocity.RotatedBy(i * 0.12f) * 0.8f;
            Projectile.NewProjectile(npc.GetSource_FromAI(), spawnPos, spreadVel, type, damage, 0f, Main.myPlayer, 1f, 0f);
        }

        HeadPrimeAI.SpanFireLerterDustEffect(npc, 33);

        for (int i = 0; i < 50; i++) {
            Vector2 particleVel = Main.rand.NextVector2Circular(10f, 10f);
            Dust dust = Dust.NewDustDirect(npc.Center, 1, 1, DustID.FireworkFountain_Red,
                particleVel.X, particleVel.Y, 100, Color.Cyan, Main.rand.NextFloat(1.5f, 2.5f));
            dust.noGravity = true;
            dust.fadeIn = 1.5f;
        }
    }

    private void SpawnChargeParticles(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        float intensity = chargeProgress / ChargeTime;
        int particleCount = (int)(intensity * 3f) + 1;

        for (int i = 0; i < particleCount; i++) {
            Vector2 muzzle = npc.Center + ctx.AimDirection * 80f;
            Vector2 particlePos = muzzle + Main.rand.NextVector2Circular(30 * intensity, 30 * intensity);
            Vector2 particleVel = (muzzle - particlePos) * 0.15f;

            Color particleColor = Color.Lerp(Color.Yellow, Color.Cyan, intensity);
            Dust dust = Dust.NewDustDirect(particlePos, 1, 1, DustID.FireworkFountain_Red,
                particleVel.X, particleVel.Y, 100, particleColor, Main.rand.NextFloat(1.0f, 1.8f) * intensity);
            dust.noGravity = true;
            dust.fadeIn = 1.2f;
        }
    }
}

/// <summary>Turns around itself and fires rings of lasers. In Death Mode or Infernum Mode also a fan at the target. Takes longer when other arms are gone.</summary>
[VaultState((int)PrimeArmStateIndex.LaserRing, typeof(PrimeArmStateContext))]
internal class LaserRingState : PrimeArmStateBase
{
    public override string StateName => "LaserRing";
    public override PrimeArmStateIndex StateIndex => PrimeArmStateIndex.LaserRing;

    private float rotationSpeed;
    private int fireCooldown;

    public override void OnEnter(PrimeArmStateContext ctx) {
        base.OnEnter(ctx);
        rotationSpeed = 0f;
        fireCooldown = 0;
    }

    public override PrimeArmStateBase OnUpdate(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        LaserAimState.Follow(ctx);

        float scanSpeed = (ctx.MasterMode ? 0.04f : 0.03f) * (ctx.Death ? 1.5f : 1f);
        rotationSpeed = MathHelper.Lerp(rotationSpeed, scanSpeed, 0.1f);
        npc.rotation += rotationSpeed * ctx.Side;

        if (!VaultUtils.isClient && !ctx.DontAttack && PrimeFight.StormCount == 0) {
            float rate = 1f + ctx.MissingPartnerCount * 0.5f;
            fireCooldown += (int)rate;
            if (fireCooldown >= 90) {
                fireCooldown = 0;
                npc.TargetClosest();
                FireLaserRing(ctx);
                ctx.AttackCycle++;
                SoundEngine.PlaySound(SoundID.Item12 with { Volume = 0.9f, Pitch = 0.2f }, npc.Center);
            }
        }

        Timer++;
        float timeLimit = 135f + ctx.MissingPartnerCount * 90f;
        if (Timer >= timeLimit && !VaultUtils.isClient) {
            return new LaserAimState();
        }
        return null;
    }

    private void FireLaserRing(PrimeArmStateContext ctx) {
        NPC npc = ctx.Npc;
        int totalProjectiles = ctx.BossRush ? 22 : (ctx.Death ? 16 : (ctx.MasterMode ? 13 : 10));
        float radians = MathHelper.TwoPi / totalProjectiles;
        int ringType = ProjectileID.DeathLaser;
        int ringDamage = ScaleDamage(HeadPrimeAI.ProjectileDamage(npc));

        float velocity = 3f;
        double angleA = radians * 0.5;
        double angleB = MathHelper.ToRadians(90f) - angleA;
        float laserVelocityX = (float)(velocity * Math.Sin(angleA) / Math.Sin(angleB));
        bool normalRotation = ctx.AttackCycle % 2 == 0;
        Vector2 spinningPoint = normalRotation ? new Vector2(0f, -velocity) : new Vector2(-laserVelocityX, -velocity);

        for (int k = 0; k < totalProjectiles; k++) {
            Vector2 fireDirection = spinningPoint.RotatedBy(radians * k);
            int proj = Projectile.NewProjectile(npc.GetSource_FromAI(),
                npc.Center + fireDirection.SafeNormalize(Vector2.UnitY) * 100f,
                fireDirection, ringType, ringDamage, 0f, Main.myPlayer, 1f, 0f);
            Main.projectile[proj].timeLeft = 900;
        }

        if (ctx.Death || OtherMods.InfernumMode) {
            int fanType = ModContent.ProjectileType<DeadLaser>();
            int fanDamage = ScaleDamage(HeadPrimeAI.ProjectileDamage(npc));
            Vector2 toTarget = npc.Center.To(ctx.Target.Center).UnitVector();
            int fanCount = OtherMods.InfernumMode ? 5 : 3;
            for (int i = 0; i < fanCount; i++) {
                int index = i - fanCount / 2;
                Vector2 ver = toTarget.RotatedBy(index * 0.12f) * 3;
                Projectile.NewProjectile(npc.GetSource_FromAI(),
                    npc.Center + ver.SafeNormalize(Vector2.UnitY) * 100f,
                    ver, fanType, fanDamage, 0f, Main.myPlayer, 1f, 0f);
            }
            HeadPrimeAI.SpanFireLerterDustEffect(npc, 33);
        }
    }
}
