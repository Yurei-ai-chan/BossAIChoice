// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/PrimeDeathClawActor.cs at commit 6e4c39c766.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;

namespace BossAIChoiceOldFights.Prime;

/// <summary>
/// The two claws of the death scene. Where they are follows from the clock of the scene, the head and the caught player, so there
/// is nothing that could be left behind.
/// </summary>
internal static class PrimeDeathClaws
{
    private const int Size = 90;

    /// <returns>False when the claws are not there at this time.</returns>
    private static bool Find(HeadPrimeAI headAI, int side, out Vector2 clawPos, out float rotation, out int clawFrame, out float alpha) {
        NPC head = headAI.npc;
        int t = headAI.DeathTimer;
        Player target = headAI.DeathTargetPlayer;
        Vector2 targetCenter = target.Alives() ? target.Center : head.Center + new Vector2(0f, 300f);

        Vector2 standby = head.Center + new Vector2(side * 150f, 70f);
        Vector2 grabPoint = targetCenter + new Vector2(side * 48f, 0f);
        Vector2 aimTarget;
        alpha = 1f;

        switch (headAI.CurrentDeathPhase) {
            case PrimeDeathPhase.Summon: {
                float p = EaseOut((t - PrimeDeathState.PhaseFakeDeathEnd) / (float)(PrimeDeathState.PhaseSummonEnd - PrimeDeathState.PhaseFakeDeathEnd));
                clawPos = Vector2.Lerp(head.Center, standby, p);
                aimTarget = head.Center + (clawPos - head.Center) * 2f;
                clawFrame = 0;
                break;
            }
            case PrimeDeathPhase.Lunge: {
                float p = EaseOut((t - PrimeDeathState.PhaseSummonEnd) / (float)(PrimeDeathState.PhaseLungeEnd - PrimeDeathState.PhaseSummonEnd));
                clawPos = Vector2.Lerp(standby, grabPoint, p);
                aimTarget = targetCenter;
                clawFrame = p > 0.55f ? 1 : 0;
                break;
            }
            case PrimeDeathPhase.Drag:
            case PrimeDeathPhase.Roar: {
                clawPos = grabPoint;
                if (headAI.CurrentDeathPhase == PrimeDeathPhase.Roar) {
                    clawPos += Main.rand.NextVector2Circular(3f, 3f);
                }
                aimTarget = targetCenter;
                clawFrame = 1;
                break;
            }
            case PrimeDeathPhase.Finale: {
                float p = (t - PrimeDeathState.PhaseRoarEnd) / (float)(PrimeDeathState.PhaseFinaleEnd - PrimeDeathState.PhaseRoarEnd);
                Vector2 outward = new Vector2(side, -0.35f).SafeNormalize(Vector2.UnitX * side);
                clawPos = grabPoint + outward * p * 280f;
                aimTarget = clawPos + outward;
                clawFrame = 1;
                alpha = MathHelper.Clamp(1f - p * 1.2f, 0f, 1f);
                break;
            }
            default:
                clawPos = default;
                rotation = 0f;
                clawFrame = 0;
                return false;
        }

        rotation = (aimTarget - clawPos).SafeNormalize(Vector2.UnitY).ToRotation() - MathHelper.PiOver2;
        return true;
    }

    /// <summary>When he explodes, both claws let go of the player.</summary>
    internal static void Shatter(HeadPrimeAI headAI) {
        for (int side = -1; side <= 1; side += 2) {
            if (!Find(headAI, side, out Vector2 pos, out _, out _, out _)) {
                continue;
            }
            Color warm = new Color(255, 110, 50);
            PRTLoader.NewParticle<PRT_MechExplosion>(pos, Vector2.Zero, warm, 2f).Configure(30, warm);
            for (int i = 0; i < 22; i++) {
                Vector2 vel = Main.rand.NextVector2Circular(1f, 1f) * Main.rand.NextFloat(3f, 10f);
                PRTLoader.NewParticle<PRT_Spark>(pos, vel,
                    Color.Lerp(warm, Color.LightGoldenrodYellow, Main.rand.NextFloat()),
                    Main.rand.NextFloat(1f, 1.7f)).Configure(true, Main.rand.Next(14, 26));
            }
        }
    }

