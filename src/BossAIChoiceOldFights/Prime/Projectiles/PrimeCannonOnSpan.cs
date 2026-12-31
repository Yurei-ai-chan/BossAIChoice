// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/Projectiles/Boss/SkeletronPrime/PrimeCannonOnSpan.cs at commit 6e4c39c766.

using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime.Projectiles;

/// <summary>
/// A red line that shows where a rocket will fly. When its time is over it becomes that rocket. <c>ai[0]</c>: the NPC that it stays
/// at, or -1; <c>ai[1]</c>: the player that it turns to, or -1; <c>ai[2]</c>: how far it aims beside that player.
/// </summary>
internal class PrimeCannonOnSpan : ModProjectile
{
    // Never drawn. The game wants a picture for each projectile.
    public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.RocketSkeleton}";
    private int scaleTimer = 0;
    private int scaleIndex = 0;
    private bool formeNPC;
    private const int disengage = 20;
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2000;
    public override void SetDefaults() {
        Projectile.width = 10;
        Projectile.height = 10;
        Projectile.hostile = true;
        Projectile.scale = 1f;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = disengage + 40;
        Projectile.alpha = 0;
    }

    // The cannon arm lets a single line stay longer, and the game does not send that by itself.
    public override void SendExtraAI(BinaryWriter writer) => writer.Write((short)Projectile.timeLeft);

    public override void ReceiveExtraAI(BinaryReader reader) => Projectile.timeLeft = reader.ReadInt16();

    public override void AI() {
        ((int)Projectile.ai[0]).TryGetNPC(out NPC npc);
        if (Projectile.localAI[0] == 0) {
            if (npc.Alives()) {
                formeNPC = true;
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
        }

        if (npc.Alives()) {
            Projectile.Center = npc.Center;
        }
        else if (formeNPC) {
            Projectile.Kill();
        }

        Projectile.scale += 0.05f;
        if (Projectile.alpha < 255) {
            Projectile.alpha += 15;
        }

        if (scaleTimer < 8 && scaleIndex == 0) {
            scaleTimer++;
        }

        if (Projectile.timeLeft < disengage) {
            scaleIndex = 1;
        }
        else {
            ((int)Projectile.ai[1]).TryGetPlayer(out Player player);
            if (player.Alives()) {
                Vector2 toSet = Projectile.Center.To(player.Center);
                Projectile.rotation = MathHelper.WrapAngle(Projectile.rotation);
                Projectile.rotation += MathHelper.WrapAngle(toSet.ToRotation() + Projectile.ai[2] - Projectile.rotation) * 0.03f;
            }
        }

        if (scaleIndex > 0) {
            if (--scaleTimer <= 0) {
                Projectile.Kill();
            }
        }

        Projectile.localAI[0]++;
    }

    public override void OnKill(int timeLeft) {
        SoundEngine.PlaySound(SoundID.Item62, Projectile.Center);
        if (!VaultUtils.isClient) {
            bool inGround = Framing.GetTileSafely(Projectile.Center).HasSolidTile();
            Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, Projectile.rotation.ToRotationVector2() * 13
                    , ModContent.ProjectileType<RocketSkeleton>(), Projectile.damage, 0f, Main.myPlayer, Projectile.ai[1], 2, inGround ? 1 : 0);
        }
    }

    public override bool PreDraw(ref Color lightColor) {
        if (scaleTimer < 0) {
            return false;
        }

        Texture2D tex = OverhaulAssets.LaserLine.Value;
        Color drawColor = Color.IndianRed;
        drawColor.A = 0;
        Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, drawColor
            , Projectile.rotation, new Vector2(0, tex.Height / 2f), new Vector2(1000, scaleTimer * 0.02f), SpriteEffects.None, 0);

        return false;
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs
        , List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) => behindNPCsAndTiles.Add(index);
}
