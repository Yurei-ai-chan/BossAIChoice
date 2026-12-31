// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/EmpressGrabCutscene.cs at commit 0d48d1651f.

using InnoVault.Cinematics;
using InnoVault.PRT;
using MonoMod.Cil;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Empress;

/// <summary>
/// The camera of the grab, only for the player who is held. It has no clock of its own but follows the one of the grab. InnoVault gives
/// the camera and the controls back when the clip stops, and <see cref="Follow"/> stops it as soon as nobody holds this player any more.
/// </summary>
internal sealed class EmpressGrabCutscene : CutsceneClip<NPC>
{
    private static int clock;

    public override int Priority => 80;

    /// <summary>Starts, continues or stops the clip for the player of this computer.</summary>
    /// <param name="holder">The Empress who holds this player now, or null.</param>
    internal static void Follow(EmpressOfLightAI holder) {
        if (Main.dedServ) {
            return;
        }
        bool playing = CutsceneDirector.CurrentClip is EmpressGrabCutscene;
        if (holder != null) {
            clock = holder.StateTimer;
            if (!playing && clock < EmpressLightBindWaltzState.FinaleStart) {
                CutsceneDirector.Play<EmpressGrabCutscene, NPC>(holder.npc, restartSameClip: false);
            }
        }
        else if (playing) {
            CutsceneDirector.Stop();
        }
    }

    protected override void BuildTimeline(CutsceneTimeline timeline) {
        const int Throw = EmpressLightBindWaltzState.BurstTick;
        const int End = EmpressLightBindWaltzState.CameraEnd;
        timeline.UseClock(_ => clock);
        timeline.Duration = End;

        timeline
            .Add(CameraFocusTrack.Follow(0, Throw, DuetFocus, Vector2.Zero, 0.09f))
            .Add(CameraFocusTrack.Follow(Throw, End - Throw,
                context => context.PlayerCenter, new Vector2(0f, -30f), 0.07f));

        timeline
            .Add(new CameraZoomTrack(0, 14, 1f, 1.42f, 0.1f, CutsceneEase.CubicOut))
            .Add(new CameraZoomTrack(14, EmpressLightBindWaltzState.FinaleStart - 14, 1.42f, 1.3f, 0.03f))
            .Add(new CameraZoomTrack(EmpressLightBindWaltzState.FinaleStart,
                Throw - EmpressLightBindWaltzState.FinaleStart, 1.3f, 1.48f, 0.05f))
            .Add(new CameraZoomTrack(Throw, End - Throw, 1.48f, 1f, 0.05f, CutsceneEase.CubicOut));

        timeline.Add(new InputLockTrack(0, Throw, CutsceneInputLockFlags.All));
    }

    private static Vector2 DuetFocus(CutsceneContext context)
        => context.TryGetSubject(out NPC boss) && boss.active
            ? Vector2.Lerp(context.PlayerCenter, boss.Center, 0.32f)
            : context.PlayerCenter;
}

/// <summary>
/// The player whom the sigil has caught. Each player does this for themselves, because their own computer decides where they are. In every
/// update it is asked again whether an Empress holds them now. As soon as none does, they are let go.
/// </summary>
internal sealed class EmpressGrabPerformancePlayer : ModPlayer
{
    // A hit that is later than this is left out.
    private const int LatestHit = 20;

    private bool bound;
    private bool thrown;
    // Something has moved them so far that she lets go. Until she knows it too, she does not catch them again.
    private bool away;
    private int hitsDone;
    // While the game counts what poison and the like take
    private bool losing;
    private Vector2 anchor;
    // Where they were caught. There is room for them, which is not certain where the light has lifted them to.
    private Vector2 caughtAt;
    private float riseHeight;

    // Not called while the player is dead.
    public override void PostUpdate() {
        if (Player.whoAmI != Main.myPlayer) {
            return;
        }
        if (EmpressFight.IsOn && EmpressOfLightAI.FindHolder(Player) is { } holder) {
            Hold(holder);
        }
        else {
            Release();
        }
    }

