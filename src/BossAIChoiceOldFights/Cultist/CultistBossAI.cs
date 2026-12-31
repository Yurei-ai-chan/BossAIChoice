// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/CultistBossAI.cs at commit b1e67bdfad.

using InnoVault.GameSystem;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace BossAIChoiceOldFights.Cultist;

/// <summary>
/// The Lunatic Cultist himself. What he does is in his states; here is what is the same in all of them: the target, the anger, which
/// state may be interrupted by which, what clients have to know, the clones and the look.
/// </summary>
internal class CultistBossAI : NPCOverride
{
    public override int TargetID => NPCID.CultistBoss;

    // Places in ai, which a server sends to the clients together with the NPC
    private const int ElementSlot = 0;
    private const int SecondPhaseSlot = 1;
    private const int RitualProgressSlot = 2;
    private const int StaggerSlot = 3;
    private const int RitualCenterXSlot = 4;
    private const int RitualCenterYSlot = 5;
    private const int AngrySlot = 6;
    private const int GrabTargetSlot = 7;
    private const int GrabResultSlot = 8;
    private const int StateClockSlot = 9;
    private const int FightClockSlot = 10;

    // The way around the ring of the ritual, in updates
    private const int RingTurn = 1047;

    // His last places, the newest first. Not oldPos of the game: its length and use are set for all cultists, also for those of other mods.
    private readonly Vector2[] trail = new Vector2[11];

    private VaultStateMachine<CultistStateContext> stateMachine;
    private CultistStateContext stateContext;
    private Player targetPlayer;
    private bool wasAngry;

    internal CultistStateContext Context => stateContext;
    internal VaultStateMachine<CultistStateContext> Machine => stateMachine;

    /// <summary>For how many updates he has been in his state.</summary>
    internal int StateTimer => (stateMachine?.CurrentState as CultistStateBase)?.Timer ?? 0;

    /// <summary>Whether his grab has caught this player and not let go yet, with the time in which the camera goes back.</summary>
    internal bool IsHolding(Player player) {
        return stateMachine?.CurrentState is CultistSacrificeGrabState {
            Timer: > CultistSacrificeGrabState.SealCloseEnd and < CultistSacrificeGrabState.ReleaseEnd
        }
            && stateContext.GrabResult == 1 && stateContext.GrabTargetIndex == player.whoAmI && player.Alives();
    }

    public override bool CanOverride() => OverhaulCultist.IsCultistOurs;

    public override void SetProperty() {
        npc.life = npc.lifeMax = CultistNumbers.Life(npc.lifeMax, OtherMods.BrutalWorld);
        // The one in the bestiary stays as the game draws him.
        if (!npc.IsABestiaryIconDummy) {
            InitializeStateContext();
        }
    }

    private void InitializeStateContext() {
        stateContext = new CultistStateContext {
            Npc = npc,
            LifeSnapshot = npc.lifeMax,
        };
        stateMachine = new NpcStateMachine<CultistStateContext>(stateContext, aiSlot: 2);
        if (!VaultUtils.isClient) {
            ai[FightClockSlot] = Main.rand.Next(RingTurn);
        }

        // Here a client does not know yet what he is doing. The first update brings it to the state of the server.
        stateMachine.SetInitialState(new CultistIntroState());
    }

    /// <summary>
    /// After a jump a client draws an NPC as far as 300 pixels beside its place and lets it glide there for more than a second. But he and
    /// his clones blink, and their shots come from where they are. Small steps stay smooth.
    /// </summary>
    internal static void ShowWhereItIs(NPC npc) {
        if (npc.netOffset.LengthSquared() > 64f * 64f) {
            npc.netOffset = Vector2.Zero;
        }
    }

