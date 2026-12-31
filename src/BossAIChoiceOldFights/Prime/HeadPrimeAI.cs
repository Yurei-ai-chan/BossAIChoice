// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/HeadPrimeAI.cs at commit 6e4c39c766.

using InnoVault.GameSystem;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime;

/// <summary>
/// Skeletron Prime himself. What he does is in his states; here is what is the same in all of them: the target, the life, which
/// state may be interrupted by which, the Twins, the arms and the look.
/// </summary>
internal class HeadPrimeAI : NPCOverride
{
    public override int TargetID => NPCID.SkeletronPrime;

    internal const int DeathTriggerLife = 10;
    private const int MaxFindDistance = 6000;

    /// <summary>For so many updates he waits until the Twins can come.</summary>
    private const int EyeCallPatience = 300;

    private VaultStateMachine<PrimeStateContext> stateMachine;
    private PrimeStateContext stateContext;
    private Player targetPlayer;
    private int frame;
    private int frameCount;
    private int eyeCallTime;
    private bool oldEyesRemoved;

    public override bool CanOverride() => OverhaulPrime.IsPrimeOurs;

    public override void SetProperty() {
        for (int i = 0; i < ai.Length; i++) {
            ai[i] = 0;
        }
        bool brutalWorld = OtherMods.BrutalWorld;
        npc.life = npc.lifeMax = PrimeNumbers.HeadLife(npc.lifeMax, brutalWorld);
        if (brutalWorld) {
            npc.defDefense = npc.defense = PrimeNumbers.HeadDefenseInBrutalWorld;
        }
        eyeCallTime = 0;
        InitializeStateContext();
    }

    private void InitializeStateContext() {
        stateContext = new PrimeStateContext {
            Npc = npc,
            Owner = this
        };
        stateMachine = new NpcStateMachine<PrimeStateContext>(stateContext, aiSlot: PrimeAiSlots.HeadStateSlot);

        if (VaultUtils.isClient) {
            int serverStateIndex = (int)npc.ai[PrimeAiSlots.HeadStateSlot];
            IVaultState<PrimeStateContext> syncedState = VaultStateRegistry<PrimeStateContext>.Create(serverStateIndex);
            stateMachine.SetInitialState(syncedState ?? new PrimeIntroState());
        }
        else {
            stateMachine.SetInitialState(new PrimeIntroState());
        }
    }

    public override bool AI() {
        if (IsMechdusa(npc)) {
            NPC.mechQueen = npc.whoAmI;
            return true;
        }

        if (stateContext == null || stateMachine == null) {
            InitializeStateContext();
        }

        PrimeFight.Continue();
        npc.defense = npc.defDefense;
        npc.reflectsProjectiles = false;
        npc.dontTakeDamage = false;

        CountStormProjectiles();
        FindTarget();
        UpdateStateContext();
        EvaluateGlobalTransitions();

        stateMachine.Update();
        UpdateEyeCall();

        if (stateContext.BossRush && npc.life < npc.lifeMax - 20) {
            LifeRecovery();
        }

        UpdateMechThermalVisualState();

        ai[PrimeAiSlots.OverrideOrbitClock]++;

        if (!VaultUtils.isClient && Main.GameUpdateCount % 15 == 0) {
            npc.netUpdate = true;
        }

        return false;
    }

    private void CountStormProjectiles() {
        int count = 0;
        int typeSetPosingStarm = ModContent.ProjectileType<SetPosingStarm>();
        foreach (var value in Main.ActiveProjectiles) {
            if (value.type == typeSetPosingStarm) {
                count++;
            }
        }
        PrimeFight.StormCount = count;
    }

    private void FindTarget() {
        if (npc.target < 0 || npc.target >= 255 || !targetPlayer.Alives()) {
            npc.TargetClosest();
        }
        targetPlayer = Main.player[npc.target];

        if (TargetInvalid()) {
            npc.TargetClosest();
            targetPlayer = Main.player[npc.target];
        }

        if (!VaultUtils.isClient && npc.ai[PrimeAiSlots.HeadPhase] > PrimePhase.Intro && TargetInvalid()
            && stateMachine?.CurrentState is not PrimeDespawnState and not PrimeDeathState) {
            stateContext.DespawnFromCoinFury = stateMachine?.CurrentState is PrimeCoinGunFuryState;
            stateMachine?.ChangeState(new PrimeDespawnState());
        }
    }

