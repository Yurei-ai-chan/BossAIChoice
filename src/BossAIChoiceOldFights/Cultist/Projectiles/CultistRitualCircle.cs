// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Projectiles/CultistRitualCircle.cs at commit b1e67bdfad.

using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist.Projectiles;

/// <summary>The circle of the great ritual. It shows how far the ritual is, and a thread of light leads from it to the real cultist.</summary>
/// <remarks>ai[0]: his place in Main.npc, [1]: 1 when it breaks</remarks>
internal class CultistRitualCircle : ModProjectile
{
    public override string Texture => CultistAssets.NoPicture;

    internal const int GrowTime = 60;
    internal const int EndFadeTime = 40;
    private const int BreakTime = 34;

    private float spin;
    private float breakTimer;
    private float lastProgress;
    private float punishFlash;

    private NPC Boss {
        get {
            int idx = (int)Projectile.ai[0];
            if (idx < 0 || idx >= Main.maxNPCs) {
                return null;
            }
            NPC boss = Main.npc[idx];
            return boss.active && boss.type == NPCID.CultistBoss ? boss : null;
        }
    }

    public override void SetDefaults() {
        Projectile.width = Projectile.height = 120;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 1200;
        // Also for somebody who joins now
        Projectile.netImportant = true;
    }

    private float GrowProgress => MathHelper.Clamp(Projectile.localAI[0] / GrowTime, 0f, 1f);

    public override void AI() {
        NPC boss = Boss;
        if (boss == null) {
            Projectile.Kill();
            return;
        }

        if (Projectile.localAI[0] == 0f && VaultUtils.isClient && GetBossAI(boss) is { StateTimer: > GrowTime } bossAI) {
            Projectile.localAI[0] = bossAI.StateTimer;
        }
        Projectile.localAI[0]++;
        spin += 0.012f + RitualProgress(boss) * 0.05f;

        if (Projectile.localAI[0] == 1 && !VaultUtils.isServer) {
            SoundEngine.PlaySound(SoundID.Item123 with { Volume = 1f }, Projectile.Center);
        }

        if (Projectile.ai[1] >= 1f) {
            breakTimer++;
            if (breakTimer == 1 && !VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Shatter with { Volume = 1.1f, Pitch = -0.3f }, Projectile.Center);
                var element = ElementOf(boss);
                for (int i = 0; i < 26; i++) {
                    Vector2 vel = Main.rand.NextVector2Unit() * Main.rand.NextFloat(3f, 12f);
                    PRTLoader.NewParticle<PRT_CultistShard>(Projectile.Center + Main.rand.NextVector2Circular(220f, 90f),
                        vel, CultistPalette.Main(element), Main.rand.NextFloat(0.8f, 1.6f))?.Configure(Main.rand.Next(26, 44));
                }
            }
            if (breakTimer >= BreakTime) {
                Projectile.Kill();
            }
            return;
        }

        float progress = RitualProgress(boss);

        // A clone was hit: the ritual jumps ahead.
        if (!VaultUtils.isServer && lastProgress > 0f && progress - lastProgress > 0.03f && progress < 0.99f) {
            punishFlash = 1f;
            spin += 0.35f;
            SoundEngine.PlaySound(SoundID.Zombie104 with { Volume = 0.8f, Pitch = 0.5f, MaxInstances = 3 }, Projectile.Center);
            PRTLoader.NewParticle<PRT_StarPulseRing>(Projectile.Center, Vector2.Zero,
                new Color(255, 70, 60), 0.12f)?.Configure(0.12f, 1.4f, 16);
        }
        if (!VaultUtils.isServer && punishFlash < 1f) {
            for (int m = 1; m <= 3; m++) {
                float mark = m * 0.25f;
                if (lastProgress < mark && progress >= mark) {
                    var element = ElementOf(boss);
                    PRTLoader.NewParticle<PRT_StarPulseRing>(Projectile.Center, Vector2.Zero,
                        CultistPalette.Bright(element), 0.09f)?.Configure(0.09f, 1.1f, 18);
                    CultistRenderHelper.ChantVoice(Projectile.Center, 0.85f, -0.3f + m * 0.22f);
                    spin += 0.15f;
                }
            }
        }
        lastProgress = progress;
        punishFlash = Math.Max(punishFlash - 0.06f, 0f);
        if (!VaultUtils.isServer && progress < 0.72f) {
            float density = (float)Math.Sqrt(Math.Max(progress, 0.05f)) * 1.4f;
            CultistRenderHelper.ConvergeRunes(Projectile.Center, 480f, ElementOf(boss), density);
            CultistRenderHelper.ConvergeRunes(Projectile.Center, 480f, ElementOf(boss), density);
        }

