// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimeRadialBurstState.cs at commit 6e4c39c766.

using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>Stops above the target and sends out three rings of guided rockets, with a warning before each one.</summary>
[VaultState((int)PrimeStateIndex.RadialBurst, typeof(PrimeStateContext))]
internal class PrimeRadialBurstState : PrimeStateBase
{
    public override string StateName => "RadialBurst";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.RadialBurst;

    private const int ChargeFrames = 35;
    private const int CycleFrames = 55;
    private const int MaxPulses = 3;

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        npc.damage = 0;
        context.FrameMode = 2;

        Vector2 anchor = context.Target.Center + new Vector2(0, -280);
        npc.velocity = Vector2.Lerp(npc.velocity, (anchor - npc.Center) * 0.04f, 0.2f);
        LeanByVelocity(npc);

        int cycleTimer = Timer % CycleFrames;

        if (cycleTimer < ChargeFrames) {
            context.SetChargeState(3, cycleTimer / (float)ChargeFrames);

            if (!VaultUtils.isServer) {
                if (cycleTimer == 10) {
                    SoundEngine.PlaySound(SoundID.Item15 with { Pitch = -0.5f, Volume = 0.8f }, npc.Center);
                }
                if (cycleTimer % 3 == 0) {
                    Vector2 pos = npc.Center + Main.rand.NextVector2CircularEdge(90f, 90f);
                    Dust dust = Dust.NewDustDirect(pos, 1, 1, DustID.FireworkFountain_Red,
                        0, 0, 100, Color.OrangeRed, Main.rand.NextFloat(1f, 1.6f));
                    dust.velocity = (npc.Center - pos) * 0.1f;
                    dust.noGravity = true;
                }
            }
        }
        else if (cycleTimer == ChargeFrames) {
            context.ResetChargeState();
            if (!VaultUtils.isClient) {
                npc.TargetClosest();
                FireRing(context);
                npc.netUpdate = true;
            }
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Item62 with { Volume = 1.1f, Pitch = -0.2f }, npc.Center);
            }
            Counter++;
        }

        Timer++;
        if (Counter >= MaxPulses && cycleTimer >= CycleFrames - 1) {
            npc.damage = npc.defDamage * 2;
            if (!VaultUtils.isClient) {
                return new PrimeRageHoverState();
            }
        }
        return null;
    }

    private void FireRing(PrimeStateContext context) {
        NPC npc = context.Npc;
        int damage = ScaleDamage(HeadPrimeAI.ProjectileDamage(npc));
        float ringCount = context.BossRush ? 15 : (context.DeathMode ? 13 : (Main.masterMode ? 11 : 9));

        Vector2 baseVelocity = (context.Target.Center - npc.Center).SafeNormalize(Vector2.UnitY) * 10f;
        // The second ring fills the gaps of the first.
        float phaseOffset = Counter % 2 == 0 ? 0f : MathHelper.TwoPi / ringCount * 0.5f;

        for (int i = 0; i < ringCount; i++) {
            float rotOffset = MathHelper.TwoPi / ringCount * i + phaseOffset;
            Vector2 perturbedSpeed = baseVelocity.RotatedBy(rotOffset);
            Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, perturbedSpeed,
                ModContent.ProjectileType<PrimeCannonOnSpan>(), damage, 0f,
                Main.myPlayer, npc.whoAmI, npc.target, rotOffset);
        }
    }
}
