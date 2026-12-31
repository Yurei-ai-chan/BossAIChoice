// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/EmpressOfLightAI.cs at commit 0d48d1651f.

using InnoVault.GameSystem;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Creative;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress;

/// <summary>
/// The Empress of Light herself. What she does is in her states; here is what is the same in all of them: the target, the sun, her death,
/// what clients have to know, and the look. The game draws her from npc.ai, so her pose is in the first two places there, her state in the
/// third, and in the fourth what the game has there too: 1 for the second phase, 2 if all of the fight was by day.
/// </summary>
internal class EmpressOfLightAI : NPCOverride
{
    public override int TargetID => NPCID.HallowBoss;

    // Places in ai, which a server sends to the clients together with the NPC
    private const int StateClockSlot = 0;
    private const int FightClockSlot = 1;
    private const int TempoSlot = 2;

    private VaultStateMachine<EmpressStateContext> stateMachine;
    private EmpressStateContext stateContext;
    private Player targetPlayer;
    private bool wasDay;

    /// <summary>For how many updates she has been in her state.</summary>
    internal int StateTimer => (stateMachine?.CurrentState as EmpressStateBase)?.Timer ?? 0;

    internal float FightClock => stateContext?.FightClock ?? 0f;

    internal bool InDeathScene => stateMachine?.CurrentState is EmpressDeathState { Timer: < EmpressDeathState.TotalTime };

    /// <summary>Whether she holds this player with her light, with the time in which the camera goes back.</summary>
    internal bool IsHolding(Player player) {
        return stateMachine?.CurrentState is EmpressLightBindWaltzState { Timer: < EmpressLightBindWaltzState.CameraEnd } waltz
            && waltz.Victim == player.whoAmI && player.Alives();
    }

    /// <summary>All that are ours.</summary>
    internal static IEnumerable<EmpressOfLightAI> All() {
        for (int i = 0; i < Main.maxNPCs; i++) {
            NPC npc = Main.npc[i];
            if (npc.active && npc.type == NPCID.HallowBoss && npc.TryGetOverride(out EmpressOfLightAI boss)) {
                yield return boss;
            }
        }
    }

    /// <summary>The one who holds this player right now, or null.</summary>
    internal static EmpressOfLightAI FindHolder(Player player) {
        foreach (var boss in All()) {
            if (boss.IsHolding(player)) {
                return boss;
            }
        }
        return null;
    }

    public override bool CanOverride() => OverhaulEmpress.IsEmpressOurs;

    public override void SetProperty() {
        npc.life = npc.lifeMax = LifeInThisWorld(npc.lifeMax);
        // The one in the bestiary stays as the game draws her.
        if (!npc.IsABestiaryIconDummy) {
            InitializeStateContext();
        }
    }

    /// <summary>Before the game multiplies it for the world and its players.</summary>
    private static int LifeInThisWorld(int life) {
        // Calamity gives everybody a fixed life for its boss rush.
        if (!OtherMods.BrutalWorld || OtherMods.BossRush) {
            return life;
        }

        // The same questions as in the game and in Calamity Overhaul.
        var world = Main.GameModeInfo;
        float worthy = Main.getGoodWorld ? 1f : 0f;
        float strength = 1f;
        if (world.IsJourneyMode) {
            var slider = CreativePowerManager.Instance.GetPower<CreativePowers.DifficultySliderPower>();
            strength = (slider?.GetIsUnlocked() == true ? slider.StrengthMultiplierToGiveNPCs : 1f) + worthy;
        }
        float hardness = Math.Max(strength, 1f + (world.IsExpertMode ? 1f : 0f) + (world.IsMasterMode ? 1f : 0f) + worthy);
        float mode = world.EnemyMaxLifeMultiplier + (world.IsJourneyMode ? 0f : worthy);
        return EmpressNumbers.LifeInBrutalWorld(life,
            EmpressNumbers.LifeFactor(mode, strength, expert: hardness >= 2f, master: hardness >= 3f),
            EmpressNumbers.LifeFactor(3f + worthy, 1f, expert: true, master: true),
            OtherMods.AsuraWorld, Main.getGoodWorld);
    }

    private void InitializeStateContext() {
        stateContext = new EmpressStateContext {
            Npc = npc,
            IsDeathMode = OtherMods.DeathMode || OtherMods.BossRush
        };
        stateMachine = new NpcStateMachine<EmpressStateContext>(stateContext, aiSlot: 2);
        // Here a client does not know yet what she is doing. The first update brings it to the state of the server.
        stateMachine.SetInitialState(new EmpressIntroState());
        wasDay = NPC.ShouldEmpressBeEnraged();
    }

    public override bool AI() {
        if (stateContext == null) {
            InitializeStateContext();
        }

        EmpressFight.Continue();
        UpdateStateContext();
        FindTarget();
        CheckDeathSceneTrigger();
        UpdateSun();

        // What a state does not say again in each update is over. So a player who joins in the middle also sees her and can hurt her.
        stateContext.Pose = EmpressPose.Idle;
        stateContext.PoseTimer = 0f;
        npc.damage = 0;
        npc.Opacity = 1f;
        npc.dontTakeDamage = false;

        stateMachine.Update();

        npc.ai[0] = (float)stateContext.Pose;
        npc.ai[1] = stateContext.PoseTimer;
        npc.rotation = npc.velocity.X * 0.005f;
        npc.defense = EmpressNumbers.Defense(npc.defDefense, stateContext.IsSecondPhase);

        // The game moves her wings with this.
        if ((npc.localAI[0] += 1f) >= 44f) {
            npc.localAI[0] = 0f;
        }

        Lighting.AddLight(npc.Center, Vector3.One * npc.Opacity * (0.9f + stateContext.DayFormBlend * 0.4f));
        if (stateContext.DayFormBlend > 0.05f) {
            EmpressScreenFX.DeclareAmbient(stateContext.DayFormBlend * 0.42f);
        }

        if (VaultUtils.isClient) {
            ai[StateClockSlot]++;
            return false;
        }

        if (stateContext.GrabCooldown > 0) {
            stateContext.GrabCooldown--;
        }
        ai[StateClockSlot] = StateTimer;
        ai[TempoSlot] = stateContext.Tempo;
        if (Main.GameUpdateCount % 10 == 0) {
            npc.netUpdate = true;
        }
        return false;
    }

