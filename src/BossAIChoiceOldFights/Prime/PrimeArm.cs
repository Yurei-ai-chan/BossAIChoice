// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalSkeletronPrime/PrimeArm.cs at commit 6e4c39c766.

using InnoVault.GameSystem;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Prime;

/// <summary>What all four arms do in the same way: stay with the head, and do what he does while he dashes, during the storm and at the end.</summary>
internal abstract class PrimeArm : NPCOverride
{
    internal bool bossRush;
    internal bool masterMode;
    internal bool death;
    internal bool viceAlive;
    internal bool cannonAlive;
    internal bool sawAlive;
    internal bool laserAlive;
    internal NPC head;
    internal Player player;
    internal int frame;
    internal PrimeArmStateContext armContext;
    internal VaultStateMachine<PrimeArmStateContext> armStateMachine;

    protected abstract PrimeArmStateBase CreateInitialState();
    /// <summary>When it explodes after he has lost half of his life. One arm after the other.</summary>
    protected abstract int DetonationDelay { get; }
    /// <summary>Its place in the ring around him</summary>
    protected abstract int FormationIndex { get; }

    public sealed override bool CanOverride() => OverhaulPrime.IsPrimeOurs;

    public sealed override void SetProperty() {
        armContext = null;
        armStateMachine = null;
    }

    public override bool AI() {
        if (NPC.IsMechQueenUp) {
            return true;
        }

        bossRush = OtherMods.BossRush;
        masterMode = Main.masterMode || bossRush;
        death = OtherMods.DeathMode || bossRush;
        int headIndex = (int)npc.ai[PrimeAiSlots.ArmHeadIndex];
        npc.spriteDirection = -(int)npc.ai[PrimeAiSlots.ArmSide];
        npc.damage = 0;
        npc.dontTakeDamage = false;

        RegisterWorldIndex();
        HeadPrimeAI.FindPlayer(npc);
        player = Main.player[npc.target];
        HeadPrimeAI.CheakRam(out cannonAlive, out viceAlive, out sawAlive, out laserAlive);

        npc.aiStyle = -1;

        if (!PrimeFacts.IsAlive(headIndex, NPCID.SkeletronPrime)) {
            KillSelfOnServer();
            return false;
        }
        head = Main.npc[headIndex];

        for (int i = 0; i < npc.buffImmune.Length; i++) {
            npc.buffImmune[i] = true;
        }

        // The context first: for a player who joins, the arm begins in the state of the server, and some states look at the player at once.
        UpdateContext();
        EnsureStateMachine();

        PrimeStateIndex headState = HeadPrimeAI.GetStateIndex(head);
        int headPhase = (int)head.ai[PrimeAiSlots.HeadPhase];

        if (headState == PrimeStateIndex.PhaseTransition) {
            RunDetonationSequence();
            return false;
        }

        if (headPhase >= PrimePhase.Rage) {
            KillSelfOnServer();
            return false;
        }

        if (headState == PrimeStateIndex.Despawn && npc.timeLeft > 10) {
            npc.timeLeft = 10;
        }

        if (HandleFormationOverride(headState)) {
            return false;
        }

        ai[0]++;
        armContext.DontAttack = ai[0] < PrimeAiSlots.ArmSpawnGraceFrames;

        UpdateVisualDecay();
        ArmPreUpdate();
        armStateMachine.Update();
        ArmPostUpdate();
        return false;
    }

    protected virtual void ArmPreUpdate() { }

    protected virtual void ArmPostUpdate() { }

    private void EnsureStateMachine() {
        if (armStateMachine != null) {
            return;
        }

        armStateMachine = new NpcStateMachine<PrimeArmStateContext>(armContext, aiSlot: PrimeAiSlots.ArmStateSlot);

        IVaultState<PrimeArmStateContext> syncedState = null;
        int syncedStateId = (int)npc.ai[PrimeAiSlots.ArmStateSlot];
        if (VaultUtils.isClient && syncedStateId > 0) {
            syncedState = VaultStateRegistry<PrimeArmStateContext>.Create(syncedStateId);
        }
        PrimeArmStateBase initialState = CreateInitialState();
        // The number of the server has not arrived yet. 0 is no state of an arm.
        if (VaultUtils.isClient && syncedStateId == 0) {
            npc.ai[PrimeAiSlots.ArmStateSlot] = initialState.StateId;
        }
        armStateMachine.SetInitialState(syncedState ?? initialState);
    }

