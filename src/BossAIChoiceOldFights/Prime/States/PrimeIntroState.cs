// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/States/PrimeIntroState.cs at commit 6e4c39c766.

using Terraria;
using Terraria.Audio;

namespace BossAIChoiceOldFights.Prime.States;

/// <summary>
/// He rises from below with 1 life, floats above the target, gets his life back and then his four arms. The Twins are called at the start.
/// Where he is follows from the target on both sides, so it is not sent all the time.
/// </summary>
[VaultState((int)PrimeStateIndex.Intro, typeof(PrimeStateContext))]
internal class PrimeIntroState : PrimeStateBase
{
    public override string StateName => "Intro";
    public override PrimeStateIndex StateIndex => PrimeStateIndex.Intro;

    private const int RiseEnd = 60;
    private const int HealStart = 90;
    private const int ArmSpawnTick = 180;
    private const int IntroEnd = 220;

    public override IPrimeState OnUpdate(PrimeStateContext context) {
        NPC npc = context.Npc;
        Player target = context.Target;

        if (Timer == 0) {
            npc.ai[PrimeAiSlots.HeadPhase] = PrimePhase.Intro;
            npc.life = 1;
            npc.Center = target.Center + new Vector2(0, 1200);
            if (!VaultUtils.isClient) {
                context.Owner.CallEyes();
                npc.netUpdate = true;
            }
        }

        npc.damage = 0;
        npc.dontTakeDamage = true;
        npc.velocity = Vector2.Zero;
        LeanTowards(npc, target.Center);
        context.FrameMode = 0;

        Vector2 toPoint;
        if (Timer < RiseEnd) {
            toPoint = target.Center + new Vector2(0, 500);
        }
        else {
            toPoint = target.Center + new Vector2(0, -500);

            if (Timer == HealStart && !VaultUtils.isServer) {
                SoundEngine.PlaySound(OverhaulAssets.Repair, Main.LocalPlayer.Center);
            }
            if (Timer > HealStart) {
                int addNum = (int)(npc.lifeMax / 80f);
                if (npc.life >= npc.lifeMax) {
                    npc.life = npc.lifeMax;
                }
                else {
                    Lighting.AddLight(npc.Center, Color.White.ToVector3());
                    npc.life += addNum;
                    if (Timer % 4 == 0) {
                        CombatText.NewText(npc.Hitbox, CombatText.HealLife, addNum);
                    }
                }
            }
        }

        if (Timer == ArmSpawnTick - 8 && !VaultUtils.isServer) {
            context.Owner.SpawnHouengEffect();
            SoundEngine.PlaySound(OverhaulAssets.ArmsAppear, Main.LocalPlayer.Center);
        }
        if (Timer == ArmSpawnTick && !VaultUtils.isClient) {
            context.Owner.SpawnArm();
        }

        npc.Center = Vector2.Lerp(npc.Center, toPoint, 0.065f);

        Timer++;
        if (Timer > IntroEnd) {
            npc.dontTakeDamage = false;
            npc.damage = npc.defDamage;
            npc.ai[PrimeAiSlots.HeadPhase] = PrimePhase.Armed;
            if (!VaultUtils.isClient) {
                return new PrimeCommandHoverState();
            }
        }
        return null;
    }
}
