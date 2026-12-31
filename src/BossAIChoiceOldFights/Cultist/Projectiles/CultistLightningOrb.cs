// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Projectiles/CultistLightningOrb.cs at commit b1e67bdfad.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.Projectiles;

/// <summary>A ball of lightning. It charges first, then it hurts. Two that are linked have lightning between them, and one without a link shoots sparks at the nearest player.</summary>
/// <remarks>ai[0]: how long it charges, [1]: identity of the linked one + 1, or 0, [2]: how long it hurts</remarks>
internal class CultistLightningOrb : ModProjectile
{
    public override string Texture => CultistAssets.NoPicture;

    private const int FadeTime = 22;
    private const int ZapInterval = 54;
    private const int ZapCue = 14;
    private const float BeamHitWidth = 22f;

    private int ChargeTime => Math.Max((int)Projectile.ai[0], 20);
    private int ActiveTime => Projectile.ai[2] > 0f ? (int)Projectile.ai[2] : 120;
    private int PartnerIdentity => (int)Projectile.ai[1] - 1;
    private bool Linked => Projectile.ai[1] >= 1f;

    private float Timer => Projectile.localAI[0];
    private bool Activated => Timer > ChargeTime;
    private bool Fading => Timer > ChargeTime + ActiveTime;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 800;

    public override void SetDefaults() {
        Projectile.width = Projectile.height = 56;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 600;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    private Projectile FindPartner() {
        if (!Linked) {
            return null;
        }
        foreach (var p in Main.ActiveProjectiles) {
            if (p.type == Projectile.type && p.identity == PartnerIdentity) {
                return p;
            }
        }
        return null;
    }

    /// <summary>Only one of the two draws the lightning between them and hurts with it.</summary>
    private bool OwnsBeam(Projectile partner) {
        bool mutual = (int)partner.ai[1] - 1 == Projectile.identity;
        return !mutual || Projectile.identity < partner.identity;
    }

    private static bool IsLive(Projectile p) {
        int charge = Math.Max((int)p.ai[0], 20);
        int active = p.ai[2] > 0f ? (int)p.ai[2] : 120;
        return p.localAI[0] > charge && p.localAI[0] <= charge + active;
    }

    public override void AI() {
        Projectile.localAI[0]++;
        Projectile.velocity = Vector2.Zero;

        if ((int)Timer == 1) {
            Projectile.localAI[1] = Projectile.damage;
            Projectile.timeLeft = ChargeTime + ActiveTime + FadeTime;
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Item121 with { Volume = 0.45f, Pitch = -0.35f, MaxInstances = 6 }, Projectile.Center);
            }
        }

        if (!VaultUtils.isServer) {
            Projectile.damage = Activated && !Fading ? (int)Projectile.localAI[1] : 0;
        }

        if (!Activated && !VaultUtils.isServer) {
            if (Main.rand.NextBool(3)) {
                Vector2 start = Projectile.Center + Main.rand.NextVector2CircularEdge(60f, 60f);
                PRTLoader.NewParticle<PRT_CultistRune>(start, Vector2.Zero,
                    CultistPalette.ThunderMain, Main.rand.NextFloat(0.4f, 0.7f))
                    ?.Configure(Projectile.Center, 0.22f, 12);
            }
            if (Main.rand.NextBool(4)) {
                PRTLoader.NewParticle<PRT_CultistVolt>(Projectile.Center + Main.rand.NextVector2Circular(30f, 30f),
                    Main.rand.NextVector2Circular(0.8f, 0.8f), CultistPalette.ThunderBright,
                    Main.rand.NextFloat(0.4f, 0.7f))?.Configure(Main.rand.Next(8, 14));
            }
        }

        if ((int)Timer == ChargeTime + 1 && !VaultUtils.isServer) {
            SoundEngine.PlaySound(SoundID.Item121 with { Volume = 0.9f, Pitch = 0.1f, MaxInstances = 6 }, Projectile.Center);
            PRTLoader.NewParticle<PRT_StarPulseRing>(Projectile.Center, Vector2.Zero,
                CultistPalette.ThunderBright, 0.07f)?.Configure(0.07f, 0.9f, 14);
        }