    public override bool AI() {
        if (stateContext == null) {
            InitializeStateContext();
        }

        CultistFight.Continue();
        ShowWhereItIs(npc);
        Array.Copy(trail, 0, trail, 1, trail.Length - 1);
        trail[0] = npc.position;

        FindTarget();
        UpdateStateContext();
        CheckPhaseGates();
        CheckDeathSceneTrigger();

        // What a state does not say again in each update is over.
        stateContext.CastPose = CultistPose.Float;
        stateContext.CastGlow = 0f;
        stateContext.ElementAura = 0.35f;
        stateContext.SkipDefaultHover = false;
        stateContext.StageSigilProgress = 0f;
        stateContext.StageSigilFlash = 0f;
        stateContext.StageSigilSpin += 0.02f;

        stateMachine.Update();

        if (!stateContext.SkipDefaultHover) {
            UpdateHover();
        }

        // He only casts. Touching him never hurts, because he appears next to players.
        npc.damage = 0;

        UpdateAnger();

        if (VaultUtils.isClient) {
            ai[StateClockSlot]++;
        }
        else {
            CountDown();
            WriteAiSlots();
        }
        npc.defense = CultistNumbers.Defense(npc.defDefense, stateContext.StaggerTimer > 0, stateContext.IsPhase2);

        UpdateAmbientVisuals();

        if (!VaultUtils.isClient && Main.GameUpdateCount % 10 == 0) {
            npc.netUpdate = true;
        }

        return false;
    }

    private void CountDown() {
        if (stateContext.StaggerTimer > 0) {
            stateContext.StaggerTimer--;
        }
        if (stateContext.GrabCooldown > 0) {
            stateContext.GrabCooldown--;
        }
        for (int i = 0; i < stateContext.BrandTimers.Length; i++) {
            if (stateContext.BrandTimers[i] > 0) {
                stateContext.BrandTimers[i]--;
            }
        }
    }

    private void WriteAiSlots() {
        ai[ElementSlot] = (int)stateContext.Element;
        ai[SecondPhaseSlot] = stateContext.IsPhase2 ? 1f : 0f;
        ai[RitualProgressSlot] = stateContext.RitualProgress;
        ai[StaggerSlot] = stateContext.StaggerTimer;
        ai[RitualCenterXSlot] = stateContext.RitualCenter.X;
        ai[RitualCenterYSlot] = stateContext.RitualCenter.Y;
        ai[AngrySlot] = stateContext.Enraged ? 1f : 0f;
        ai[GrabTargetSlot] = stateContext.GrabTargetIndex;
        ai[GrabResultSlot] = stateContext.GrabResult;
        ai[StateClockSlot] = StateTimer;
    }

    // Before the states run, so that a new one already begins with what the server says
    private void ReadAiSlots() {
        stateContext.Element = (CultistElement)(int)MathHelper.Clamp(ai[ElementSlot], 0f, 2f);
        stateContext.IsPhase2 = ai[SecondPhaseSlot] >= 1f;
        stateContext.RitualProgress = ai[RitualProgressSlot];
        stateContext.StaggerTimer = (int)ai[StaggerSlot];
        stateContext.RitualCenter = new Vector2(ai[RitualCenterXSlot], ai[RitualCenterYSlot]);
        stateContext.Enraged = ai[AngrySlot] >= 1f;
        stateContext.GrabTargetIndex = (int)ai[GrabTargetSlot];
        stateContext.GrabResult = (int)ai[GrabResultSlot];
        stateContext.StateClock = (int)ai[StateClockSlot];
        if (stateMachine.CurrentState is CultistStateBase state && state.StateId == (int)npc.ai[2]) {
            state.FollowServer(stateContext.StateClock);
        }
    }

    private void UpdateStateContext() {
        stateContext.Npc = npc;
        stateContext.Target = targetPlayer;
        stateContext.IsDeathMode = OtherMods.DeathMode || OtherMods.BossRush;
        // Counted by everybody, and set right by each message of the server
        stateContext.FightClock = ++ai[FightClockSlot];
        if (VaultUtils.isClient) {
            ReadAiSlots();
        }
        else {
            stateContext.IsPhase2 |= CultistNumbers.IsSecondPhase(npc.life, npc.lifeMax);
        }
        if (Main.GameUpdateCount % 30 == 0) {
            stateContext.RefreshClones();
        }
    }

    private void CheckPhaseGates() {
        if (VaultUtils.isClient) {
            return;
        }
        // The grab holds a player, so nothing may break it off.
        if (stateMachine.CurrentState is CultistDeathState or CultistDespawnState
            or CultistIntroState or CultistPhaseTransitionState or CultistCataclysmState
            or CultistSacrificeGrabState) {
            return;
        }
        // The players have earned this time.
        if (stateContext.StaggerTimer > 0) {
            return;
        }

        if (!stateContext.PhaseTransitionDone && CultistNumbers.IsSecondPhase(npc.life, npc.lifeMax)) {
            stateMachine.ChangeState(new CultistPhaseTransitionState());
            return;
        }
        // The ritual is pressure enough.
        if (stateMachine.CurrentState is CultistGrandRitualState) {
            return;
        }
        if (!stateContext.CataclysmUsed && stateContext.PhaseTransitionDone && CultistNumbers.IsCataclysmDue(npc.life, npc.lifeMax)) {
            stateMachine.ChangeState(new CultistCataclysmState());
        }
    }

