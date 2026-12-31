// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/TwinsAccompanyHandler.cs at commit 6e4c39c766.

using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.Twins;

/// <summary>What an eye does while it helps Skeletron Prime. Most of the time it fights like in the game without mods.</summary>
internal class TwinsAccompanyHandler
{
    private static readonly Color TextColor1 = new(155, 215, 215);
    private static readonly Color TextColor2 = new(200, 54, 91);

    private readonly TwinsHelperAI owner;
    private bool exitTextShown;

    private NPC Npc { get; set; }
    private Player Player { get; set; }
    private float[] Ai => owner.ai;

    public TwinsAccompanyHandler(TwinsHelperAI owner) {
        this.owner = owner;
    }

    public bool Update(NPC npc, Player player) {
        Npc = npc;
        Player = player;
        NPC skeletronPrime = TwinsHelperAI.FindPrime();
        float lifeRog = Npc.life / (float)Npc.lifeMax;
        bool death = OtherMods.DeathMode || OtherMods.BossRush;
        bool isSpazmatism = owner.IsSpazmatism;
        bool lowBloodVolume = lifeRog < 0.7f;
        bool skeletronPrimeIsDead = !skeletronPrime.Alives();
        bool skeletronPrimeInDeathPerformance = !skeletronPrimeIsDead && skeletronPrime.ai[PrimeAiSlots.HeadPhase] == PrimePhase.DeathShow;
        bool skeletronPrimeIsTwo = !skeletronPrimeIsDead && skeletronPrime.ai[PrimeAiSlots.HeadPhase] == PrimePhase.Rage;
        // Those of the start leave before he loses his arms. New ones come after that.
        bool isSpawnFirstStageFromeExeunt = !skeletronPrimeIsDead && Ai[TwinsHelperAI.CalledWhileArmed] == 1
            && skeletronPrime.life / (float)skeletronPrime.lifeMax < 0.6f;

        int projType = isSpazmatism ? ModContent.ProjectileType<Fireball>() : ProjectileID.EyeLaser;
        int projDamage = 36;

        Player = skeletronPrimeIsDead ? Main.player[Npc.target] : Main.player[skeletronPrime.target];

        Lighting.AddLight(Npc.Center, owner.GlowColor.ToVector3());

        if (Ai[TwinsHelperAI.Stage] == TwinsHelperAI.StageNew) {
            if (isSpazmatism) {
                PrimeTexts.Say(PrimeTexts.SpazmatismComes, TextColor1);
                PrimeTexts.Say(PrimeTexts.RetinazerComes, TextColor2);
            }
            Ai[TwinsHelperAI.Stage] = TwinsHelperAI.StageDebut;
            Npc.netUpdate = true;
        }

        if (Ai[TwinsHelperAI.Stage] == TwinsHelperAI.StageDebut) {
            if (owner.ExecuteDebutSequence()) {
                return false;
            }
        }

        if (skeletronPrimeIsTwo) {
            Npc.HitSound = SoundID.NPCHit4;
        }

        bool skeletronPrimeDespawning = !skeletronPrimeIsDead && HeadPrimeAI.IsDespawnState(skeletronPrime);
        if (skeletronPrimeIsDead || skeletronPrimeInDeathPerformance || skeletronPrimeDespawning || lowBloodVolume || isSpawnFirstStageFromeExeunt) {
            ExecuteExit(isSpazmatism, lowBloodVolume, skeletronPrimeDespawning, isSpawnFirstStageFromeExeunt);
            return false;
        }

        Vector2 toTarget = Npc.Center.To(Player.Center);
        Vector2 toPoint;
        Npc.damage = Npc.defDamage;
        bool isIdle = skeletronPrime.TryGetOverride<HeadPrimeAI>(out var headPrime)
            && headPrime.ai[PrimeAiSlots.OverrideTeleportTimer] > 0;

        if (isIdle) {
            toPoint = skeletronPrime.Center + new Vector2(isSpazmatism ? 50 : -50, -100);
            TwinsHelperAI.SetEyeValue(Npc, Player, toPoint, toTarget);
            return false;
        }

        if (HeadPrimeAI.IsLaserWallState(skeletronPrime)) {
            toPoint = Player.Center + new Vector2(isSpazmatism ? 450 : -450, -400);
            TwinsHelperAI.SetEyeValue(Npc, Player, toPoint, toTarget);
            return false;
        }

        if (PrimeFight.StormCount > 0) {
            ExecuteDestroyerPhase(isSpazmatism, death, projType, projDamage, toTarget);
            return false;
        }
        else if (Ai[8] != 0) {
            Ai[8] = 0;
            Npc.netUpdate = true;
        }

        if (HeadPrimeAI.IsDashState(skeletronPrime) || Ai[7] > 0) {
            ExecuteAttackPhase(isSpazmatism, death, projType, projDamage, toTarget, skeletronPrimeIsTwo);
            return false;
        }

        Npc.VanillaAI();
        return false;
    }