    public override void UpdateDead() => Release();

    // The same character can come back after a world was left in the middle of it.
    public override void OnEnterWorld() => bound = thrown = away = false;

    private void Hold(EmpressOfLightAI holder) {
        int t = holder.StateTimer;
        // The camera still follows them for a moment. Whoever was never held is not thrown either.
        if (thrown || away || (!bound && t >= EmpressLightBindWaltzState.BurstTick)) {
            return;
        }
        if (!bound) {
            Bind();
        }
        // Asked here, before they are put back to where she holds them. Otherwise she would never see that they were away.
        else if (Vector2.Distance(Player.Center, anchor) > EmpressLightBindWaltzState.LetsGoAt) {
            // They stay where they are now.
            caughtAt = Player.position;
            Release();
            away = true;
            return;
        }

        // Counted here, because the server can set the clock back.
        for (; hitsDone < EmpressLightBindWaltzState.PassCount && t >= EmpressLightBindWaltzState.PassHitTick(hitsDone); hitsDone++) {
            if (t - EmpressLightBindWaltzState.PassHitTick(hitsDone) <= LatestHit) {
                Strike(holder.npc, burst: false, hitDirection: hitsDone % 2 == 0 ? 1 : -1);
            }
        }

        if (t >= EmpressLightBindWaltzState.BurstTick) {
            Strike(holder.npc, burst: true, hitDirection: 0);
            Throw(holder.npc);
            return;
        }
        Pin(t, holder.FightClock);
    }

    private void Bind() {
        bound = true;
        hitsDone = 0;
        caughtAt = Player.position;
        anchor = Player.Center;
        riseHeight = Collision.CanHitLine(Player.Center, 1, 1, Player.Center - new Vector2(0f, 60f), 1, 1) ? 46f : 8f;
        Player.StopVanityActions();
        if (Player.mount?.Active == true) {
            Player.mount.Dismount(Player);
        }
        Player.velocity = Vector2.Zero;
        Player.SetImmuneTimeForAllTypes(30);
        Player.immune = true;
    }

    private void Pin(int t, float clock) {
        float rise = riseHeight * VaultUtils.EaseOutCubic(MathHelper.Clamp(t / 12f, 0f, 1f));
        Vector2 sway = EmpressMotion.Breathing(clock, Player.whoAmI * 0.77f, 2.2f);
        Player.Center = anchor + new Vector2(sway.X * 0.4f, -rise + sway.Y * 0.3f);
        Player.velocity = Vector2.Zero;
        Player.fallStart = (int)(Player.position.Y / 16f);
        Player.RemoveAllGrapplingHooks();
    }

    private void Throw(NPC boss) {
        bound = false;
        thrown = true;
        LeaveBlocks();
        Player.velocity = new Vector2(anchor.X >= boss.Center.X ? 10.5f : -10.5f, -7f);
        Player.SetImmuneTimeForAllTypes(90);
        Player.immune = true;
        Player.wingTime = Player.wingTimeMax;
        Player.fallStart = (int)(Player.position.Y / 16f);
    }

    private void Release() {
        if (bound && !Player.dead) {
            // She went away in the middle of it. A moment of safety, because nobody could see this coming.
            LeaveBlocks();
            Player.velocity = Vector2.Zero;
            Player.SetImmuneTimeForAllTypes(60);
            Player.immune = true;
            Player.fallStart = (int)(Player.position.Y / 16f);
        }
        bound = thrown = away = false;
    }

    private void LeaveBlocks() {
        if (Collision.SolidCollision(Player.position, Player.width, Player.height)) {
            Player.position = caughtAt;
        }
    }