    private void CheckDeathSceneTrigger() {
        if (VaultUtils.isClient || stateContext.DeathPerformanceFinished) {
            return;
        }
        // As long as he holds a player he does not die. CheckDead keeps him alive until then.
        if (stateMachine.CurrentState is CultistDeathState or CultistDespawnState or CultistSacrificeGrabState) {
            return;
        }
        if (npc.life <= CultistNumbers.DeathSceneLife) {
            stateMachine.ChangeState(new CultistDeathState());
        }
    }

    private void FindTarget() {
        // When somebody leaves a server, a new Player takes their place in the list. The one kept here would stay alive for ever.
        if (npc.target < 0 || npc.target >= 255 || !targetPlayer.Alives() || !Main.player[npc.target].Alives()) {
            npc.TargetClosest(faceTarget: false);
        }
        targetPlayer = Main.player[npc.target];

        if (VaultUtils.isClient) {
            return;
        }

        // He only leaves when nobody is alive. When they are far away he gets angry instead.
        bool alive = targetPlayer.Alives();
        if (!alive && stateMachine.CurrentState is not CultistDespawnState and not CultistDeathState) {
            stateMachine.ChangeState(new CultistDespawnState());
            return;
        }

        bool angry = CultistNumbers.IsAngry(stateContext.Enraged, alive ? npc.Distance(targetPlayer.Center) : 0f);
        if (angry != stateContext.Enraged) {
            stateContext.Enraged = angry;
            npc.netUpdate = true;
        }
    }

    private void UpdateHover() {
        Vector2 anchor = stateContext.HoverAnchor;
        if (anchor == Vector2.Zero) {
            anchor = npc.Center;
        }
        float bob = (float)Math.Sin(stateContext.FightClock * 0.045f + npc.whoAmI) * 14f;
        Vector2 goal = anchor + new Vector2(0f, bob);
        Vector2 toGoal = goal - npc.Center;
        Vector2 desired = toGoal * 0.055f;
        if (desired.Length() > 17f) {
            desired = desired.SafeNormalize(Vector2.Zero) * 17f;
        }
        npc.velocity = Vector2.Lerp(npc.velocity, desired, 0.12f);
        npc.rotation = npc.velocity.X * 0.012f;
    }

    /// <summary>While he is angry nothing hurts him.</summary>
    private void UpdateAnger() {
        bool leaving = stateMachine.CurrentState is CultistDespawnState or CultistDeathState;
        if (stateContext.Enraged && !leaving) {
            npc.dontTakeDamage = true;
        }

        if (stateContext.Enraged != wasAngry) {
            if (stateContext.Enraged && !VaultUtils.isServer) {
                SoundEngine.PlaySound(SoundID.Roar with { Volume = 1f, Pitch = 0.35f }, npc.Center);
                SoundEngine.PlaySound(SoundID.Zombie105 with { Volume = 0.9f, Pitch = 0.3f }, npc.Center);
                CultistScreenFX.PushFlash(0.35f, 14);
            }
            // Some states do not let him be hurt either.
            if (!stateContext.Enraged && !leaving && stateMachine.CurrentState is not CultistIntroState
                and not CultistPhaseTransitionState and not CultistSacrificeGrabState) {
                npc.dontTakeDamage = false;
            }
            wasAngry = stateContext.Enraged;
        }

        if (stateContext.Enraged && !VaultUtils.isServer && Main.rand.NextBool(2)) {
            Vector2 pos = npc.Center + Main.rand.NextVector2CircularEdge(46f, 60f);
            PRTLoader.NewParticle<PRT_CultistEmber>(pos, -Vector2.UnitY * Main.rand.NextFloat(1.5f, 4f),
                new Color(255, 90, 70), Main.rand.NextFloat(0.8f, 1.4f))?.Configure(Main.rand.Next(14, 26));
        }
    }

