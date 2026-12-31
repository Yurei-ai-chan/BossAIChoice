// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalMechanicalEye/TwinsAIController.cs at commit 6e4c39c766.

using InnoVault.GameSystem;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime.Twins;

/// <summary>
/// One of the Twins while they help Skeletron Prime. They have no fight of their own here: what they do follows from what he does
/// (<see cref="TwinsAccompanyHandler"/>).
/// </summary>
internal abstract class TwinsHelperAI : NPCOverride
{
    /// <summary>The numbers in ai[]. The rest of them belongs to the attacks of the handler.</summary>
    internal const int Stage = 0, DebutClock = 1, CalledWhileArmed = 11;
    internal const int StageNew = 0, StageDebut = 1, StageBattle = 2, StageNoPlayer = 4;

    private TwinsAccompanyHandler accompanyHandler;
    private Player player;
    private int frameIndex;
    private int frameCount;
    private bool soloRage;

    internal bool IsSpazmatism => TargetID == NPCID.Spazmatism;
    internal Color GlowColor => IsSpazmatism ? Color.OrangeRed : Color.BlueViolet;
    protected abstract int PartnerType { get; }
    protected abstract Texture2D GetTexture(bool secondPhase);

    public sealed override bool CanOverride() => OverhaulPrime.AreTwinsOurs;

    public sealed override void SetProperty() {
        npc.realLife = -1;

        for (int i = 0; i < ai.Length; i++) {
            ai[i] = 0;
        }

        NPC prime = FindPrime();
        ai[CalledWhileArmed] = prime != null && prime.ai[PrimeAiSlots.HeadPhase] != PrimePhase.Rage ? 1 : 0;
        npc.life = npc.lifeMax = PrimeNumbers.EyeLife(npc.lifeMax);

        player = null;
        soloRage = false;
        accompanyHandler = new TwinsAccompanyHandler(this);
    }

    /// <summary>The head that they help, or null.</summary>
    internal static NPC FindPrime() {
        foreach (NPC n in Main.ActiveNPCs) {
            if (n.type == NPCID.SkeletronPrime) {
                return n;
            }
        }
        return null;
    }

    /// <summary>He has lost his arms. Then the eyes look like in their second phase.</summary>
    internal static bool IsSecondPhase() {
        NPC prime = FindPrime();
        return prime != null && prime.ai[PrimeAiSlots.HeadPhase] == PrimePhase.Rage;
    }

    /// <summary>Moves an eye without letting it touch anybody</summary>
    internal static void SetEyeValue(NPC eye, Player player, Vector2 toPoint, Vector2 toTarget) {
        float targetRotation = toTarget.ToRotation() - MathHelper.PiOver2;
        eye.damage = 0;
        eye.position += player.velocity;
        eye.Center = Vector2.Lerp(eye.Center, toPoint, 0.1f);
        eye.velocity = toTarget.UnitVector() * 0.01f;
        eye.rotation = eye.rotation.RotTowards(targetRotation, 0.2f);
    }

    private void FindPlayer() {
        // When somebody leaves a server, a new Player takes their place in the list, and the one kept here would stay alive for ever.
        if (player.Alives() && Main.player[player.whoAmI] == player) {
            return;
        }
        npc.TargetClosest(true);
        player = Main.player[npc.target];
    }

    public sealed override bool AI() {
        if (++frameCount > 5) {
            frameIndex = (frameIndex + 1) % 4;
            frameCount = 0;
        }
        npc.spriteDirection = Math.Sign((npc.rotation + MathHelper.PiOver2).ToRotationVector2().X);

        FindPlayer();
        if (!player.Alives()) {
            if (ai[Stage] != StageNoPlayer) {
                ai[DebutClock] = 0;
            }
            ai[Stage] = StageNoPlayer;
            npc.netUpdate = true;
        }

        CheckSoloRageMode();
        return accompanyHandler.Update(npc, player);
    }