    private bool TargetInvalid() {
        return targetPlayer == null || targetPlayer.dead || !targetPlayer.active
            || Math.Abs(npc.position.X - targetPlayer.position.X) > MaxFindDistance
            || Math.Abs(npc.position.Y - targetPlayer.position.Y) > MaxFindDistance;
    }

    private void UpdateStateContext() {
        stateContext.Npc = npc;
        stateContext.Target = targetPlayer;
        stateContext.Owner = this;
        stateContext.BossRush = OtherMods.BossRush;
        stateContext.DeathMode = OtherMods.DeathMode || stateContext.BossRush;
        stateContext.MasterMode = Main.masterMode || stateContext.BossRush;
        stateContext.StormCount = PrimeFight.StormCount;
        stateContext.NoEye = !NPC.AnyNPCs(NPCID.Retinazer) && !NPC.AnyNPCs(NPCID.Spazmatism);

        CheakRam(out bool cannonAlive, out bool viceAlive, out bool sawAlive, out bool laserAlive);
        stateContext.CannonAlive = cannonAlive;
        stateContext.ViceAlive = viceAlive;
        stateContext.SawAlive = sawAlive;
        stateContext.LaserAlive = laserAlive;
    }

    private void EvaluateGlobalTransitions() {
        if (VaultUtils.isClient || stateMachine?.CurrentState == null) {
            return;
        }

        IVaultState<PrimeStateContext> current = stateMachine.CurrentState;
        int phase = (int)npc.ai[PrimeAiSlots.HeadPhase];

        if (phase > PrimePhase.Intro && npc.life <= DeathTriggerLife
            && !stateContext.DeathPerformanceFinished && current is not PrimeDeathState) {
            stateMachine.ChangeState(new PrimeDeathState());
            return;
        }
        if (current is PrimeDeathState or PrimeDespawnState or PrimeIntroState or PrimePhaseTransitionState) {
            return;
        }

        if (phase == PrimePhase.Armed && stateContext.StormCount == 0
            && (npc.life < npc.lifeMax / 2 || stateContext.NoArm)
            && current is not PrimeMechStormState) {
            stateMachine.ChangeState(new PrimePhaseTransitionState());
            return;
        }

        if (Main.IsItDay() && current is not PrimeDayEnrageState) {
            stateMachine.ChangeState(new PrimeDayEnrageState());
            return;
        }
        if (current is PrimeDayEnrageState) {
            return;
        }

        if (PrimeCoinGunFuryState.IsProvoking(targetPlayer) && current is not PrimeCoinGunFuryState) {
            stateMachine.ChangeState(new PrimeCoinGunFuryState());
            return;
        }
        if (current is PrimeCoinGunFuryState) {
            return;
        }

        if (ai[PrimeAiSlots.OverrideTeleportTimer] > 0 && current is not PrimeTeleportRecoverState) {
            stateMachine.ChangeState(new PrimeTeleportRecoverState());
        }
    }

    private void LifeRecovery() {
        if (stateContext.CannonAlive) {
            npc.life += 1;
        }
        if (stateContext.LaserAlive) {
            npc.life += 1;
        }
        if (stateContext.SawAlive) {
            npc.life += 1;
        }
        if (stateContext.ViceAlive) {
            npc.life += 1;
        }
    }

    private void UpdateMechThermalVisualState() {
        IVaultState<PrimeStateContext> current = stateMachine?.CurrentState;

        // He is about to burst.
        if (current is PrimeDeathState) {
            MechBossVisualState.Push(npc.whoAmI, MechBossVisualMode.Warning, 1f,
                0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 18.0));
            return;
        }

        if (current is PrimeIntroState or PrimeTeleportRecoverState
            || npc.ai[PrimeAiSlots.HeadPhase] <= PrimePhase.Intro) {
            return;
        }

        if (current is PrimeDashStateBase && npc.velocity.LengthSquared() > 12f * 12f) {
            MechBossVisualState.Push(npc.whoAmI, MechBossVisualMode.Dashing, 1f, 1f);
            return;
        }

