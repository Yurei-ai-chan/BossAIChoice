// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/PrimeViceAI.cs at commit 6e4c39c766.

using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime;

/// <summary>The vice: strikes at the player and comes back.</summary>
internal class PrimeViceAI : PrimeArm
{
    public override int TargetID => NPCID.PrimeVice;
    public override bool? CheckDead() => true;

    protected override PrimeArmStateBase CreateInitialState() => new ViceIdleState();
    protected override int DetonationDelay => 56;
    protected override int FormationIndex => 3;

    protected override void ArmPreUpdate() {
        armContext.ImpactIntensity *= 0.88f;

        if (!VaultUtils.isClient && armStateMachine.CurrentState is not ViceReturnState) {
            Vector2 anchor = head.Center + new Vector2(-200f * armContext.Side, 230f - head.height * 0.5f);
            if (npc.Distance(anchor) > 800f) {
                armStateMachine.ChangeState(new ViceReturnState());
                npc.netUpdate = true;
            }
        }
    }

    protected override void ArmPostUpdate() {
        frame = armContext.ClawOpen ? 0 : 1;
    }

    public override bool? Draw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        if (NPC.IsMechQueenUp) {
            return true;
        }
        HeadPrimeAI.DrawArm(spriteBatch, npc, screenPos);
        Texture2D mainValue = OverhaulAssets.Vice.Value;
        Texture2D glowValue = OverhaulAssets.ViceGlow.Value;

        float impact = armContext?.ImpactIntensity ?? 0f;
        Vector2 drawOffset = Vector2.Zero;
        if (impact > 0.5f) {
            drawOffset = Main.rand.NextVector2Circular(impact, impact);
        }

        Vector2 viceDrawPos = npc.Center - Main.screenPosition + drawOffset;
        Rectangle viceRect = mainValue.GetRectangle(frame, 2);
        Vector2 viceOrigin = VaultUtils.GetOrig(mainValue, 2);

        int controllerId = (int)npc.ai[PrimeAiSlots.ArmHeadIndex];
        MechBossThermalRenderer.DrawOutlineHaloByController(spriteBatch, mainValue, viceDrawPos, viceRect,
            npc.rotation, viceOrigin, npc.scale, SpriteEffects.None, controllerId);

        bool shaderApplied = MechBossThermalRenderer.BeginThermalShaderByController(
            spriteBatch, mainValue, viceRect, controllerId, seed: (npc.whoAmI % 64) / 64f);
        spriteBatch.Draw(mainValue, viceDrawPos, viceRect,
            drawColor, npc.rotation, viceOrigin, npc.scale, SpriteEffects.None, 0);
        if (shaderApplied) {
            MechBossThermalRenderer.EndThermalShader(spriteBatch);
        }

        Main.EntitySpriteDraw(glowValue, viceDrawPos, viceRect,
            Color.White, npc.rotation, viceOrigin, npc.scale, SpriteEffects.None, 0);
        return false;
    }

    public override bool PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => !NPC.IsMechQueenUp;
}