    private void UpdateStateContext() {
        stateContext.Npc = npc;
        stateContext.IsSecondPhase = ((int)npc.ai[3] & 1) != 0;
        stateContext.IsDeathMode = OtherMods.DeathMode || OtherMods.BossRush;
        stateContext.DayEmpowered = NPC.ShouldEmpressBeEnraged();
        float blendTarget = stateContext.DayEmpowered ? 1f : 0f;
        stateContext.DayFormBlend = MathHelper.Lerp(stateContext.DayFormBlend, blendTarget, 0.012f);
        if (Math.Abs(stateContext.DayFormBlend - blendTarget) < 0.004f) {
            stateContext.DayFormBlend = blendTarget;
        }
        // Counted by everybody, and set right by each message of the server
        stateContext.FightClock = ++ai[FightClockSlot];
        if (VaultUtils.isClient) {
            ReadAiSlots();
        }
    }

    // Before the states run, so that a new one already begins with what the server says
    private void ReadAiSlots() {
        stateContext.StateClock = (int)ai[StateClockSlot];
        if (ai[TempoSlot] > 0f) {
            stateContext.Tempo = ai[TempoSlot];
        }
        if (stateMachine.CurrentState is EmpressStateBase state && state.StateId == (int)npc.ai[2]) {
            state.FollowServer(stateContext.StateClock);
        }
    }

    private void FindTarget() {
        if (npc.target < 0 || npc.target >= 255 || !Main.player[npc.target].Alives()) {
            npc.TargetClosest();
        }
        targetPlayer = Main.player[npc.target];
        stateContext.Target = targetPlayer;

        if (!VaultUtils.isClient && !targetPlayer.Alives()
            && stateMachine.CurrentState is not EmpressDespawnState and not EmpressDeathState) {
            stateMachine.ChangeState(new EmpressDespawnState());
        }
    }

    private void CheckDeathSceneTrigger() {
        if (VaultUtils.isClient || stateContext.DeathPerformanceFinished
            || stateMachine.CurrentState is EmpressDeathState or EmpressDespawnState) {
            return;
        }
        if (npc.life <= EmpressNumbers.DeathSceneLife) {
            stateMachine.ChangeState(new EmpressDeathState());
        }
    }

    private void UpdateSun() {
        bool day = stateContext.DayEmpowered;
        // Once her death scene has begun the fight is won.
        if (!VaultUtils.isClient && stateMachine.CurrentState is not EmpressDeathState) {
            int form = EmpressNumbers.Form((int)npc.ai[3], day, unhurt: npc.life == npc.lifeMax);
            if (form != (int)npc.ai[3]) {
                npc.ai[3] = form;
                npc.netUpdate = true;
            }
        }

        if (day == wasDay) {
            return;
        }
        wasDay = day;

        if (VaultUtils.isServer || stateMachine.CurrentState is EmpressDeathState or EmpressDespawnState) {
            return;
        }

        if (day) {
            EmpressScreenFX.PushPrismPulse(npc.Center, 0.85f, 40);
            SoundEngine.PlaySound(SoundID.Item161 with { Volume = 0.9f, Pitch = 0.25f }, npc.Center);
            SoundEngine.PlaySound(SoundID.Item163 with { Volume = 0.7f, Pitch = 0.4f }, npc.Center);
            for (int i = 0; i < 14; i++) {
                float hue = i / 14f;
                PRTLoader.NewParticle<PRT_EmpressSpark>(npc.Center,
                    VaultUtils.RandVr(3f, 10f), EmpressMotion.Prism(hue, 0.72f),
                    Main.rand.NextFloat(0.8f, 1.3f))?.Configure(20, hue);
            }
        }
        else {
            EmpressScreenFX.PushPrismPulse(npc.Center, 0.35f, 30);
            SoundEngine.PlaySound(SoundID.Item165 with { Volume = 0.75f, Pitch = -0.3f }, npc.Center);
            PRTLoader.NewParticle<PRT_EmpressRipple>(npc.Center, Vector2.Zero,
                new Color(190, 160, 255), 0.7f)?.Configure(16, 0.72f);
        }
        EmpressMotion.Shake(npc.Center, 4f, 20);
    }

    public override bool? Draw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        EmpressRenderHelper.DrawUnderGlow(spriteBatch, npc, stateContext);
        return null;
    }

    public override bool PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        EmpressRenderHelper.DrawOverGlow(spriteBatch, npc, stateContext);
        return true;
    }

    public override bool CheckActive() => false;

    /// <summary>First the death scene. Then she dies as the game wants it.</summary>
    public override bool? CheckDead() {
        if (stateContext == null || stateContext.DeathPerformanceFinished) {
            return true;
        }

        npc.life = 1;
        npc.dontTakeDamage = true;

        if (!VaultUtils.isClient && stateMachine.CurrentState is not EmpressDeathState) {
            stateMachine.ChangeState(new EmpressDeathState());
        }
        return false;
    }
}