    /// <summary>It flies up and is gone after two seconds.</summary>
    private void ExecuteExit(
        bool isSpazmatism,
        bool lowBloodVolume,
        bool skeletronPrimeDespawning,
        bool isSpawnFirstStageFromeExeunt
    ) {
        Npc.dontTakeDamage = true;
        Npc.position += new Vector2(0, -36);

        if (!exitTextShown) {
            exitTextShown = true;
            if (lowBloodVolume) {
                if (isSpazmatism) {
                    PrimeTexts.Say(PrimeTexts.SpazmatismDamaged, TextColor1);
                }
                else {
                    PrimeTexts.Say(PrimeTexts.RetinazerDamaged, TextColor2);
                }
            }
            else if (skeletronPrimeDespawning) {
                PrimeTexts.Say(PrimeTexts.TargetDead, TextColor2);
            }
            else if (isSpawnFirstStageFromeExeunt) {
                PrimeTexts.Say(PrimeTexts.Leaving, TextColor2);
            }
            else {
                PrimeTexts.Say(PrimeTexts.MissionFailed, TextColor2);
            }
        }

        if (lowBloodVolume && !VaultUtils.isClient && Npc.localAI[1] == 0f) {
            for (int i = 0; i < 13; i++) {
                Item.NewItem(Npc.GetSource_FromAI(), Npc.Hitbox, ItemID.Heart);
            }
            Npc.localAI[1] = 1f;
        }

        Npc.localAI[0] += 1f;

        // Only the server takes it away.
        if (Npc.localAI[0] > 120f && !VaultUtils.isClient) {
            Npc.active = false;
            Npc.netUpdate = true;
        }
    }

    /// <summary>During the storm: once the worms do not hurt any more, both eyes circle around its middle and shoot into it.</summary>
    private void ExecuteDestroyerPhase(
        bool isSpazmatism,
        bool death,
        int projType,
        int projDamage,
        Vector2 toTarget
    ) {
        Projectile projectile = null;
        foreach (var p in Main.ActiveProjectiles) {
            if (p.type == ModContent.ProjectileType<SetPosingStarm>()) {
                projectile = p;
            }
        }

        if (projectile.Alives()) {
            Ai[8]++;
        }

        if (Ai[8] == Mechanicalworm.DontAttackTime + 10) {
            Npc.netUpdate = true;
        }

        if (Ai[8] > Mechanicalworm.DontAttackTime + 10) {
            int fireTime = 10;
            Vector2 toPoint;

            if (projectile.Alives()) {
                fireTime = death ? 5 : 8;
                toTarget = Npc.Center.To(projectile.Center);
                float speedRot = death ? 0.02f : 0.03f;
                toPoint = projectile.Center + (Ai[4] * speedRot + MathHelper.TwoPi / 2 * (isSpazmatism ? 1 : 2)).ToRotationVector2() * 1060;
            }
            else {
                toPoint = Player.Center + (Ai[4] * 0.04f + MathHelper.TwoPi / 2 * (isSpazmatism ? 1 : 2)).ToRotationVector2() * 760;
            }

            if (++Ai[5] > fireTime && Ai[4] > 30) {
                if (!VaultUtils.isClient) {
                    float shootSpeed = 9;
                    Projectile.NewProjectile(
                        Npc.GetSource_FromAI(),
                        Npc.Center,
                        toTarget.UnitVector() * shootSpeed,
                        projType,
                        projDamage,
                        0
                    );
                }
                Ai[5] = 0;
                Npc.netUpdate = true;
            }

            Ai[4]++;
            TwinsHelperAI.SetEyeValue(Npc, Player, toPoint, toTarget);
        }
    }

