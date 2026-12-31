// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/CultistSacrificePlayer.cs at commit b1e67bdfad.

using MonoMod.Cil;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist;

/// <summary>
/// The player whom the seal has caught. Each player does this for themselves, because their own computer decides where they are. In every
/// update it is asked again whether a cultist holds them now. As soon as none does, they are let go.
/// </summary>
/// <remarks>
/// In the old fight the three hits never came, because whoever is held is immune. Here they do: 64, 64 and 84, whatever
/// the armour is, and never deadly. That is on purpose the one difference to the fight as it was played.
/// </remarks>
internal sealed class CultistSacrificePlayer : ModPlayer
{
    private bool locked;
    private bool thrown;
    private int lockTicks;
    private int hitsDone;

    // A hit that is later than this is left out.
    private const int LatestHit = 20;
    private static readonly int[] hitTimes = [CultistSacrificeGrabState.Beat1Hit, CultistSacrificeGrabState.Beat2Hit, CultistSacrificeGrabState.FinaleHit];

    // Where they were caught. There is room for them, which is not certain where the seal has lifted them to.
    private Vector2 caughtAt;

    // Not called while the player is dead.
    public override void PostUpdate() {
        if (Player.whoAmI != Main.myPlayer) {
            FollowSeal();
            return;
        }
        if (CultistFight.FindHolder(Player) is { } holder) {
            Hold(holder.Context, holder.StateTimer);
        }
        else {
            Release();
        }
    }

    /// <summary>On the computers of the others. The game tells them only now and then where a player is, so for most of the time they would see an empty seal and the player below it.</summary>
    private void FollowSeal() {
        if (CultistFight.FindHolder(Player) is not { } holder || holder.StateTimer >= CultistSacrificeGrabState.Launch) {
            return;
        }
        Vector2 anchor = CultistSacrificeGrabState.SealCenter(holder.Context, holder.StateTimer);
        Player.Center = holder.StateTimer <= CultistSacrificeGrabState.SealCloseEnd + 8 ? Vector2.Lerp(Player.Center, anchor, 0.4f) : anchor;
        Player.velocity = Vector2.Zero;
        Player.fallStart = (int)(Player.position.Y / 16f);
    }

    public override void UpdateDead() => Release();

    // The same character can come back after a world was left in the middle of it.
    public override void OnEnterWorld() => locked = thrown = false;

    private void Hold(CultistStateContext context, int t) {
        // The camera still follows them for a moment. Whoever was never held is not thrown either.
        if (thrown || (!locked && t >= CultistSacrificeGrabState.Launch)) {
            return;
        }

        if (!locked) {
            locked = true;
            lockTicks = 0;
            hitsDone = 0;
            caughtAt = Player.position;
            Player.StopVanityActions();
            if (Player.mount?.Active == true) {
                Player.mount.Dismount(Player);
            }
        }

        // Counted here, because the server can set the clock back.
        for (; hitsDone < hitTimes.Length && t >= hitTimes[hitsDone]; hitsDone++) {
            if (t - hitTimes[hitsDone] <= LatestHit) {
                Strike(context.Npc, CultistNumbers.GrabHits[hitsDone]);
            }
        }

        if (t >= CultistSacrificeGrabState.Launch) {
            LeaveBlocks();
            int side = Player.direction != 0 ? -Player.direction : 1;
            Player.velocity = new Vector2(side * 8.5f, -6f);
            Player.SetImmuneTimeForAllTypes(90);
            Player.fallStart = (int)(Player.position.Y / 16f);
            locked = false;
            thrown = true;
            return;
        }

        // A short way to the seal, so that they do not jump there.
        lockTicks++;
        Vector2 anchor = CultistSacrificeGrabState.SealCenter(context, t);
        Player.Center = lockTicks <= 8 ? Vector2.Lerp(Player.Center, anchor, 0.4f) : anchor;
        Player.velocity = Vector2.Zero;
        Player.RemoveAllGrapplingHooks();
        Player.fallStart = (int)(Player.position.Y / 16f);
        StayImmune();
        Player.immuneNoBlink = true;
        Player.noItems = true;
    }

