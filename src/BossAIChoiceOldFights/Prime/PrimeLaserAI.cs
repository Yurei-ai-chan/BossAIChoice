// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/PrimeLaserAI.cs at commit 6e4c39c766.

using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime;

/// <summary>The laser: single shots, quick shots, one big shot and a ring.</summary>
internal class PrimeLaserAI : PrimeArm
{
    public override int TargetID => NPCID.PrimeLaser;
    public override bool? CheckDead() => true;

    protected override PrimeArmStateBase CreateInitialState() => new LaserAimState();
    protected override int DetonationDelay => 32;
    protected override int FormationIndex => 0;

    protected override void ArmPreUpdate() {
        if (VaultUtils.isServer || armContext.ChargeGlow <= 0f || armContext.ChargeGlow >= 1f) {
            return;
        }
        if (Main.rand.NextFloat() < armContext.ChargeGlow * 0.3f) {
            Vector2 particlePos = npc.Center + armContext.AimDirection * 60f + Main.rand.NextVector2Circular(20, 20);
            Dust dust = Dust.NewDustDirect(particlePos, 1, 1, DustID.FireworkFountain_Red,
                0, 0, 100, Color.Cyan, Main.rand.NextFloat(0.8f, 1.5f));
            dust.velocity = (npc.Center + armContext.AimDirection * 80f - particlePos) * 0.1f;
            dust.noGravity = true;
        }
    }

    public override bool? Draw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        if (NPC.IsMechQueenUp) {
            return true;
        }

        bool dir = (npc.rotation + MathHelper.PiOver2).ToRotationVector2().X > 0;
        HeadPrimeAI.DrawArm(spriteBatch, npc, screenPos);
        Texture2D mainValue = OverhaulAssets.Laser.Value;
        Texture2D glowValue = OverhaulAssets.LaserGlow.Value;

        int controllerId = (int)npc.ai[PrimeAiSlots.ArmHeadIndex];
        Vector2 laserDrawPos = npc.Center - Main.screenPosition;
        Rectangle laserRect = mainValue.Bounds;
        Vector2 laserOrigin = mainValue.Size() / 2;
        SpriteEffects laserFx = dir ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

        MechBossThermalRenderer.DrawOutlineHaloByController(spriteBatch, mainValue, laserDrawPos, laserRect,
            npc.rotation, laserOrigin, npc.scale, laserFx, controllerId);

        bool shaderApplied = MechBossThermalRenderer.BeginThermalShaderByController(
            spriteBatch, mainValue, laserRect, controllerId, seed: (npc.whoAmI % 64) / 64f);
        spriteBatch.Draw(mainValue, laserDrawPos, null, drawColor,
            npc.rotation, laserOrigin, npc.scale, laserFx, 0);
        if (shaderApplied) {
            MechBossThermalRenderer.EndThermalShader(spriteBatch);
        }

        float charge = armContext?.ChargeGlow ?? 0f;
        Color glowColor = Color.White;
        if (charge > 0f) {
            glowColor = Color.Lerp(Color.White, Color.Cyan, charge) * (0.8f + charge * 0.7f);
        }

        Main.EntitySpriteDraw(glowValue, laserDrawPos, null, glowColor,
            npc.rotation, glowValue.Size() / 2, npc.scale, laserFx, 0);

        return false;
    }

    public override bool PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => !NPC.IsMechQueenUp;
}