    private void UpdateAmbientVisuals() {
        Color main = CultistPalette.Main(stateContext.Element);
        Lighting.AddLight(npc.Center, main.ToVector3() * (0.5f + stateContext.CastGlow * 0.8f));

        // He whispers now and then, as in the game.
        if (!VaultUtils.isServer && npc.alpha < 100 && Main.rand.NextBool(900)) {
            CultistRenderHelper.ChantVoice(npc.Center, 0.55f, -0.1f);
        }
    }

    /// <summary>
    /// He is drawn with a frame of his own. The game's own work still has to follow: for a client it adds netOffset to the position
    /// before this, and takes it away at the end of that work.
    /// </summary>
    public override bool FindFrame(int frameHeight) {
        if (stateContext != null) {
            stateContext.FrameCounter = (stateContext.FrameCounter + 1) % CultistPose.Length;
        }
        return true;
    }

    public override bool? Draw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        if (stateContext == null) {
            return true;
        }

        Main.instance.LoadNPC(npc.type);
        Texture2D texture = TextureAssets.Npc[npc.type].Value;
        Rectangle frameRec = CultistPose.GetFrame(texture, npc.type, stateContext.CastPose, stateContext.FrameCounter);
        Vector2 origin = frameRec.Size() / 2f;
        Vector2 drawPos = npc.Center - screenPos;
        SpriteEffects flip = npc.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        float opacity = 1f - npc.alpha / 255f;

        // The sigil that he stands on is also there while he cannot be seen.
        if (stateContext.StageSigilProgress > 0.01f) {
            CultistRenderHelper.DrawSigil(spriteBatch, stateContext.StageSigilPos,
                stateContext.StageSigilRadius, stateContext.Element,
                stateContext.StageSigilProgress, stateContext.StageSigilSpin,
                stateContext.StageSigilFlash, stateContext.StageSigilBreak, 1f);
        }

        if (opacity <= 0.01f) {
            return false;
        }

        // His clones have the same sigil below them, only paler.
        if (CultistCloneAI.CanBeHitIn((CultistStateIndex)(int)npc.ai[2])) {
            float pedestalFlash = stateContext.StaggerTimer > 0 ? 0.6f : 0f;
            CultistRenderHelper.DrawSigil(spriteBatch, npc.Bottom + new Vector2(0f, 26f), 64f, stateContext.Element,
                opacity, Main.GameUpdateCount * 0.03f, pedestalFlash, 0f, 0.7f * opacity);
        }

        Color main = CultistPalette.Main(stateContext.Element);
        Color bright = CultistPalette.Bright(stateContext.Element);

        // The faster he is and the stronger his spell, the more his last places are seen.
        float ghostStrength = MathHelper.Clamp(stateContext.CastGlow + npc.velocity.Length() * 0.03f, 0f, 1f);
        if (ghostStrength > 0.08f) {
            for (int i = 0; i < trail.Length; i += 2) {
                if (trail[i] == Vector2.Zero) {
                    continue;
                }
                float fade = (1f - (i + 1) / (trail.Length + 1f)) * 0.3f * ghostStrength * opacity;
                spriteBatch.Draw(texture, trail[i] + npc.Size / 2f - screenPos, frameRec, main with { A = 0 } * fade,
                    npc.rotation, origin, npc.scale, flip, 0f);
            }
        }

        if (stateContext.ElementAura > 0.02f && opacity > 0.2f) {
            Texture2D glow = CultistAssets.SoftGlow.Value;
            spriteBatch.Draw(glow, drawPos, null, main with { A = 0 } * (0.35f * stateContext.ElementAura * opacity),
                0f, glow.Size() / 2f, 1.6f, SpriteEffects.None, 0f);
        }

        spriteBatch.Draw(texture, drawPos, frameRec, drawColor * opacity,
            npc.rotation, origin, npc.scale, flip, 0f);

        if (stateContext.CastGlow > 0.05f) {
            DrawOutline(bright with { A = 0 } * (0.5f * stateContext.CastGlow * opacity), 1.04f);
        }