    private void UpdateContext() {
        armContext ??= new PrimeArmStateContext();
        armContext.Npc = npc;
        armContext.Head = head;
        armContext.Target = player;
        armContext.Owner = this;
        armContext.BossRush = bossRush;
        armContext.MasterMode = masterMode;
        armContext.Death = death;
        armContext.ViceAlive = viceAlive;
        armContext.CannonAlive = cannonAlive;
        armContext.SawAlive = sawAlive;
        armContext.LaserAlive = laserAlive;
    }

    private void RegisterWorldIndex() {
        if (npc.type == NPCID.PrimeLaser) {
            PrimeFight.Laser = npc.whoAmI;
        }
        else if (npc.type == NPCID.PrimeCannon) {
            PrimeFight.Cannon = npc.whoAmI;
        }
        else if (npc.type == NPCID.PrimeSaw) {
            PrimeFight.Saw = npc.whoAmI;
        }
        else if (npc.type == NPCID.PrimeVice) {
            PrimeFight.Vice = npc.whoAmI;
        }
    }

    /// <summary>During the storm the arms are folded, while he dashes they fly around him. In both cases nobody can hurt them.</summary>
    private bool HandleFormationOverride(PrimeStateIndex headState) {
        bool fold = PrimeFight.StormCount > 0
            || headState == PrimeStateIndex.TeleportRecover;
        bool spin = headState is PrimeStateIndex.SpinDash or PrimeStateIndex.RageDash or PrimeStateIndex.DayEnrage;

        if (!fold && !spin) {
            return false;
        }

        npc.dontTakeDamage = true;
        npc.damage = 0;
        npc.velocity = Vector2.Zero;

        if (fold) {
            float rot = MathHelper.TwoPi / 4 * FormationIndex + head.rotation;
            Vector2 toPoint = head.Center + rot.ToRotationVector2() * head.width;
            npc.Center = Vector2.Lerp(npc.Center, toPoint, 0.2f);
            npc.rotation = head.Center.To(npc.Center).ToRotation() - MathHelper.PiOver2;
        }
        else {
            float orbitClock = head.TryGetOverride<HeadPrimeAI>(out var headOverride) ? headOverride.ai[PrimeAiSlots.OverrideOrbitClock] : 0f;
            float rot = orbitClock * 0.2f + MathHelper.TwoPi / 4 * FormationIndex;
            Vector2 toPoint = head.Center + rot.ToRotationVector2() * head.width * 2;
            float origRot = head.Center.To(npc.Center).ToRotation();
            npc.Center = Vector2.Lerp(npc.Center, toPoint, 0.5f);
            npc.rotation = origRot - MathHelper.PiOver2;
        }
        return true;
    }

    private void RunDetonationSequence() {
        npc.dontTakeDamage = true;
        npc.damage = 0;
        npc.velocity = Vector2.Zero;

        float rot = MathHelper.TwoPi / 4 * FormationIndex + head.rotation;
        Vector2 toPoint = head.Center + rot.ToRotationVector2() * head.width;
        npc.Center = Vector2.Lerp(npc.Center, toPoint, 0.25f);
        npc.rotation = head.Center.To(npc.Center).ToRotation() - MathHelper.PiOver2;

        npc.localAI[2]++;

        if (!VaultUtils.isServer && npc.localAI[2] > DetonationDelay - 14 && Main.GameUpdateCount % 2 == 0) {
            Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height,
                DustID.FireworkFountain_Red, 0, 0, 100, Color.OrangeRed, Main.rand.NextFloat(1.2f, 2f));
            dust.noGravity = true;
        }

        if (npc.localAI[2] >= DetonationDelay && !VaultUtils.isClient) {
            npc.life = 0;
            npc.HitEffect();
            npc.active = false;
            npc.netUpdate = true;
        }
    }

    private void KillSelfOnServer() {
        if (VaultUtils.isClient) {
            return;
        }
        npc.life = 0;
        npc.HitEffect();
        npc.active = false;
        npc.netUpdate = true;
    }

    private void UpdateVisualDecay() {
        armContext.RecoilIntensity *= 0.88f;
        if (armContext.RecoilIntensity < 0.1f) {
            armContext.RecoilIntensity = 0f;
        }

        if (!VaultUtils.isServer && armContext.RecoilIntensity > 2f && Main.rand.NextBool(2)) {
            Vector2 smokePos = npc.Center + armContext.AimDirection * 45f;
            Vector2 smokeVel = armContext.AimDirection * Main.rand.NextFloat(1f, 3f) + Main.rand.NextVector2Circular(1, 1);
            Dust dust = Dust.NewDustDirect(smokePos, 1, 1, DustID.Smoke, smokeVel.X, smokeVel.Y,
                100, default, Main.rand.NextFloat(1.2f, 2.0f));
            dust.noGravity = false;
            dust.velocity *= 0.8f;
        }
    }
}