    /// <summary>While he dashes: first a ring of shots, then aimed shots from one side of the player.</summary>
    private void ExecuteAttackPhase(
        bool isSpazmatism,
        bool death,
        int projType,
        int projDamage,
        Vector2 toTarget,
        bool skeletronPrimeIsTwo
    ) {
        switch (Ai[1]) {
            case 0:
                ExecuteAttackCase0(isSpazmatism, death, projType, projDamage, toTarget);
                break;
            case 1:
                ExecuteAttackCase1(isSpazmatism, projType, projDamage, toTarget, skeletronPrimeIsTwo);
                break;
        }
    }

    private void ExecuteAttackCase0(
        bool isSpazmatism,
        bool death,
        int projType,
        int projDamage,
        Vector2 toTarget
    ) {
        Vector2 toPoint = Player.Center + new Vector2(isSpazmatism ? 600 : -600, -650);
        if (death) {
            toPoint = Player.Center + new Vector2(isSpazmatism ? 500 : -500, -650);
        }

        if (Ai[2] == 30 && !VaultUtils.isClient) {
            float shootSpeed = death ? 8 : 6;
            for (int i = 0; i < 6; i++) {
                Vector2 ver = (MathHelper.TwoPi / 6f * i).ToRotationVector2() * shootSpeed;
                Projectile.NewProjectile(Npc.GetSource_FromAI(), Npc.Center, ver, projType, projDamage, 0);
            }
        }

        if (Ai[2] > 80) {
            Ai[7] = 10;
            Ai[1] = 1;
            Ai[2] = 0;
            Npc.netUpdate = true;
        }

        Ai[2]++;
        TwinsHelperAI.SetEyeValue(Npc, Player, toPoint, toTarget);
    }

    private void ExecuteAttackCase1(
        bool isSpazmatism,
        int projType,
        int projDamage,
        Vector2 toTarget,
        bool skeletronPrimeIsTwo
    ) {
        Vector2 toPoint = Player.Center + new Vector2(isSpazmatism ? 700 : -700, Ai[9]);

        if (++Ai[2] > 24) {
            if (!VaultUtils.isClient) {
                if (skeletronPrimeIsTwo) {
                    for (int i = 0; i < 3; i++) {
                        Vector2 ver = toTarget.RotatedBy((-1 + i) * 0.06f).UnitVector() * 5;
                        Projectile.NewProjectile(Npc.GetSource_FromAI(), Npc.Center, ver, projType, projDamage, 0);
                    }
                }
                else {
                    Projectile.NewProjectile(Npc.GetSource_FromAI(), Npc.Center, toTarget.UnitVector() * 6, projType, projDamage, 0);
                }
            }
            Ai[3]++;
            Ai[2] = 0;
            Npc.netUpdate = true;
        }

        // Its height beside the player follows from the number of the shot, so that all sides agree.
        if (Ai[2] == 2) {
            int shotIndex = (int)Ai[3];
            if (skeletronPrimeIsTwo) {
                if (Ai[10] == 0) {
                    Ai[10] = 1;
                }
                float baseOffset = isSpazmatism ? -600f : 600f;
                float wave = (float)System.Math.Sin(shotIndex * 1.13f) * 120f
                           - (float)System.Math.Cos(shotIndex * 0.74f) * 30f;
                Ai[9] = (baseOffset + wave) * Ai[10];
                Ai[10] *= -1;
            }
            else {
                float magnitude = 140f + ((shotIndex * 47) % 141);
                int dir = (shotIndex & 1) == 0 ? 1 : -1;
                Ai[9] = magnitude * dir;
            }
        }

        if (Ai[3] > 6) {
            Ai[3] = 0;
            Ai[2] = 0;
            Ai[1] = 0;
            Ai[7] = 0;
            Npc.netUpdate = true;
        }
        else if (Ai[7] < 2) {
            Ai[7] = 2;
        }

        TwinsHelperAI.SetEyeValue(Npc, Player, toPoint, toTarget);
    }
}
