// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/States/CultistIntroState.cs at commit b1e67bdfad.

using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace BossAIChoiceOldFights.Cultist.States;

/// <summary>He appears: the veil comes, a sigil is drawn, silence, then he stands in it. Nothing hurts him until the end.</summary>
[VaultState((int)CultistStateIndex.Intro, typeof(CultistStateContext))]
internal class CultistIntroState : CultistStateBase
{
    public override string StateName => "Intro";
    public override CultistStateIndex StateIndex => CultistStateIndex.Intro;

    private const int VeilRise = 40;
    private const int SigilDrawEnd = 150;
    private const int SilenceEnd = 165;
    private const int RevealHold = 240;
    private const int IntroEnd = 276;

    // Only known at the first update: when this state begins, the game has not given him his place yet.
    private Vector2? center;

    public override void OnEnter(CultistStateContext context) {
        base.OnEnter(context);
        context.Npc.alpha = 255;
        context.Npc.dontTakeDamage = true;
        context.Npc.velocity = Vector2.Zero;
    }

    public override ICultistState OnUpdate(CultistStateContext context) {
        NPC npc = context.Npc;
        Timer++;
        Vector2 introCenter = center ??= npc.Center;

        context.SkipDefaultHover = true;
        npc.velocity = Vector2.Zero;
        context.CastPose = CultistPose.Stand;

        context.StageSigilPos = introCenter + new Vector2(0f, 46f);
        context.StageSigilRadius = 210f;

        if (Timer <= VeilRise) {
            CultistScreenFX.DeclareVeil(introCenter, 0.5f * (Timer / (float)VeilRise), context.Element);
            if (Timer == 12) {
                CultistRenderHelper.ChantVoice(introCenter, 0.9f, -0.4f);
            }
            return null;
        }

        if (Timer <= SigilDrawEnd) {
            float t = (Timer - VeilRise) / (float)(SigilDrawEnd - VeilRise);
            CultistScreenFX.DeclareVeil(introCenter, 0.5f, context.Element);
            context.StageSigilProgress = t;

            npc.alpha = (int)MathHelper.Lerp(255f, 90f, MathHelper.Clamp((Timer - 90f) / 60f, 0f, 1f));

            if (!VaultUtils.isServer) {
                CultistRenderHelper.ConvergeRunes(context.StageSigilPos, 420f, context.Element, 0.5f + t * 0.8f);
                int interval = (int)MathHelper.Lerp(34f, 16f, t);
                if ((int)Timer % interval == 0) {
                    CultistRenderHelper.ChantVoice(introCenter, 0.7f, MathHelper.Lerp(-0.3f, 0.25f, t));
                }
            }
            return null;
        }

        if (Timer <= SilenceEnd) {
            CultistScreenFX.DeclareVeil(introCenter, 0.55f, context.Element);
            context.StageSigilProgress = 1f - (Timer - SigilDrawEnd) / (float)(SilenceEnd - SigilDrawEnd) * 0.12f;
            npc.alpha = 90;
            return null;
        }

        if ((int)Timer == SilenceEnd + 1) {
            npc.alpha = 0;
            CultistScreenFX.PushFlash(0.85f, 24);
            CultistScreenFX.Punch(introCenter, 9f, 18, "CultistIntro");
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Zombie105 with { Volume = 1.1f }, introCenter);
                SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.8f, Pitch = -0.2f }, introCenter);
                for (int e = 0; e < 3; e++) {
                    for (int i = 0; i < 9; i++) {
                        float baseAngle = -MathHelper.PiOver2 + e * MathHelper.TwoPi / 3f;
                        Vector2 vel = (baseAngle + Main.rand.NextFloat(-0.4f, 0.4f)).ToRotationVector2()
                            * Main.rand.NextFloat(4f, 11f);
                        CultistRenderHelper.SpawnElementMote(npc.Center, vel, (CultistElement)e,
                            Main.rand.NextFloat(0.8f, 1.4f), Main.rand.Next(20, 34));
                    }
                }
            }
        }

        if (Timer <= RevealHold) {
            float t = (Timer - SilenceEnd) / (float)(RevealHold - SilenceEnd);
            context.CastPose = Timer < SilenceEnd + 40 ? CultistPose.Scream : CultistPose.Float;
            context.CastGlow = 1f - t * 0.5f;
            context.StageSigilProgress = 1f - t;
            context.StageSigilFlash = 1f - t;
            CultistScreenFX.DeclareVeil(introCenter, MathHelper.Lerp(0.55f, 0.18f, t), context.Element);
            npc.alpha = 0;
            FaceTarget(context);
            return null;
        }

        context.SkipDefaultHover = false;
        if (context.Target.Alives()) {
            SetHover(context, context.Target.Center + new Vector2(0f, -320f));
        }
        CultistScreenFX.DeclareVeil(introCenter, 0.12f, context.Element);

        if (Timer >= IntroEnd) {
            npc.dontTakeDamage = false;
            return new CultistWeaveState();
        }
        return null;
    }

    public override void OnExit(CultistStateContext context) {
        base.OnExit(context);
        context.Npc.dontTakeDamage = false;
        context.Npc.alpha = 0;
    }
}