    /// <summary>The other eye is gone while he has no arms any more: this one roars. Only for the look.</summary>
    private void CheckSoloRageMode() {
        if (soloRage || !IsSecondPhase() || NPC.AnyNPCs(PartnerType)) {
            return;
        }
        soloRage = true;
        if (VaultUtils.isServer) {
            return;
        }

        SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.3f, Volume = 1.5f }, npc.Center);
        for (int i = 0; i < 30; i++) {
            Vector2 vel = (MathHelper.TwoPi / 30f * i).ToRotationVector2() * 8f;
            Dust dust = Dust.NewDustDirect(npc.Center, 1, 1, IsSpazmatism ? DustID.SolarFlare : DustID.Vortex,
                vel.X, vel.Y, 0, default, 2.5f);
            dust.noGravity = true;
        }
    }

    /// <summary>The entrance: from below to one side of the player, then across to the other side while the life fills up.</summary>
    /// <returns>Whether it is still going on.</returns>
    internal bool ExecuteDebutSequence() {
        if (ai[DebutClock] == 0) {
            npc.life = 1;
            npc.Center = player.Center;
            npc.Center += IsSpazmatism ? new Vector2(-1200, 1000) : new Vector2(1200, 1000);
        }

        npc.damage = 0;
        npc.dontTakeDamage = true;

        Vector2 toTarget = npc.Center.To(player.Center);
        npc.rotation = toTarget.ToRotation() - MathHelper.PiOver2;
        npc.velocity = Vector2.Zero;
        npc.position += player.velocity;
        Vector2 toPoint;

        if (ai[DebutClock] < 60) {
            toPoint = player.Center + new Vector2(IsSpazmatism ? 500 : -500, 500);
        }
        else {
            toPoint = player.Center + new Vector2(IsSpazmatism ? -500 : 500, -500);

            if (ai[DebutClock] > 90) {
                int addNum = (int)(npc.lifeMax / 80f);
                if (npc.life >= npc.lifeMax) {
                    npc.life = npc.lifeMax;
                }
                else {
                    Lighting.AddLight(npc.Center, GlowColor.ToVector3());
                    npc.life += addNum;
                    CombatText.NewText(npc.Hitbox, CombatText.HealLife, addNum);
                }
            }
        }

        if (ai[DebutClock] > 180) {
            npc.dontTakeDamage = false;
            npc.damage = npc.defDamage;
            ai[Stage] = StageBattle;
            ai[DebutClock] = 0;
            npc.netUpdate = true;
            return false;
        }

        npc.Center = Vector2.Lerp(npc.Center, toPoint, 0.065f);
        ai[DebutClock]++;
        return true;
    }

    public sealed override bool? CheckDead() {
        npc.dontTakeDamage = false;
        return true;
    }

    // It leaves by itself when he is gone.
    public sealed override bool CheckActive() => false;

    public sealed override bool? Draw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        bool secondPhase = IsSecondPhase();
        if (soloRage) {
            MechBossVisualState.Push(npc.whoAmI, MechBossVisualMode.Idle, 0.55f);
        }

        Texture2D texture = GetTexture(secondPhase);
        Rectangle frame = texture.Frame(1, 4, 0, frameIndex);
        Vector2 origin = frame.Size() / 2f;
        SpriteEffects effects = npc.spriteDirection > 0 ? SpriteEffects.None : SpriteEffects.FlipVertically;
        float drawRotation = npc.rotation + MathHelper.PiOver2;

        for (int i = 0; i < npc.oldPos.Length; i++) {
            float trailOpacity = 0.2f * (1f - (float)i / npc.oldPos.Length);
            Vector2 drawPos = npc.oldPos[i] + npc.Size / 2f - Main.screenPosition;
            Main.EntitySpriteDraw(texture, drawPos, frame, Color.White * trailOpacity, drawRotation, origin, npc.scale, effects, 0);
        }

        Vector2 mainDrawPos = npc.Center - Main.screenPosition;
        MechBossThermalRenderer.DrawOutlineHaloByController(spriteBatch, texture, mainDrawPos, frame,
            drawRotation, origin, npc.scale, effects, npc.whoAmI);
        bool shaderApplied = MechBossThermalRenderer.BeginThermalShaderByController(
            spriteBatch, texture, frame, npc.whoAmI, (npc.whoAmI % 64) / 64f);
        spriteBatch.Draw(texture, mainDrawPos, frame, Color.White, drawRotation, origin, npc.scale, effects, 0f);
        if (shaderApplied) {
            MechBossThermalRenderer.EndThermalShader(spriteBatch);
        }
        return false;
    }
}

internal sealed class SpazmatismHelperAI : TwinsHelperAI
{
    public override int TargetID => NPCID.Spazmatism;
    protected override int PartnerType => NPCID.Retinazer;
    protected override Texture2D GetTexture(bool secondPhase)
        => (secondPhase ? OverhaulAssets.SpazmatismSecond : OverhaulAssets.Spazmatism).Value;
    public override void BossHeadSlot(ref int index) => OverhaulAssets.UseSpazmatismHead(IsSecondPhase(), ref index);
}

internal sealed class RetinazerHelperAI : TwinsHelperAI
{
    public override int TargetID => NPCID.Retinazer;
    protected override int PartnerType => NPCID.Spazmatism;
    protected override Texture2D GetTexture(bool secondPhase)
        => (secondPhase ? OverhaulAssets.RetinazerSecond : OverhaulAssets.Retinazer).Value;
    public override void BossHeadSlot(ref int index) => OverhaulAssets.UseRetinazerHead(IsSecondPhase(), ref index);
}