    /// <summary>One hit, only on the computer of the player who is held. The game tells the others.</summary>
    /// <remarks>
    /// Not through the part of the game that asks for immunity, armour, dodges and shields: the hit always takes the same. What it takes is also
    /// in SourceDamage, which nobody changes, for <see cref="KeepNumber"/>.
    /// </remarks>
    private void Strike(NPC boss, int hit) {
        int damage = CultistNumbers.GrabDamage(hit, Player.statLife);
        if (damage <= 0 || Player.creativeGodMode || OtherMods.Armageddon) {
            return;
        }
        // Calamity lowers the defence for a while when a hit comes without this.
        StayImmune();
        Player.Hurt(new Player.HurtInfo {
            DamageSource = PlayerDeathReason.ByNPC(boss.whoAmI),
            Dodgeable = false,
            SourceDamage = damage,
            Damage = damage
        });
    }

    private delegate void ChangeHit(ref Player.HurtInfo info);

    // Other mods change the number right before the game takes the life (Calamity Entropy raises it in its own mode), on every computer again.
    // They do so around this method, and a hook around it, whatever its priority is, came before theirs. Inside of it is after all of them.
    public override void Load() => IL_Player.Hurt_HurtInfo_bool += static il => {
        var cursor = new ILCursor(il);
        cursor.EmitLdarga(1);
        cursor.EmitDelegate<ChangeHit>(KeepNumber);
    };

    private static void KeepNumber(ref Player.HurtInfo info) {
        if (IsGrabHit(info)) {
            info.Damage = info.SourceDamage;
        }
    }

    // Touching him never hurts, so an NPC of ours that hurts somebody can only be his grab.
    private static bool IsGrabHit(in Player.HurtInfo info)
        => !info.Dodgeable && info.DamageSource.TryGetCausingEntity(out Entity attacker) && attacker is NPC { type: NPCID.CultistBoss } boss
            && boss.TryGetOverride<CultistBossAI>(out _);

    // The game counts lava and the projectiles of bosses apart from the rest.
    private void StayImmune() {
        Player.immune = true;
        Player.immuneTime = Math.Max(Player.immuneTime, 2);
        for (int i = 0; i < Player.hurtCooldowns.Length; i++) {
            Player.hurtCooldowns[i] = Math.Max(Player.hurtCooldowns[i], 2);
        }
    }

    // On the computers of the others. With the Paladin's Shield a team mate would take a third of the hit, but it is only for the one who is held.
    public override void OnHurt(Player.HurtInfo info) {
        if (Player.whoAmI != Main.myPlayer && IsGrabHit(info)) {
            Player.defendedByPaladin = false;
        }
    }

    // The grab never kills, and nothing else does while it lasts: poison, or what another mod does after a hit.
    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource) {
        if (!locked && !thrown) {
            return true;
        }
        Player.statLife = Math.Max(Player.statLife, 1);
        return false;
    }

    // Poison waits at the last bit of life. Otherwise every mod would be asked about this death again and again.
    public override void UpdateLifeRegen() {
        if ((locked || thrown) && Player.statLife <= 1) {
            Player.lifeRegen = Math.Max(Player.lifeRegen, 0);
            Player.lifeRegenCount = Math.Max(Player.lifeRegenCount, 0);
        }
    }

    private void Release() {
        if (locked && !Player.dead) {
            // He went away in the middle of it. A moment of safety, because nobody could see this coming.
            LeaveBlocks();
            Player.velocity = Vector2.Zero;
            Player.SetImmuneTimeForAllTypes(60);
        }
        locked = thrown = false;
    }

    private void LeaveBlocks() {
        if (Collision.SolidCollision(Player.position, Player.width, Player.height)) {
            Player.position = caughtAt;
        }
    }

    // Also if the clip with the camera could not start, because another one is more important
    public override void SetControls() {
        if (!locked || Player.whoAmI != Main.myPlayer) {
            return;
        }
        Player.controlLeft = Player.controlRight = false;
        Player.controlUp = Player.controlDown = false;
        Player.controlJump = false;
        Player.controlUseItem = Player.controlUseTile = false;
        Player.controlHook = Player.controlMount = false;
        Player.controlThrow = false;
        Player.noItems = true;
    }
}
