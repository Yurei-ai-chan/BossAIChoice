// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimePhaseTransitionState.cs at commit 6e4c39c766.

using InnoVault.PRT;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>Half of his life or all arms are gone: the arms that are left explode one after another, he goes up, gets all of his life back and calls the Twins again. Then he rages.</summary>
[VaultState((int)PrimeStateIndex.PhaseTransition, typeof(PrimeStateContext))]
internal class PrimePhaseTransitionState : PrimeStateBase
{
    public override string StateName => "PhaseTransition";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.PhaseTransition;

    /// <summary>All arms have exploded by then.</summary>
    internal const int DetonationWindow = 80;
    private const int EyeSummonTick = 10;

    private bool healStarted;
    private bool eyesSummoned;

    public override void OnEnter(PrimeStateContext context) {
        base.OnEnter(context);
        healStarted = false;
        eyesSummoned = false;

        // From the start, so that the eyes that come now have their second look, and so that this happens only once.
        context.Npc.ai[PrimeAiSlots.HeadPhase] = PrimePhase.Rage;

        context.TeleportTimer = 0;

        if (!VaultUtils.isClient) {
            context.Npc.TargetClosest();
            context.Npc.netUpdate = true;
        }
    }

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        npc.damage = 0;
        npc.dontTakeDamage = true;
        npc.velocity = Vector2.Zero;
        context.FrameMode = 0;

        npc.ai[PrimeAiSlots.HeadPhase] = PrimePhase.Rage;

        Vector2 toPoint = context.Target.Center + new Vector2(0, context.DeathMode ? -400 : -500);
        npc.Center = Vector2.Lerp(npc.Center, toPoint, 0.05f);
        LeanTowards(npc, context.Target.Center);

        int totalDuration = DetonationWindow + HealDuration(context);
        context.SetChargeState(2, Timer / (float)totalDuration);

        if (Timer < DetonationWindow) {
            UpdateDetonationWindow(context);
        }
        else {
            UpdateOverloadReboot(context);
        }

        Timer++;
        if (Timer >= totalDuration) {
            // Whatever happened, he starts with all of his life.
            npc.life = npc.lifeMax;
            npc.dontTakeDamage = false;
            npc.damage = npc.defDamage * 2;
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Roar, npc.Center);
            }
            if (!VaultUtils.isClient) {
                return new PrimeRageHoverState();
            }
        }
        return null;
    }

    private int HealDuration(PrimeStateContext context) {
        return context.BossRush ? 120 : 260;
    }

    private void UpdateDetonationWindow(PrimeStateContext context) {
        NPC npc = context.Npc;

        if (VaultUtils.isServer) {
            return;
        }

        if (Timer == 5) {
            SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.7f, Volume = 0.9f }, npc.Center);
            SoundEngine.PlaySound(SoundID.NPCDeath14 with { Pitch = -0.5f, Volume = 0.6f }, npc.Center);
        }

        if (Timer % 4 == 0) {
            Vector2 pos = npc.Center + Main.rand.NextVector2Circular(npc.width * 0.5f, npc.height * 0.5f);
            Vector2 vel = Main.rand.NextVector2Circular(1f, 1f) * Main.rand.NextFloat(2f, 7f);
            PRTLoader.NewParticle<PRT_Spark>(pos, vel, Color.OrangeRed,
                Main.rand.NextFloat(0.8f, 1.4f)).Configure(true, Main.rand.Next(12, 22));
        }
        Lighting.AddLight(npc.Center, new Color(255, 120, 50).ToVector3() * 0.9f);
    }

    private void UpdateOverloadReboot(PrimeStateContext context) {
        NPC npc = context.Npc;
        int healTime = Timer - DetonationWindow;
        int healDuration = HealDuration(context);

        if (!healStarted) {
            healStarted = true;
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(OverhaulAssets.Repair, Main.LocalPlayer.Center);
            }
        }

        if (!eyesSummoned && healTime >= EyeSummonTick && !VaultUtils.isClient) {
            eyesSummoned = true;
            context.Owner.CallEyes();
        }

        // What is missing, spread over the updates that are left.
        int remainingFrames = System.Math.Max(healDuration - healTime, 1);
        int missing = npc.lifeMax - npc.life;
        if (missing > 0) {
            int addNum = System.Math.Max(missing / remainingFrames, 1);
            npc.life = System.Math.Min(npc.life + addNum, npc.lifeMax);
            Lighting.AddLight(npc.Center, Color.White.ToVector3());
            if (healTime % 4 == 0) {
                CombatText.NewText(npc.Hitbox, CombatText.HealLife, addNum);
            }
        }
        else if (!VaultUtils.isServer && healTime % 8 == 0) {
            Vector2 pos = npc.Center + Main.rand.NextVector2Circular(npc.width * 0.4f, npc.height * 0.4f);
            PRTLoader.NewParticle<PRT_Smoke>(pos, -Vector2.UnitY * Main.rand.NextFloat(0.8f, 1.6f),
                Color.Lerp(new Color(60, 56, 54), new Color(24, 22, 22), Main.rand.NextFloat()),
                Main.rand.NextFloat(0.7f, 1.1f)).Configure(Main.rand.Next(40, 70), 0.7f, Main.rand.NextFloat(-0.04f, 0.04f));
        }
    }
}
