// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/States/CultistDespawnState.cs at commit b1e67bdfad.

using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace BossAIChoiceOldFights.Cultist.States;

/// <summary>Nobody is alive any more: he folds up into his sigil and is gone.</summary>
[VaultState((int)CultistStateIndex.Despawn, typeof(CultistStateContext))]
internal class CultistDespawnState : CultistStateBase
{
    public override string StateName => "Despawn";
    public override CultistStateIndex StateIndex => CultistStateIndex.Despawn;

    private const int FoldEnd = 74;
    private const int Duration = 100;

    public override void OnEnter(CultistStateContext context) {
        base.OnEnter(context);
        context.Npc.dontTakeDamage = true;
    }

    public override ICultistState OnUpdate(CultistStateContext context) {
        NPC npc = context.Npc;
        Timer++;

        context.SkipDefaultHover = true;
        npc.velocity = new Vector2(0f, -0.6f);
        context.CastPose = CultistPose.CastUp;
        CultistScreenFX.DeclareVeil(npc.Center, 0.35f * (1f - Timer / (float)Duration), context.Element);

        context.StageSigilPos = npc.Center;
        context.StageSigilRadius = 150f;
        context.StageSigilProgress = MathHelper.Clamp(1f - Timer / (float)FoldEnd, 0f, 1f);

        npc.alpha = (int)MathHelper.Clamp(Timer / (float)FoldEnd * 255f, 0f, 255f);
        if ((int)Timer % 22 == 0 && Timer < FoldEnd && !VaultUtils.isServer) {
            CultistRenderHelper.ChantVoice(npc.Center, 0.6f, MathHelper.Lerp(0f, -0.6f, Timer / (float)FoldEnd));
        }
        if (!VaultUtils.isServer && Main.rand.NextBool(3) && Timer < FoldEnd) {
            CultistRenderHelper.ConvergeRunes(npc.Center, 220f, context.Element, 0.7f);
        }

        if ((int)Timer == FoldEnd) {
            CultistScreenFX.PushFlash(0.3f, 12);
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.9f, Pitch = -0.4f }, npc.Center);
            }
        }

        if (Timer >= Duration && !VaultUtils.isClient) {
            CultistBossAI.CleanupMinions(context, includeDragons: false);
            npc.active = false;
            npc.netUpdate = true;
        }
        return null;
    }
}