        if (Projectile.localAI[1] == 0f && progress >= 0.995f) {
            Projectile.localAI[1] = 1f;
            CultistScreenFX.PushFlash(0.9f, 28);
            CultistScreenFX.Punch(Projectile.Center, 11f, 20, "CultistRitualDone");
            if (!VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Zombie105 with { Volume = 1.2f, Pitch = -0.4f }, Projectile.Center);
                SoundEngine.PlaySound(SoundID.Roar with { Volume = 1f, Pitch = -0.2f }, Projectile.Center);
                CultistRenderHelper.ElementImpact(Projectile.Center, ElementOf(boss), 2.6f);
            }
        }

        if (!VaultUtils.isServer) {
            int chantInterval = (int)MathHelper.Lerp(52f, 20f, progress);
            if ((int)Projectile.localAI[0] % Math.Max(chantInterval, 12) == 0) {
                CultistRenderHelper.ChantVoice(Projectile.Center, 0.7f, MathHelper.Lerp(-0.25f, 0.3f, progress));
            }
        }

        Lighting.AddLight(Projectile.Center, CultistPalette.Main(ElementOf(boss)).ToVector3() * (0.8f + progress));
    }

    private static CultistBossAI GetBossAI(NPC boss) => boss.TryGetOverride(out CultistBossAI ai) ? ai : null;

    private static float RitualProgress(NPC boss) => GetBossAI(boss)?.Context?.RitualProgress ?? 0f;

    private static CultistElement ElementOf(NPC boss) => GetBossAI(boss)?.Context?.Element ?? CultistElement.Fire;

    public override bool PreDraw(ref Color lightColor) {
        NPC boss = Boss;
        if (boss == null) {
            return false;
        }
        CultistElement element = ElementOf(boss);
        float progress = RitualProgress(boss);
        float breakGrade = Projectile.ai[1] >= 1f ? breakTimer / (float)BreakTime : 0f;
        float endFade = Projectile.timeLeft < EndFadeTime ? Projectile.timeLeft / (float)EndFadeTime : 1f;
        float alpha = (1f - breakGrade) * endFade;

        float flash = Math.Max(progress > 0.95f ? (progress - 0.95f) * 20f : 0f, punishFlash);
        CultistRenderHelper.DrawSigil(Main.spriteBatch, Projectile.Center, 340f, element,
            GrowProgress * (0.4f + progress * 0.6f), spin, flash, breakGrade, alpha);

        if (breakGrade <= 0f && GrowProgress > 0.6f) {
            SpriteBatch sb = Main.spriteBatch;
            CultistRenderHelper.BeginAdditive(sb);
            Texture2D line = CultistAssets.LightShot.Value;
            Texture2D glowTex = CultistAssets.SoftGlow.Value;
            Vector2 toBoss = boss.Center - Projectile.Center;
            float len = toBoss.Length();
            float rot = toBoss.ToRotation();
            float pulse = 0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 6f);
            float strength = MathHelper.Clamp(progress * 2f, 0.2f, 1f) * endFade;
            Color deepCol = CultistPalette.Main(element) * (0.13f * strength);
            Color brightCol = CultistPalette.Bright(element) * ((0.18f + 0.12f * pulse) * strength);
            if (punishFlash > 0.01f) {
                brightCol = Color.Lerp(brightCol, new Color(255, 70, 60), punishFlash * 0.7f) * (1f + punishFlash);
            }
            Vector2 origin = new(0f, line.Height / 2f);
            Vector2 start = Projectile.Center - Main.screenPosition;
            sb.Draw(line, start, null, deepCol, rot, origin, new Vector2(len / line.Width, 0.34f), SpriteEffects.None, 0f);
            sb.Draw(line, start, null, brightCol, rot, origin, new Vector2(len / line.Width, 0.13f), SpriteEffects.None, 0f);
            float flowSpeed = 0.35f + progress * 0.9f;
            for (int i = 0; i < 3; i++) {
                float ft = (Main.GlobalTimeWrappedHourly * flowSpeed + i / 3f) % 1f;
                Vector2 beadPos = start + rot.ToRotationVector2() * (len * ft);
                float beadFade = (float)Math.Sin(ft * MathHelper.Pi);
                sb.Draw(glowTex, beadPos, null, brightCol * (0.9f * beadFade), 0f,
                    glowTex.Size() / 2f, 0.16f + 0.08f * beadFade, SpriteEffects.None, 0f);
            }
            CultistRenderHelper.EndAdditive(sb);
        }
        return false;
    }
}