    /// <summary>One hit, only on the computer of the player who is held. The game tells the others.</summary>
    /// <remarks>
    /// As in the old fight: straight to the part of the game that takes the life, which does not ask for armour, immunity or dodges any more.
    /// So all four hits land. The old code also said that they can be dodged, which changed nothing. Here they say that they cannot, which her
    /// touch never does, so that <see cref="KeepNumber"/> knows them on every computer.
    /// </remarks>
    private void Strike(NPC boss, bool burst, int hitDirection) {
        int damage = EmpressNumbers.GrabDamage(Player.statLifeMax2, Player.statLife, burst, NPC.ShouldEmpressBeEnraged());
        // With Armageddon every hit kills, and this one must not.
        if (damage <= 0 || Player.creativeGodMode || OtherMods.Armageddon) {
            return;
        }
        Player.Hurt(new Player.HurtInfo {
            DamageSource = PlayerDeathReason.ByNPC(boss.whoAmI),
            SourceDamage = damage,
            Damage = damage,
            HitDirection = hitDirection,
            Knockback = 0f,
            Dodgeable = false,
            PvP = false,
            CooldownCounter = ImmunityCooldownID.Bosses,
        });

        for (int i = 0; i < 6; i++) {
            float hue = Main.rand.NextFloat();
            PRTLoader.NewParticle<PRT_EmpressSpark>(Player.Center + Main.rand.NextVector2Circular(14f, 20f),
                VaultUtils.RandVr(1.5f, 5f), EmpressMotion.Prism(hue, 0.7f),
                Main.rand.NextFloat(0.6f, 1f))?.Configure(14, hue);
        }
    }

    private delegate void ChangeHit(ref Player.HurtInfo info);

    // Other mods change the number right before the game takes the life (Calamity Entropy raises it in its own mode), on every computer again.
    // They do so around this method. Inside of it is after all of them. What the hit takes is also in SourceDamage, which nobody changes.
    public override void Load() {
        IL_Player.Hurt_HurtInfo_bool += static il => {
            var cursor = new ILCursor(il);
            cursor.EmitLdarga(1);
            cursor.EmitDelegate<ChangeHit>(KeepNumber);
        };
        On_Player.UpdateLifeRegen += static (orig, self) => {
            if (!self.TryGetModPlayer(out EmpressGrabPerformancePlayer held)) {
                orig(self);
                return;
            }
            held.losing = true;
            try {
                orig(self);
            }
            finally {
                held.losing = false;
            }
        };
    }

    private static void KeepNumber(ref Player.HurtInfo info) {
        if (IsGrabHit(info)) {
            info.Damage = info.SourceDamage;
        }
    }

    private static bool IsGrabHit(in Player.HurtInfo info)
        => !info.Dodgeable && info.DamageSource.TryGetCausingEntity(out Entity attacker) && attacker is NPC { type: NPCID.HallowBoss } boss
            && boss.TryGetOverride<EmpressOfLightAI>(out _);

    // On the computers of the others. With the Paladin's Shield a team mate would take a third of the hit, but it is only for the one who is held.
    public override void OnHurt(Player.HurtInfo info) {
        if (Player.whoAmI != Main.myPlayer && IsGrabHit(info)) {
            Player.defendedByPaladin = false;
        }
    }

    // The hits leave one life, and then poison would kill whoever cannot do anything about it. An enemy still can.
    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource) {
        if (!losing || !bound && !thrown) {
            return true;
        }
        Player.statLife = Math.Max(Player.statLife, 1);
        return false;
    }

    // Poison waits at the last bit of life. Otherwise every mod would be asked about this death again and again.
    public override void UpdateLifeRegen() {
        if ((bound || thrown) && Player.statLife <= 1) {
            Player.lifeRegen = Math.Max(Player.lifeRegen, 0);
            Player.lifeRegenCount = Math.Max(Player.lifeRegenCount, 0);
        }
    }

    // Also if the clip with the camera could not start, because another one is more important
    public override void SetControls() {
        if (!bound || Player.whoAmI != Main.myPlayer) {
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