        if (Activated && !Fading && !Linked) {
            int zapAge = (int)Timer - ChargeTime + Projectile.identity % 27;
            int untilZap = ZapInterval - zapAge % ZapInterval;
            if (untilZap <= ZapCue && !VaultUtils.isServer && Main.rand.NextBool(2)) {
                PRTLoader.NewParticle<PRT_CultistVolt>(Projectile.Center + Main.rand.NextVector2Circular(26f, 26f),
                    Main.rand.NextVector2Circular(1.6f, 1.6f), CultistPalette.ThunderBright,
                    Main.rand.NextFloat(0.5f, 0.9f))?.Configure(Main.rand.Next(6, 12));
            }
            if (zapAge % ZapInterval == 0) {
                if (!VaultUtils.isServer) {
                    SoundEngine.PlaySound(SoundID.Item94 with { Volume = 0.55f, Pitch = 0.25f, MaxInstances = 6 }, Projectile.Center);
                    CultistRenderHelper.CastBurst(Projectile.Center, Vector2.UnitY, CultistElement.Thunder, 0.8f);
                }
                if (!VaultUtils.isClient) {
                    int idx = Player.FindClosest(Projectile.position, Projectile.width, Projectile.height);
                    Player target = Main.player[idx];
                    if (target.Alives()) {
                        Vector2 aim = (target.Center + target.velocity * 10f - Projectile.Center).SafeNormalize(Vector2.UnitY);
                        Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, aim * 7.6f,
                            ModContent.ProjectileType<CultistArcSpark>(), (int)Projectile.localAI[1], 0f, Main.myPlayer,
                            (float)CultistElement.Thunder, 0f);
                    }
                }
            }
        }

        if (Activated && !Fading && Linked && !VaultUtils.isServer && Main.rand.NextBool(5)) {
            Projectile partner = FindPartner();
            if (partner != null && OwnsBeam(partner) && IsLive(partner)) {
                Vector2 pos = Vector2.Lerp(Projectile.Center, partner.Center, Main.rand.NextFloat());
                PRTLoader.NewParticle<PRT_CultistVolt>(pos, Main.rand.NextVector2Circular(1f, 1f),
                    CultistPalette.ThunderBright, Main.rand.NextFloat(0.4f, 0.7f))?.Configure(Main.rand.Next(6, 12));
            }
        }

        if ((int)Timer % 30 == 0 && !NPC.AnyNPCs(NPCID.CultistBoss)) {
            Projectile.Kill();
            return;
        }

        Lighting.AddLight(Projectile.Center, new Vector3(0.4f, 0.85f, 0.9f) * Opacity());
    }

    private float Opacity() {
        float fadeIn = MathHelper.Clamp(Timer / (ChargeTime * 0.6f), 0f, 1f);
        float fadeOut = Fading ? MathHelper.Clamp(1f - (Timer - ChargeTime - ActiveTime) / FadeTime, 0f, 1f) : 1f;
        return fadeIn * fadeOut;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
        if (Activated && !Fading && projHitbox.Intersects(targetHitbox)) {
            return true;
        }
        if (Activated && !Fading && Linked) {
            Projectile partner = FindPartner();
            if (partner != null && OwnsBeam(partner) && IsLive(partner)) {
                float _ = 0f;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                    Projectile.Center, partner.Center, BeamHitWidth, ref _)) {
                    return true;
                }
            }
        }
        return false;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) {
        target.AddBuff(BuffID.Electrified, 60);
    }

    public override void OnKill(int timeLeft) {
        if (VaultUtils.isServer) {
            return;
        }
        CultistRenderHelper.ElementImpact(Projectile.Center, CultistElement.Thunder, 0.9f);
        SoundEngine.PlaySound(SoundID.Item94 with { Volume = 0.4f, Pitch = -0.1f, MaxInstances = 6 }, Projectile.Center);
        for (int i = 0; i < 4; i++) {
            float ang = MathHelper.TwoPi * i / 4f + Main.rand.NextFloat(-0.4f, 0.4f);
            PRTLoader.NewParticle<PRT_CultistArcTrace>(Projectile.Center, Vector2.Zero,
                CultistPalette.ThunderMain, Main.rand.NextFloat(0.7f, 1.1f))
                ?.Configure(ang, Main.rand.NextFloat(28f, 52f), Main.rand.Next(12, 20));
        }
    }

    public override bool PreDraw(ref Color lightColor) {
        SpriteBatch sb = Main.spriteBatch;
        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        float opacity = Opacity();
        float chargeT = MathHelper.Clamp(Timer / ChargeTime, 0f, 1f);
        Projectile partner = Linked ? FindPartner() : null;
        bool beamOwner = partner != null && OwnsBeam(partner);

        float swell = 0f;
        if (Activated && !Fading && !Linked) {
            int zapAge = (int)Timer - ChargeTime + Projectile.identity % 27;
            int untilZap = ZapInterval - zapAge % ZapInterval;
            if (untilZap <= ZapCue) {
                swell = 1f - untilZap / (float)ZapCue;
            }
        }

        CultistRenderHelper.BeginAdditive(sb);
        Texture2D glow = CultistAssets.SoftGlow.Value;
        sb.Draw(glow, drawPos, null, CultistPalette.ThunderDeep * (0.3f * opacity),
            0f, glow.Size() / 2f, 0.62f + 0.1f * swell, SpriteEffects.None, 0f);

        if (partner != null && beamOwner) {
            if (!Activated) {
                Texture2D line = CultistAssets.LightShot.Value;
                Vector2 span = partner.Center - Projectile.Center;
                sb.Draw(line, drawPos, null, CultistPalette.ThunderMain * (0.1f + 0.24f * chargeT),
                    span.ToRotation(), new Vector2(0f, line.Height / 2f),
                    new Vector2(span.Length() / line.Width, 0.07f + 0.05f * chargeT), SpriteEffects.None, 0f);
            }
            else if (!Fading && IsLive(partner)) {
                CultistRenderHelper.DrawLightningBetween(sb, Projectile.Center, partner.Center,
                    CultistPalette.ThunderMain, CultistPalette.ThunderBright,
                    Projectile.identity * 13 + partner.identity, opacity);
            }
        }
        CultistRenderHelper.EndAdditive(sb);

        Main.instance.LoadProjectile(ProjectileID.CultistBossLightningOrb);
        Texture2D tex = TextureAssets.Projectile[ProjectileID.CultistBossLightningOrb].Value;
        int fh = tex.Height / 4;
        Rectangle src = new(0, (int)(Timer / 5f) % 4 * fh, tex.Width, fh);
        float scale = (0.55f + 0.45f * chargeT + 0.14f * swell) * Projectile.scale;
        sb.Draw(tex, drawPos, src, new Color(255, 255, 255, 0) * opacity, 0f,
            new Vector2(tex.Width / 2f, fh / 2f), scale, SpriteEffects.None, 0f);

        return false;
    }
}