        if (current is PrimeCoinGunFuryState) {
            MechBossVisualState.Push(npc.whoAmI, MechBossVisualMode.Warning, 0.95f, 0.7f);
            return;
        }

        if (stateContext.IsCharging) {
            MechBossVisualState.Push(npc.whoAmI, MechBossVisualMode.Warning, 0.85f, stateContext.ChargeProgress);
            return;
        }

        if (npc.ai[PrimeAiSlots.HeadPhase] >= PrimePhase.Rage) {
            MechBossVisualState.Push(npc.whoAmI, MechBossVisualMode.Idle, 0.8f, 0f);
            return;
        }

        MechBossVisualState.Push(npc.whoAmI, MechBossVisualMode.Idle, 0.55f, 0f);
    }

    internal static bool IsMechdusa(NPC head) {
        return head.ai[PrimeAiSlots.HeadMechQueenFlag] != 0f || NPC.IsMechQueenUp;
    }

    internal static PrimeStateIndex GetStateIndex(NPC head) {
        return (PrimeStateIndex)(int)head.ai[PrimeAiSlots.HeadStateSlot];
    }

    internal static bool IsDashState(NPC head) {
        return GetStateIndex(head) is PrimeStateIndex.SpinDash or PrimeStateIndex.RageDash;
    }

    internal static bool IsDespawnState(NPC head) {
        return GetStateIndex(head) == PrimeStateIndex.Despawn;
    }

    internal static bool IsLaserWallState(NPC head) {
        return GetStateIndex(head) == PrimeStateIndex.LaserWall;
    }

    internal static bool InCompactFormation(NPC head) {
        return GetStateIndex(head) is PrimeStateIndex.SpinDash or PrimeStateIndex.RageDash
            or PrimeStateIndex.DayEnrage or PrimeStateIndex.TeleportRecover or PrimeStateIndex.PhaseTransition;
    }

    internal static void FindPlayer(NPC npc) {
        if (npc.target < 0 || npc.target == Main.maxPlayers || Main.player[npc.target].dead || !Main.player[npc.target].active) {
            npc.TargetClosest();
        }
        if (Vector2.Distance(Main.player[npc.target].Center, npc.Center) > 3200f) {
            npc.TargetClosest();
        }
    }

    /// <summary>What a projectile of this NPC is given as its damage. It asks for the world only, not for the kind of projectile.</summary>
    internal static int ProjectileDamage(NPC npc) => PrimeNumbers.ProjectileDamage(npc.defDamage, Main.expertMode, Main.masterMode);

    /// <summary>Calamity makes the first mechanical bosses weaker, and in its revengeance mode the projectiles too.</summary>
    internal static int SetMultiplier(int num) {
        if (!OtherMods.BossRush) {
            if (OtherMods.EarlyHardmodeRework) {
                double firstMechMultiplier = 0.9f;
                double secondMechMultiplier = 0.95f;
                if (!NPC.downedMechBossAny) {
                    num = (int)(num * firstMechMultiplier);
                }
                else if ((!NPC.downedMechBoss1 && !NPC.downedMechBoss2)
                    || (!NPC.downedMechBoss2 && !NPC.downedMechBoss3)
                    || (!NPC.downedMechBoss3 && !NPC.downedMechBoss1)) {
                    num = (int)(num * secondMechMultiplier);
                }
            }
            if (OtherMods.Revengeance) {
                num = (int)(num * 0.75f);
            }
        }
        return num;
    }

    internal static void CheakRam(out bool cannonAlive, out bool viceAlive, out bool sawAlive, out bool laserAlive) {
        PrimeLimbStatus status = PrimeFacts.GetLimbStatus();
        cannonAlive = status.CannonAlive;
        viceAlive = status.ViceAlive;
        sawAlive = status.SawAlive;
        laserAlive = status.LaserAlive;
    }

    internal static void SpanFireLerterDustEffect(NPC npc, int modes) {
        Vector2 pos = npc.Center + (npc.rotation + MathHelper.PiOver2).ToRotationVector2() * 30;
        for (int i = 0; i < 4; i++) {
            float rot1 = MathHelper.PiOver2 * i;
            Vector2 vr = rot1.ToRotationVector2();
            for (int j = 0; j < modes; j++) {
                PRTLoader.NewParticle<PRT_Spark>(pos, vr * (0.1f + j * 0.34f), Color.Red, Main.rand.NextFloat(1.2f, 1.3f)).Configure(false, 13);
            }
        }
    }

    internal bool InDeathPerformance => npc.ai[PrimeAiSlots.HeadPhase] == PrimePhase.DeathShow;
    internal int DeathTimer => stateContext?.DeathTimer ?? 0;
    internal PrimeDeathPhase CurrentDeathPhase => stateContext?.DeathPhase ?? PrimeDeathPhase.FakeDeath;
    internal int DeathTargetIndex => stateContext?.DeathTargetIndex ?? -1;
    internal Vector2 DeathLiftPoint => npc.Center + new Vector2(0f, PrimeDeathState.DeathLiftDistance);
    internal Player DeathTargetPlayer =>
        (DeathTargetIndex >= 0 && DeathTargetIndex < Main.maxPlayers) ? Main.player[DeathTargetIndex] : null;

    internal void SpawnHouengEffect() {
        for (int i = 0; i < 133; i++) {
            PRTLoader.NewParticle<PRT_Light>(npc.Center + VaultUtils.RandVr(0, npc.width), VaultUtils.RandVr(3, 13), Color.Red, Main.rand.Next(1, 3)).Configure(32);
        }
        for (int i = 0; i < 60; i++) {
            Vector2 dustV = VaultUtils.RandVr(3, 33);
            int dust = Dust.NewDust(npc.Center + VaultUtils.RandVr(0, npc.width), 1, 1, DustID.FireworkFountain_Red, dustV.X, dustV.Y);
            Main.dust[dust].scale = Main.rand.NextFloat(1, 6);
        }
    }

    /// <summary>
    /// Calls both Twins. Those that are there have to go first. The new ones come as soon as Boss AI Choice gives them our AI,
    /// which it can only do while none of them is there.
    /// </summary>
    internal void CallEyes() {
        if (VaultUtils.isClient || OtherMods.BossRush || NPC.IsMechQueenUp) {
            return;
        }
        eyeCallTime = EyeCallPatience;
        oldEyesRemoved = false;
    }

    private void UpdateEyeCall() {
        if (eyeCallTime <= 0) {
            return;
        }
        if (InDeathPerformance || IsDespawnState(npc)) {
            eyeCallTime = 0;
            return;
        }

        if (!oldEyesRemoved) {
            oldEyesRemoved = true;
            RemoveEyes();
        }

        if (OverhaulPrime.AreTwinsOurs && FindEyeTarget(out Player anchor)) {
            SpawnMissingEye(anchor, NPCID.Retinazer);
            SpawnMissingEye(anchor, NPCID.Spazmatism);
            if (NPC.AnyNPCs(NPCID.Retinazer) && NPC.AnyNPCs(NPCID.Spazmatism)) {
                SoundEngine.PlaySound(SoundID.Roar, anchor.position);
                eyeCallTime = 0;
                return;
            }
        }

        if (--eyeCallTime == 0) {
            ModContent.GetInstance<BossAIChoiceOldFightsMod>().Logger.Warn($"Skeletron Prime called the Twins, but they could not come within {EyeCallPatience} updates (our AI for them: {OverhaulPrime.AreTwinsOurs}).");
        }
    }

    private static void RemoveEyes() {
        foreach (NPC eye in Main.ActiveNPCs) {
            if (eye.type is not (NPCID.Retinazer or NPCID.Spazmatism)) {
                continue;
            }
            eye.active = false;
            // An NPC that is not active is not updated any more, so it does not send this itself.
            if (VaultUtils.isServer) {
                NetMessage.SendData(MessageID.SyncNPC, number: eye.whoAmI);
            }
        }
    }

    private bool FindEyeTarget(out Player anchor) {
        anchor = npc.target >= 0 && npc.target < Main.maxPlayers ? Main.player[npc.target] : null;
        return anchor.Alives() || npc.Center.TryFindClosestPlayer(out anchor);
    }

    private static void SpawnMissingEye(Player anchor, int type) {
        if (!NPC.AnyNPCs(type)) {
            NPC.SpawnOnPlayer(anchor.whoAmI, type);
        }
    }

    /// <param name="limit">1: cannon, 2: saw, 3: vice, 4: laser, 0: all</param>
    internal void SpawnArm(int limit = 0) {
        if (VaultUtils.isClient) {
            return;
        }

        if (limit == 1 || limit == 0) {
            int primeCannon = NPC.NewNPC(npc.GetSource_FromAI(), (int)npc.Center.X, (int)npc.Center.Y, NPCID.PrimeCannon, npc.whoAmI);
            Main.npc[primeCannon].ai[PrimeAiSlots.ArmSide] = -1f;
            Main.npc[primeCannon].ai[PrimeAiSlots.ArmHeadIndex] = npc.whoAmI;
            Main.npc[primeCannon].target = npc.target;
            Main.npc[primeCannon].netUpdate = true;
        }
        if (limit == 2 || limit == 0) {
            int primeSaw = NPC.NewNPC(npc.GetSource_FromAI(), (int)npc.Center.X, (int)npc.Center.Y, NPCID.PrimeSaw, npc.whoAmI);
            Main.npc[primeSaw].ai[PrimeAiSlots.ArmSide] = 1f;
            Main.npc[primeSaw].ai[PrimeAiSlots.ArmHeadIndex] = npc.whoAmI;
            Main.npc[primeSaw].target = npc.target;
            Main.npc[primeSaw].netUpdate = true;
        }
        if (limit == 3 || limit == 0) {
            int primeVice = NPC.NewNPC(npc.GetSource_FromAI(), (int)npc.Center.X, (int)npc.Center.Y, NPCID.PrimeVice, npc.whoAmI);
            Main.npc[primeVice].ai[PrimeAiSlots.ArmSide] = -1f;
            Main.npc[primeVice].ai[PrimeAiSlots.ArmHeadIndex] = npc.whoAmI;
            Main.npc[primeVice].target = npc.target;
            Main.npc[primeVice].ai[PrimeAiSlots.ArmChargeTimer] = 150f;
            Main.npc[primeVice].netUpdate = true;
        }
        if (limit == 4 || limit == 0) {
            int primeLaser = NPC.NewNPC(npc.GetSource_FromAI(), (int)npc.Center.X, (int)npc.Center.Y, NPCID.PrimeLaser, npc.whoAmI);
            Main.npc[primeLaser].ai[PrimeAiSlots.ArmSide] = 1f;
            Main.npc[primeLaser].ai[PrimeAiSlots.ArmHeadIndex] = npc.whoAmI;
            Main.npc[primeLaser].target = npc.target;
            Main.npc[primeLaser].ai[PrimeAiSlots.ArmChargeTimer] = 150f;
            Main.npc[primeLaser].netUpdate = true;
        }
    }

    public override bool? CheckDead() {
        // As in Calamity Overhaul today. The old fight did not ask this, and then her head could not die.
        if (IsMechdusa(npc)) {
            return true;
        }
        int phase = (int)npc.ai[PrimeAiSlots.HeadPhase];

        if (phase == PrimePhase.Uninit || phase == PrimePhase.Intro) {
            npc.dontTakeDamage = true;
            npc.life = 1;
            return false;
        }

        if (stateContext != null && stateContext.DeathPerformanceFinished) {
            return true;
        }

        npc.dontTakeDamage = true;
        npc.life = 1;
        if (!VaultUtils.isClient && stateMachine != null && stateMachine.CurrentState is not PrimeDeathState) {
            stateMachine.ChangeState(new PrimeDeathState());
        }
        return false;
    }

    // In this world he counts as all three of them.
    public override bool? On_PreKill() {
        if (Main.zenithWorld) {
            NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = true;
            if (Main.dedServ) {
                NetMessage.SendData(MessageID.WorldData);
            }
        }
        return base.On_PreKill();
    }

    public override void BossHeadSlot(ref int index) {
        if (!IsMechdusa(npc)) {
            OverhaulAssets.UsePrimeHead(ref index);
        }
    }

    /// <summary>
    /// He is drawn with a frame of his own. The game's own work still has to follow: for a client it adds netOffset to the position before
    /// this, and takes it away at the end of that work. Without it he is seen, and hits, up to 4000 pixels beside his place.
    /// </summary>
    public override bool FindFrame(int frameHeight) {
        if (!IsMechdusa(npc) && ++frameCount > 10) {
            frameCount = 0;
            NextFrame();
        }
        return true;
    }

    private void NextFrame() {
        switch (stateContext?.FrameMode ?? 0) {
            case 1:
                if (++frame > 7 || frame < 4) {
                    frame = 4;
                }
                break;
            case 2:
                if (++frame > 11 || frame < 8) {
                    frame = 8;
                }
                break;
            default:
                if (++frame > 3) {
                    frame = 0;
                }
                break;
        }
    }

    public override bool? Draw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        return IsMechdusa(npc);
    }

    public override bool PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        if (IsMechdusa(npc)) {
            return true;
        }

        if (stateMachine?.CurrentState is PrimeCoinGunFuryState) {
            drawColor = Color.Red;
        }

        Texture2D mainValue = OverhaulAssets.Head.Value;
        Texture2D glowValue = OverhaulAssets.HeadGlow.Value;
        Rectangle rectangle = mainValue.GetRectangle(frame, 12);
        Vector2 orig = rectangle.Size() / 2;

        float sengs = 0.2f;
        for (int i = 0; i < npc.oldPos.Length; i++) {
            Vector2 drawOldPos = npc.oldPos[i] + npc.Size / 2 - Main.screenPosition;
            Main.EntitySpriteDraw(mainValue, drawOldPos, rectangle, Color.White * sengs
                , npc.rotation, orig, npc.scale * (0.8f + sengs), SpriteEffects.None, 0);
            sengs *= 0.8f;
        }

        Vector2 mainPos = npc.Center - Main.screenPosition;
        MechBossThermalRenderer.DrawOutlineHaloByController(spriteBatch, mainValue, mainPos, rectangle,
            npc.rotation, orig, npc.scale, SpriteEffects.None, npc.whoAmI);

        bool shaderApplied = MechBossThermalRenderer.BeginThermalShaderByController(
            spriteBatch, mainValue, rectangle, npc.whoAmI, seed: 0f);
        spriteBatch.Draw(mainValue, mainPos, rectangle, drawColor,
            npc.rotation, orig, npc.scale, SpriteEffects.None, 0);
        if (shaderApplied) {
            MechBossThermalRenderer.EndThermalShader(spriteBatch);
        }

        Main.EntitySpriteDraw(glowValue, mainPos, rectangle
            , Color.White, npc.rotation, orig, npc.scale, SpriteEffects.None, 0);

        // Without the Twins, three images of him around the target make it hard to see where he is.
        if (targetPlayer != null && stateContext != null && stateContext.NoEye
            && npc.ai[PrimeAiSlots.HeadPhase] == PrimePhase.Rage) {
            Vector2 toD = targetPlayer.Center.To(npc.Center);
            Vector2 origpos = targetPlayer.Center - Main.screenPosition;
            float alp = toD.Length() / 400f;
            if (alp > 1) {
                alp = 1;
            }
            Vector2 drawPos1 = new Vector2(-toD.X, toD.Y) + origpos;
            Main.EntitySpriteDraw(mainValue, drawPos1, rectangle
            , drawColor * alp, npc.rotation, orig, npc.scale, SpriteEffects.None, 0);
            Vector2 drawPos2 = new Vector2(-toD.X, -toD.Y) + origpos;
            Main.EntitySpriteDraw(mainValue, drawPos2, rectangle
            , drawColor * alp, npc.rotation, orig, npc.scale, SpriteEffects.None, 0);
            Vector2 drawPos3 = new Vector2(toD.X, -toD.Y) + origpos;
            Main.EntitySpriteDraw(mainValue, drawPos3, rectangle
            , drawColor * alp, npc.rotation, orig, npc.scale, SpriteEffects.None, 0);
        }

        if (InDeathPerformance) {
            PrimeDeathClaws.Draw(spriteBatch, this);
        }
        return false;
    }

    /// <summary>The two bones between an arm and the head. While the arms fly around him there is only one.</summary>
    internal static void DrawArm(SpriteBatch spriteBatch, NPC rCurrentNPC, Vector2 screenPos) {
        int headIndex = (int)rCurrentNPC.ai[PrimeAiSlots.ArmHeadIndex];
        if (PrimeFight.StormCount > 0 || !PrimeFacts.IsAlive(headIndex, NPCID.SkeletronPrime)) {
            return;
        }
        NPC head = Main.npc[headIndex];

        if (InCompactFormation(head)) {
            float rCurrentNPCRotation = rCurrentNPC.rotation;
            Vector2 drawPos = rCurrentNPC.Center + (rCurrentNPCRotation + MathHelper.PiOver2).ToRotationVector2() * -120;
            Rectangle drawRec = OverhaulAssets.UpperArm.Value.GetRectangle();
            Vector2 drawOrig = drawRec.Size() / 2;
            Color color7 = Lighting.GetColor((int)drawPos.X / 16, (int)(drawPos.Y / 16f));
            drawPos -= Main.screenPosition;
            spriteBatch.Draw(OverhaulAssets.UpperArm.Value, drawPos, drawRec, color7, rCurrentNPCRotation, drawOrig, 1f, SpriteEffects.None, 0f);
            spriteBatch.Draw(OverhaulAssets.UpperArmGlow.Value, drawPos, drawRec, Color.White, rCurrentNPCRotation, drawOrig, 1f, SpriteEffects.None, 0f);

            int num24 = Dust.NewDust(rCurrentNPC.Center, 10, 10, DustID.FireworkFountain_Red, 0, 0, 0, Color.Gold, 0.5f);
            Main.dust[num24].noGravity = false;
            return;
        }

        Vector2 vector7 = new Vector2(rCurrentNPC.position.X + rCurrentNPC.width * 0.5f - 5f * rCurrentNPC.ai[0], rCurrentNPC.position.Y + 20f);
        for (int k = 0; k < 2; k++) {
            float num21 = head.position.X + head.width / 2 - vector7.X;
            float num22 = head.position.Y + head.height / 2 - vector7.Y;
            float num23;

            if (k == 0) {
                num21 -= 200f * rCurrentNPC.ai[0];
                num22 += 130f;
                num23 = (float)Math.Sqrt(num21 * num21 + num22 * num22);
                num23 = 92f / num23;
                vector7.X += num21 * num23;
                vector7.Y += num22 * num23;
            }
            else {
                num21 -= 50f * rCurrentNPC.ai[0];
                num22 += 80f;
                num23 = (float)Math.Sqrt(num21 * num21 + num22 * num22);
                num23 = 60f / num23;
                vector7.X += num21 * num23;
                vector7.Y += num22 * num23;
            }

            float rotation7 = (float)Math.Atan2(num22, num21) - 1.57f;
            Color color7 = Lighting.GetColor((int)vector7.X / 16, (int)(vector7.Y / 16f));

            Texture2D value = OverhaulAssets.UpperArm.Value;
            Texture2D glow = OverhaulAssets.UpperArmGlow.Value;
            if (k == 0) {
                value = OverhaulAssets.Forearm.Value;
                glow = OverhaulAssets.ForearmGlow.Value;
            }

            Vector2 drawPos = new Vector2(vector7.X - screenPos.X, vector7.Y - screenPos.Y);
            Vector2 drawOrig = new Vector2(TextureAssets.BoneArm.Width() * 0.5f, TextureAssets.BoneArm.Height() * 0.5f);
            Rectangle drawRec = new Rectangle(0, 0, TextureAssets.BoneArm.Width(), TextureAssets.BoneArm.Height());
            SpriteEffects spriteEffects = k == 1 ? SpriteEffects.None : SpriteEffects.FlipVertically;

            spriteBatch.Draw(value, drawPos, drawRec, color7, rotation7, drawOrig, 1f, spriteEffects, 0f);
            spriteBatch.Draw(glow, drawPos, drawRec, Color.White, rotation7, drawOrig, 1f, spriteEffects, 0f);

            if (k == 0) {
                vector7.X += num21 * num23 / 2f;
                vector7.Y += num22 * num23 / 2f;
            }
            else if (Main.instance.IsActive) {
                vector7.X += num21 * num23 - 16f;
                vector7.Y += num22 * num23 - 6f;
                int num24 = Dust.NewDust(new Vector2(vector7.X, vector7.Y), 30, 10
                    , DustID.FireworkFountain_Red, num21 * 0.02f, num22 * 0.02f, 0, Color.Gold, 0.5f);
                Main.dust[num24].noGravity = true;
            }
        }
    }
}