        // Golden while he staggers: hit him now.
        if (stateContext.StaggerTimer > 0) {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 14f);
            DrawOutline(new Color(255, 235, 160, 0) * (0.45f * pulse * opacity), 1.07f);
        }

        // Red while he is angry: nothing hurts him.
        if (stateContext.Enraged) {
            float rage = 0.6f + 0.4f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 24f);
            DrawOutline(new Color(255, 60, 50, 0) * (0.55f * rage * opacity), 1.09f);
            DrawOutline(new Color(255, 160, 90, 0) * (0.3f * rage * opacity), 1.045f);
        }

        return false;

        void DrawOutline(Color color, float scale) {
            spriteBatch.Draw(texture, drawPos, frameRec, color, npc.rotation, origin, npc.scale * scale, flip, 0f);
        }
    }

    /// <summary>
    /// As in Calamity Overhaul today. Otherwise Calamity draws the shield of its own fight around him, also while he cannot be seen, and
    /// with another size than around his clones, so that everybody knows at once which one he is.
    /// </summary>
    public override bool PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false;

    public override bool CheckActive() => false;

    /// <summary>First the death scene. Then he dies as the game wants it, and the pillars come.</summary>
    public override bool? CheckDead() {
        if (stateContext == null || stateContext.DeathPerformanceFinished) {
            return true;
        }

        npc.life = 1;
        npc.dontTakeDamage = true;

        if (!VaultUtils.isClient && stateMachine.CurrentState is not CultistDeathState and not CultistSacrificeGrabState) {
            stateMachine.ChangeState(new CultistDeathState());
        }
        return false;
    }

    /// <summary>Calls clones until there are so many.</summary>
    internal static void EnsureClones(CultistStateContext context, int count) {
        if (VaultUtils.isClient) {
            return;
        }
        context.RefreshClones();
        NPC boss = context.Npc;
        int there = context.Clones.Count;
        for (int slot = there; slot < count; slot++) {
            Vector2 pos = boss.Center + new Vector2(Main.rand.NextFloat(-120f, 120f), Main.rand.NextFloat(-80f, 20f));
            int idx = NPC.NewNPC(boss.GetSource_FromAI(), (int)pos.X, (int)pos.Y,
                NPCID.CultistBossClone, 0, ai0: slot, ai1: Main.rand.Next(1000), ai2: 0f, ai3: boss.whoAmI);
            if (idx < Main.maxNPCs) {
                Main.npc[idx].netUpdate = true;
            }
        }
        context.RefreshClones();
    }

    internal static void DismissClones(CultistStateContext context) {
        if (VaultUtils.isClient) {
            return;
        }
        context.RefreshClones();
        foreach (var clone in context.Clones) {
            Remove(clone);
        }
        context.Clones.Clear();
    }

    /// <summary>Without drops and without counting as a kill.</summary>
    internal static void Remove(NPC npc) {
        if (VaultUtils.isClient || !npc.active) {
            return;
        }
        npc.life = 0;
        npc.HitEffect();
        npc.active = false;
        // An NPC that is not active is not updated any more, so it does not send this itself.
        if (VaultUtils.isServer) {
            NetMessage.SendData(MessageID.SyncNPC, number: npc.whoAmI);
        }
    }

    /// <summary>Removes what he has called. What cannot be told apart stays as long as there is another cultist.</summary>
    internal static void CleanupMinions(CultistStateContext context, bool includeDragons) {
        if (VaultUtils.isClient) {
            return;
        }
        DismissClones(context);

        int boss = context.Npc.whoAmI;
        bool alone = true;
        foreach (var n in Main.ActiveNPCs) {
            alone &= n.type != NPCID.CultistBoss || n.whoAmI == boss;
        }
        foreach (var n in Main.ActiveNPCs) {
            bool his = n.type switch {
                NPCID.AncientDoom => alone || (int)n.ai[0] == boss,
                NPCID.AncientLight => alone,
                NPCID.AncientCultistSquidhead => alone && includeDragons,
                >= NPCID.CultistDragonHead and <= NPCID.CultistDragonTail => alone && includeDragons,
                _ => false,
            };
            if (his) {
                Remove(n);
            }
        }
    }

    internal static void ClearHostileProjectiles() {
        if (VaultUtils.isClient) {
            return;
        }
        string ours = typeof(CultistFireBolt).Namespace;
        foreach (var p in Main.ActiveProjectiles) {
            if (p.hostile && p.ModProjectile?.GetType().Namespace == ours) {
                p.Kill();
            }
        }
    }

    internal static void BlinkTo(CultistStateContext context, Vector2 target) {
        NPC npc = context.Npc;
        CultistRenderHelper.BlinkOut(npc.Center, context.Element);
        npc.Center = target;
        npc.velocity = Vector2.Zero;
        npc.netUpdate = true;
        CultistRenderHelper.BlinkIn(npc.Center, context.Element);
    }
}