    private static float EaseOut(float p) {
        p = MathHelper.Clamp(p, 0f, 1f);
        return 1f - MathF.Pow(1f - p, 3f);
    }

    internal static void Draw(SpriteBatch spriteBatch, HeadPrimeAI headAI) {
        for (int side = -1; side <= 1; side += 2) {
            if (!Find(headAI, side, out Vector2 claw, out float rotation, out int clawFrame, out float alpha)) {
                continue;
            }
            Color armColor = Lighting.GetColor((int)(claw.X / 16f), (int)(claw.Y / 16f)) * alpha;

            DrawNativeStyleArm(spriteBatch, headAI.npc, claw, side, armColor, alpha);

            Texture2D pliers = OverhaulAssets.Vice.Value;
            Texture2D pliersGlow = OverhaulAssets.ViceGlow.Value;
            Rectangle rect = pliers.GetRectangle(clawFrame, 2);
            Vector2 origin = VaultUtils.GetOrig(pliers, 2);
            Vector2 drawPos = claw - Main.screenPosition;
            spriteBatch.Draw(pliers, drawPos, rect, armColor, rotation, origin, 1f, SpriteEffects.None, 0f);
            spriteBatch.Draw(pliersGlow, drawPos, rect, Color.White * alpha, rotation, origin, 1f, SpriteEffects.None, 0f);
        }
    }

    private static void DrawNativeStyleArm(SpriteBatch spriteBatch, NPC head, Vector2 claw, int side, Color armColor, float alpha) {
        Vector2 joint = claw + new Vector2(-5f * side, 20f - Size / 2f);
        Vector2 drawOrigin = new Vector2(TextureAssets.BoneArm.Width() * 0.5f, TextureAssets.BoneArm.Height() * 0.5f);
        Rectangle drawRect = new Rectangle(0, 0, TextureAssets.BoneArm.Width(), TextureAssets.BoneArm.Height());

        for (int k = 0; k < 2; k++) {
            float toHeadX = head.Center.X - joint.X;
            float toHeadY = head.Center.Y - joint.Y;
            float segmentLength;

            if (k == 0) {
                toHeadX -= 200f * side;
                toHeadY += 130f;
                segmentLength = 92f;
            }
            else {
                toHeadX -= 50f * side;
                toHeadY += 80f;
                segmentLength = 60f;
            }

            float distance = MathF.Sqrt(toHeadX * toHeadX + toHeadY * toHeadY);
            if (distance < 1f) {
                continue;
            }

            float step = segmentLength / distance;
            joint.X += toHeadX * step;
            joint.Y += toHeadY * step;

            float rotation = MathF.Atan2(toHeadY, toHeadX) - MathHelper.PiOver2;
            Texture2D tex = (k == 0 ? OverhaulAssets.Forearm : OverhaulAssets.UpperArm).Value;
            Texture2D glow = (k == 0 ? OverhaulAssets.ForearmGlow : OverhaulAssets.UpperArmGlow).Value;
            SpriteEffects effects = k == 1 ? SpriteEffects.None : SpriteEffects.FlipVertically;
            Vector2 drawPos = joint - Main.screenPosition;

            spriteBatch.Draw(tex, drawPos, drawRect, armColor, rotation, drawOrigin, 1f, effects, 0f);
            spriteBatch.Draw(glow, drawPos, drawRect, Color.White * alpha, rotation, drawOrigin, 1f, effects, 0f);

            if (k == 0) {
                joint.X += toHeadX * step / 2f;
                joint.Y += toHeadY * step / 2f;
            }
        }
    }
}
