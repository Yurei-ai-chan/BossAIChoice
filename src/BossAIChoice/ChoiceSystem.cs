using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoice;

/// <summary>
/// Reads the choices and has the mods hand over their bosses, always before the next one spawns. In multiplayer only the server does
/// that. It tells the clients what is in force, and they do the same.
/// </summary>
internal sealed class ChoiceSystem : ModSystem
{
    static readonly Func<BossGroup, bool> IsAlive = AnyAlive;

    readonly Trails _trails = new();
    ModAdapter _calamity, _infernum, _overhaul;
    ModAdapter[] _adapters = [];
    BossLife _life;

    /// <summary>Null without Calamity, and when it has changed.</summary>
    RushHelpers _rush;

    /// <summary>By the type of the NPC, the boss that it belongs to. A part of Mechdusa belongs to its own boss here.</summary>
    Dictionary<int, GroupState> _owners = [];

    GroupState _mechdusa;

    /// <summary>
    /// She has come, and something of her is still here. Not <see cref="NPC.IsMechQueenUp"/>: that ends with Skeletron Prime, and then
    /// the others would get another AI in the middle of the fight.
    /// </summary>
    bool _isMechdusaHere;

    /// <summary>Hooks can be left that nobody needs, from a moment in which they could not be taken out.</summary>
    bool _hasIdleHooks;

    Hook _comingOfMechdusa;

    /// <summary>
    /// The world that was loaded last belongs to a server. Main.netMode does not say so any more when the world is unloaded: with
    /// "Save &amp; Exit" the game sets it back before.
    /// </summary>
    bool _isGuest;

    /// <summary>On a server, what the clients have been told. On a client, what it has followed.</summary>
    ChoiceSnapshot _known = ChoiceSnapshot.Empty(0);

    /// <summary>
    /// We have given bosses their life in this world. Stays until it is left: a boss can live longer than the number that has
    /// counted for it.
    /// </summary>
    bool _hadLife;

    /// <summary>The bosses that a mod does not let go of here, on a client. The first of them have been named to the player.</summary>
    readonly List<GroupState> _different = [];

    int _named;

    // Replaced by the tests, which have no connection and no chat.
    internal Action<ChoiceSnapshot, int> SendPacket;
    internal Action<GroupState> TellPlayer;

    public ChoiceSystem() => (SendPacket, TellPlayer) = (SendAsPacket, WarnPlayer);

    public GroupState[] Groups { get; private set; } = [];

    /// <summary>The AIs from add-ons that can be chosen, each at the place of its <see cref="AddedAI.Number"/>.</summary>
    public AddedAI[] Added { get; private set; } = [];

    // The game registers the NPCs of every mod before the first of them gets here. But most mods come after us and have not
    // filled their lists yet, so this only looks up where things are and reads nothing.
    public override void PostSetupContent()
    {
        StartWithMods();
        WatchForMechdusa();
    }

    void StartWithMods() => Start(
        new CalamityAdapter(CodeOf("CalamityMod")),
        new InfernumAdapter(CodeOf("InfernumMode"), CodeOf("Luminance"), CodeOf("CalamityMod"), CodeOf("CalamityOverhaul")),
        new OverhaulAdapter(CodeOf("CalamityOverhaul")),
        owner => owner switch
        {
            AiOwner.Calamity => ContentsOf("CalamityMod"),
            AiOwner.Infernum => ContentsOf("InfernumMode"),
            _ => null,
        }, LifeMembers.Find(CodeOf("CalamityMod"), out string missing), missing, AddedAI.Registered, RushMembers.Find(CodeOf("CalamityMod"), out string missingForRush), missingForRush);

    /// <param name="contentsOf">Returns null for a mod that is not loaded.</param>
    /// <param name="life">Null when something is missing that all of it needs. Then we do not touch the life of anybody.</param>
    /// <param name="added">What add-ons bring. Null is nothing.</param>
    /// <param name="rush">Null without Calamity's Boss Rush, and when something of it is missing.</param>
    internal void Start(ModAdapter calamity, ModAdapter infernum, ModAdapter overhaul, Func<AiOwner, ModContents> contentsOf, LifeMembers life, string missingForLife = null, IEnumerable<AddedAI> added = null,
        RushMembers rush = null, string missingForRush = null)
    {
        Added = [.. (added ?? []).Where(IsUsable).OrderBy(ai => ai.Id, StringComparer.Ordinal)];
        for (int i = 0; i < Added.Length; i++)
            Added[i].Number = checked((byte)i);
        (_calamity, _infernum, _overhaul) = (calamity, infernum, overhaul);
        _adapters = [calamity, infernum, overhaul];
        foreach (var adapter in _adapters)
            WarnAbout(adapter);

        var (ofCalamity, ofInfernum) = (contentsOf(AiOwner.Calamity), contentsOf(AiOwner.Infernum));
        Groups = [.. BossTable.All.Select(group => new GroupState(group.Resolve(owner => owner == AiOwner.Calamity ? ofCalamity : ofInfernum)))];
        foreach (var state in Groups)
        {
            foreach (var gap in state.Group.Gaps)
                Mod.Logger.Warn($"{gap.What} is gone, so {state.Group.Key} stays on Auto {(gap.OnlyFor is { } owner ? $"when {owner} is chosen" : "with every choice")}.");
        }
        _mechdusa = Groups.Single(state => state.Group.IsMechdusa);
        _known = ChoiceSnapshot.Empty(Groups.Length);
        _owners = Groups.Where(state => state != _mechdusa).SelectMany(state => state.Group.NpcTypes.Select(type => (type, state))).ToDictionary(pair => pair.type, pair => pair.state);
        StartLife(life, missingForLife);
        WarnAboutRush(missingForRush);
        if (rush == null)
            return;
        _rush = new RushHelpers(rush, MayStayInRush);
        // Without Infernum, the list in force is Calamity's own. But the stage of one boss still does not know what another one brings along.
        if (infernum.Present || Array.Exists(Added, ai => ai.Helpers.Count > 0))
            WarnAboutRush(_rush.ReadOwnList());
    }

    bool IsUsable(AddedAI ai)
    {
        if (ai.FindMistake() is not { } mistake)
            return true;
        Mod.Logger.Warn($"{ai.Id} cannot be chosen: {mistake}.");
        return false;
    }

    // These hooks are always there, and do not belong to one of the mods above: with every boss on Auto, Calamity's setting still has
    // to count for the bosses of Infernum.
    void StartLife(LifeMembers members, string missing)
    {
        if (members == null)
        {
            Mod.Logger.Warn($"Calamity has changed, so the life of bosses stays as the mods set it: {missing}");
            return;
        }
        if (members.MissingForCeaselessVoid is { } missingForVoid)
            Mod.Logger.Warn($"Calamity has changed, so the life of the Ceaseless Void stays as the mods set it: {missingForVoid}");
        var life = new BossLife(members, LifeFactorOf, HasOwnLife);
        try
        {
            life.Install();
            _life = life;
        }
        catch (Exception e)
        {
            life.Dispose();
            Mod.Logger.Warn("The life of bosses stays as the mods set it, because the hooks for it do not fit.", e);
        }
    }

    // All mods are loaded, and no boss has been in the game yet. On a client this is not the main thread, but that one is in the menu.
    public override void OnWorldLoad()
    {
        // A connection that was lost while joining has left what we followed, and there was no OnWorldUnload.
        Restore();
        Main.QueueMainThreadAction(RemoveIdleHooks);
        _isGuest = Main.netMode == NetmodeID.MultiplayerClient;
        _trails.Remember();
    }

    /// <summary>Another game decides, and we follow it.</summary>
    bool IsClient => _isGuest || Main.netMode == NetmodeID.MultiplayerClient;

    // Not while the game is paused. Players and enemies come after this, so nothing has spawned yet in this update and none of
    // the hooked methods is running.
    public override void PreUpdateEntities()
    {
        if (IsClient)
        {
            if (_hasIdleHooks)
                RemoveIdleHooks();
            _hasIdleHooks = false;
            // While joining there was no chat yet.
            for (; _named < _different.Count; _named++)
                TellPlayer(_different[_named]);
            return;
        }
        // All there is to do as long as every boss is on Auto and keeps its life. No search for NPCs either.
        bool changed = LeaveMechdusa() | _hasIdleHooks, hasLife = HasLifeToGive();
        _hasIdleHooks = false;
        if (!changed && !hasLife && ModContent.GetInstance<ChoiceConfig>().IsAllAuto && Array.TrueForAll(Groups, state => state.IsUntouched))
        {
            SetLifeNeeded(false);
            return;
        }

        Decide();
        foreach (var state in Groups)
        {
            UpdateShared(state);
            // Her choice would count for every single one of the three bosses. So only her coming applies it.
            if (state == _mechdusa)
                continue;
            RemoveWaiting(state);
            string before = state.Name;
            if (state.Update(IsAlive))
            {
                changed = true;
                if (Apply(state))
                    Mod.Logger.Info($"{state.Group.Key}: {before} -> {state.Name}");
                else
                    state.WantLife(LifeOf(state, Facts));
            }
            UpdateLife(state);
        }
        if (changed)
            RemoveIdleHooks();
        UpdateLifeNeeded(hasLife);
        TellClients();
    }

    void UpdateLifeNeeded(bool hasLife) => SetLifeNeeded(hasLife || Array.Exists(Groups, state => state.LifeFactor != null));

    /// <summary>Stays until the mod is unloaded, like the hooks for life: also with her on Auto, her parts must not have their own choices.</summary>
    internal void WatchForMechdusa() => _comingOfMechdusa = new Hook(typeof(NPC).GetMethod(nameof(NPC.SpawnMechQueen), [typeof(int)]), (Func<Func<int, bool>, int, bool>)SpawnMechQueen);

    /// <summary>
    /// The only way in which Mechdusa comes. All her parts spawn in here, so her choice has to be in force before. This is in the middle
    /// of an update, where hooks can be added but not taken out.
    /// </summary>
    internal bool SpawnMechQueen(Func<int, bool> original, int player)
    {
        // What the game asks too. It does nothing when one of the three bosses is here.
        if (IsClient || !(Main.remixWorld || Main.getGoodWorld) || Array.Exists(HeadsOfMechdusa, NPC.AnyNPCs))
            return original(player);

        GroupState[] states = [.. Groups.Where(state => state.Group.JoinsMechdusa), _mechdusa];
        var (before, wasHere) = (states.Select(state => (state.Applied, state.Life, state.Added)).ToArray(), _isMechdusaHere);
        // Also when her choice is Auto. Then everything is as without us, whatever was chosen for her parts.
        _isMechdusaHere = true;
        Decide();
        foreach (var state in states)
            Force(state, state.Wanted.Owner, state.WantedLife, state.Wanted.Added);
        UpdateLifeNeeded(HasLifeToGive());
        TellClients();

        bool hasCome = original(player);
        if (!hasCome)
        {
            // Another mod can say no. Mechdusa first, because her parts have the same NPCs.
            (_isMechdusaHere, _hasIdleHooks) = (wasHere, true);
            Decide();
            for (int i = states.Length - 1; i >= 0; i--)
                Force(states[i], before[i].Applied, before[i].Life, before[i].Added);
            UpdateLifeNeeded(HasLifeToGive());
            TellClients();
        }
        return hasCome;
    }

    static readonly int[] HeadsOfMechdusa = [NPCID.SkeletronPrime, NPCID.TheDestroyer, NPCID.Retinazer, NPCID.Spazmatism];

    /// <summary>When nothing of her is left, not even a probe, her parts have their own choices again.</summary>
    /// <returns>Whether something has changed.</returns>
    bool LeaveMechdusa()
    {
        if (!_isMechdusaHere || IsAlive(_mechdusa.Group))
            return false;
        _isMechdusaHere = false;
        Force(_mechdusa, AiOwner.Auto, default);
        return true;
    }

    /// <summary>Does not ask whether anything of the boss is alive: a probe can be left from a fight before.</summary>
    void Force(GroupState state, AiOwner owner, LifeDecision life, AddedAI added = null)
    {
        if (state.HasShared)
            Share(state, false);
        var (before, name) = ((state.Applied, state.Added), state.Name);
        state.Force(owner, life, added);
        if ((owner, added) == before)
            return;
        if (Apply(state))
            Mod.Logger.Info($"{state.Group.Key}: {name} -> {state.Name}");
        else
        {
            state.WantLife(LifeOf(state, Facts));
            state.TakeLife();
        }
    }

    void SetLifeNeeded(bool needed)
    {
        if (_life == null)
            return;
        _life.IsNeeded = needed;
        _hadLife |= needed;
    }

    WorldFacts Facts =>
        // NPC.SpawnMechQueen asks for one of these two seeds, but the game only calls it with both.
        new(Main.remixWorld && Main.getGoodWorld, _calamity.Facts, _infernum.Facts, _overhaul.Facts, _isMechdusaHere);

    /// <summary>Works out what each boss should use now, without changing anything.</summary>
    public void Decide()
    {
        var config = ModContent.GetInstance<ChoiceConfig>();
        var world = Facts;
        _life?.ReadBoost();
        foreach (var state in Groups)
        {
            state.Want(DecisionFor(state.Group, config, world));
            state.WantLife(LifeOf(state, world));
        }
    }

    Decision DecisionFor(BossGroup group, ChoiceConfig config, in WorldFacts world)
    {
        if (HostOf(group) is { } host)
        {
            var asHelper = ChoicePolicy.Decide(group, host.Added, world);
            return asHelper.Added == null ? asHelper : asHelper with { Reason = ChoiceReason.PartOfFight };
        }
        if (AddedFor(group) is { } added)
            return ChoicePolicy.Decide(group, added, world);
        var (choice, byDefault) = config.ChoiceFor(group);
        var decision = ChoicePolicy.Decide(group, choice, world, byDefault);
        return config.AddedFor(group.Key) is { } missing ? decision with { Reason = ChoiceReason.AddonMissing, Problem = missing } : decision;
    }

    /// <summary>The AI from an add-on that was chosen for the boss. Null when there is none, or when its add-on is not loaded.</summary>
    internal AddedAI AddedFor(BossGroup group)
    {
        if (ModContent.GetInstance<ChoiceConfig>().AddedFor(group.Key) is { } id)
        {
            foreach (var ai in Added)
            {
                if (ai.Id == id && ai.Boss == group.Key)
                    return ai;
            }
        }
        return null;
    }

    /// <summary>The boss that is here with an AI from an add-on and calls this one into its fight, or null. When there are two, the first in the table.</summary>
    GroupState HostOf(BossGroup group)
    {
        foreach (var state in Groups)
        {
            if (state.Added is { } ai && ai.Boss == state.Group.Key && ai.Helpers.Contains(group.Key) && IsAlive(state.Group))
                return state;
        }
        return null;
    }

    /// <summary>For <see cref="AddedAI.IsInForce"/>.</summary>
    internal bool IsInForce(AddedAI ai, string boss)
    {
        foreach (var state in Groups)
        {
            if (state.Added == ai && state.Group.Key == boss)
                return true;
        }
        return false;
    }

    /// <summary>A number is set, or Calamity's setting has to be saved from Infernum.</summary>
    bool HasLifeToGive()
    {
        if (_life == null)
            return false;
        _life.ReadBoost();
        return !ModContent.GetInstance<LifeConfig>().HasNoNumber || _life.Boost != 0 && _infernum.Facts.ModeActive;
    }

    LifeDecision LifeOf(GroupState state, in WorldFacts world) =>
        _life == null || state.Group.NpcTypes.Length == 0 || state.Group.Key == "CeaselessVoid" && _life.MissingForCeaselessVoid != null
            ? default
            // One that was called has the life of the boss that calls it, which is already in the fight.
            : state.Wanted.Reason == ChoiceReason.PartOfFight ? HostOf(state.Group).Life : LifePolicy.Decide(state.Group, state.Wanted.Owner, world, ModContent.GetInstance<LifeConfig>().NumberOf, _life.Boost);

    void UpdateLife(GroupState state)
    {
        if (!state.IsLifePending)
            return;
        if (IsAlive(state.Group))
        {
            // One that waits would hold the new life back for good, as it does with a choice. Nobody has hit it yet, so it can have
            // the new life where it is. Before, it had what Infernum gave it when we did nothing.
            if (state.Group.WaitsWhileZero is not { } place || state.Applied is not (AiOwner.Auto or AiOwner.Infernum) || !_infernum.LetsWaitingLeave || !IsOnlyWaiting(state.Group, place))
                return;
            float change = (state.WantedLife.Factor ?? 1) / (state.LifeFactor ?? 1);
            foreach (var npc in Main.ActiveNPCs)
            {
                if (Array.IndexOf(state.Group.NpcTypes, npc.type) < 0 || !_life.IsScaled(npc.type))
                    continue;
                npc.life = npc.lifeMax = LifePolicy.Scale(npc.lifeMax, change);
                if (Main.netMode == NetmodeID.Server)
                    npc.netUpdate = true;
            }
        }
        state.TakeLife();
    }

    // The Dreadnautilus is only a boss with Infernum's AI, which makes it one after Calamity's setting has counted.
    bool HasOwnLife(int type) => _owners.TryGetValue(type, out var owner)
        ? owner.Group.SleepsAtFirst && owner.Life.Source is LifeSource.Boss or LifeSource.Ai
        : type == NPCID.BloodNautilus && _infernum.HasAI(type) && _infernum.Facts.ModeActive;

    /// <summary>For an NPC that is about to get its life. Also for one that Calamity's setting does not count for, when it belongs to a boss.</summary>
    float? LifeFactorOf(int type)
    {
        if (_owners.TryGetValue(type, out var owner))
            return (_isMechdusaHere && owner.Group.JoinsMechdusa ? _mechdusa : owner).LifeFactor;
        // Helpers of a boss that also live without it.
        foreach (var state in Groups)
        {
            if (Array.IndexOf(state.Group.Shared, type) >= 0 && IsAlive(state.Group))
                return state.LifeFactor;
        }
        if (!_life.IsScaled(type))
            return null;
        // Those of any other mod are not our business. They can read Calamity's setting themselves.
        string mod = NPCLoader.GetNPC(type)?.Mod.Name;
        if (mod is not (null or "CalamityMod" or "InfernumMode"))
            return null;
        return LifePolicy.DecideWithoutChoice(mod == "InfernumMode" || _infernum.HasAI(type), Facts, ModContent.GetInstance<LifeConfig>().NumberOf, _life.Boost).Factor;
    }

    /// <summary>Whether a server has to tell the clients the life of such an NPC. They work it out without our factor.</summary>
    internal bool MayHaveOurLife(int type) =>
        _hadLife && (_owners.ContainsKey(type) || Array.Exists(Groups, state => Array.IndexOf(state.Group.Shared, type) >= 0) || _life.IsScaled(type));

    // The fight lasts as long as anything of the boss is there: the Leviathan and Anahita come one after the other.
    void UpdateShared(GroupState state)
    {
        if (state.Group.SharedPart == null || state.Applied == AiOwner.Auto)
            return;
        bool isFight = IsAlive(state.Group);
        if (isFight != state.HasShared)
            Share(state, isFight);
    }

    /// <summary>
    /// Something has just spawned. Cryogen calls her golem in her very first update, and only those that come after this have the
    /// choice. This is in the middle of an update, where hooks can be added but not taken out, and nothing here takes one out.
    /// </summary>
    internal void HasCome(NPC npc)
    {
        if (IsClient || !_owners.TryGetValue(npc.type, out var state) || state.HasShared)
            return;
        UpdateShared(state);
        if (state.HasShared)
            TellClients();
    }

    // Tried once for each fight. When a mod fails here, the mods get these NPCs back, and the boss itself after the fight.
    void Share(GroupState state, bool isFight)
    {
        var shared = state.Group.SharedPart;
        (state.HasShared, state.IsSharedRefused) = (isFight, false);
        foreach (var adapter in _adapters)
        {
            if (HandOver(adapter, shared, state, isFight))
                continue;
            foreach (var other in _adapters)
                other.SetBlocked(shared, false);
            state.IsSharedRefused = true;
            WarnAbout(adapter);
            return;
        }
    }

    /// <summary>Has the mod leave the group alone, as far as what is in force for the boss needs it.</summary>
    /// <param name="group">The boss, or what it has only during the fight.</param>
    bool HandOver(ModAdapter adapter, BossGroup group, GroupState state, bool isFight = true)
    {
        bool isReplaced = ChoicePolicy.Replaces(state.Added, adapter.Owner), isCleared = ChoicePolicy.Clears(group, state.Applied, adapter.Owner);
        if (adapter.SetBlocked(group, isFight && (isReplaced || isCleared || ChoicePolicy.Blocks(state.Applied, adapter.Owner)), isReplaced || isCleared))
            return true;
        // A choice does not need that Calamity's AI is cleared: without it, the boss is as it always was.
        if (isCleared)
            WarnAbout(adapter);
        return isCleared;
    }

    // One that waits would hold the choice back for good: nobody can hit it, and it does not leave. Infernum takes them out of the
    // world in the same way when its mode is turned off.
    void RemoveWaiting(GroupState state)
    {
        if (state.Group.WaitsWhileZero is not { } place || !state.IsPending)
            return;
        // With Calamity's AI the same number means something else, so Infernum's must be in use. Between Auto and Infernum the boss
        // keeps the AI that it has, so it can stay.
        if (state.Applied is not (AiOwner.Auto or AiOwner.Infernum) || !ChoicePolicy.Blocks(state.Wanted.Owner, AiOwner.Infernum))
            return;
        if (!_infernum.LetsWaitingLeave || !IsOnlyWaiting(state.Group, place))
            return;
        foreach (var npc in Main.ActiveNPCs)
        {
            if (Array.IndexOf(state.Group.NpcTypes, npc.type) < 0)
                continue;
            npc.active = false;
            _infernum.HasLeft(npc);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, number: npc.whoAmI);
        }
        Mod.Logger.Info($"{state.Group.Key}: the choice has changed, so the one that was only waiting in the world has left.");
    }

    /// <summary>Something of the boss is there, and all of it is a boss that waits, or a part of its body. Anything else means a fight.</summary>
    static bool IsOnlyWaiting(BossGroup group, int place)
    {
        bool isThere = false;
        foreach (var npc in Main.ActiveNPCs)
        {
            if (Array.IndexOf(group.NpcTypes, npc.type) < 0)
                continue;
            isThere = true;
            var boss = npc.type == group.NpcTypes[0] ? npc : npc.realLife >= 0 ? Main.npc[npc.realLife] : null;
            if (boss is not { active: true } || boss.type != group.NpcTypes[0] || boss.ai[place] != 0)
                return false;
        }
        return isThere;
    }

    /// <summary>All of it or nothing. When one mod does not let go, the boss is on Auto again, and the next decision says why.</summary>
    bool Apply(GroupState state)
    {
        // Now nothing of the boss is alive.
        _trails.PutBack(state.Group.NpcTypes);
        // A server has asked before it has decided. A client is told, but something can be missing only there.
        if (state.Added?.Problem is { } problem)
        {
            Mod.Logger.Warn($"{state.Name} cannot be used: {problem}");
            PutBack(state);
            return false;
        }
        foreach (var adapter in _adapters)
        {
            if (HandOver(adapter, state.Group, state))
                continue;
            PutBack(state);
            WarnAbout(adapter);
            return false;
        }
        foreach (var adapter in _adapters)
            LogNotes(adapter);
        if (KeepsHelpersInRush(state))
            WarnAboutRush(_rush?.Install());
        return true;
    }

    /// <summary>With the AI of somebody else than Infernum, a boss calls helpers that Infernum has not thought of. So does one that calls other bosses.</summary>
    bool KeepsHelpersInRush(GroupState state) => _infernum.Present && ChoicePolicy.Blocks(state.Applied, AiOwner.Infernum) || state.Added is { Helpers.Count: > 0 };

    /// <summary>Calamity's Boss Rush is about to take this NPC away, because the list in force does not have it.</summary>
    /// <param name="boss">The boss whose stage it is.</param>
    bool MayStayInRush(int boss, int type)
    {
        if (!_owners.TryGetValue(boss, out var state) || !KeepsHelpersInRush(state))
            return false;
        if (_rush.IsOnOwnList(boss, type))
            return true;
        if (state.Added is not { } ai || ai.Boss != state.Group.Key)
            return false;
        // No list knows that this fight has other bosses in it, with helpers of their own.
        foreach (var other in Groups)
        {
            if (ai.Helpers.Contains(other.Group.Key) && (Array.IndexOf(other.Group.NpcTypes, type) >= 0 || Array.IndexOf(other.Group.Shared, type) >= 0 || _rush.IsOnOwnList(other.Group.NpcTypes[0], type)))
                return true;
        }
        return false;
    }

    void WarnAboutRush(string missing)
    {
        if (missing != null)
            Mod.Logger.Warn($"Calamity has changed. Choices still work, but in the Boss Rush some helpers of a boss can be taken away: {missing}");
    }

    void PutBack(GroupState state)
    {
        foreach (var adapter in _adapters)
            adapter.SetBlocked(state.Group, false);
        state.Reset();
    }

    ChoiceSnapshot InForce => ChoiceSnapshot.Of(Groups, _isMechdusaHere);

    /// <summary>On a server: what is new, before a packet with a boss can need it.</summary>
    void TellClients()
    {
        if (Main.netMode != NetmodeID.Server)
            return;
        var now = InForce;
        if (now.Equals(_known))
            return;
        _known = now;
        SendPacket(now, -1);
    }

    /// <summary>To a player who has just joined. The game sends nothing of ours while they do, only what is in <see cref="NetSend"/>.</summary>
    internal void Tell(int client) => SendPacket(InForce, client);

    void SendAsPacket(ChoiceSnapshot snapshot, int client)
    {
        var packet = Mod.GetPacket();
        snapshot.Write(packet);
        packet.Send(client);
    }

    // The game sends this with everything else about the world, to one who joins before the first NPC, and often in the middle of fights.
    public override void NetSend(BinaryWriter writer) => InForce.Write(writer);

    public override void NetReceive(BinaryReader reader)
    {
        var snapshot = ChoiceSnapshot.Read(reader, Groups.Length, ignored => Mod.Logger.Warn($"The server says something about a boss that we do not know: {ignored}"), Added);
        // Nobody can tell a server what to do.
        if (Main.netMode == NetmodeID.MultiplayerClient)
            Follow(snapshot);
    }

    /// <summary>
    /// On a client: at once, because the boss can be in the next packet. We do not look whether something of it is alive, the server
    /// has done that. What stays as it was is not touched.
    /// </summary>
    internal void Follow(ChoiceSnapshot now)
    {
        if (now.Equals(_known))
            return;
        var before = _known;
        (_known, _isMechdusaHere) = (now, now.IsMechdusaHere);
        // What goes back to Auto comes first: Mechdusa has the NPCs of three other bosses, and they never have a choice together.
        foreach (bool toAuto in (bool[])[true, false])
        {
            for (int place = 0; place < Groups.Length; place++)
            {
                if (now[place] != before[place] && (now[place].Applied == AiOwner.Auto) == toAuto)
                    Follow(Groups[place], before[place], now[place]);
            }
        }
        if (_life != null)
            _life.IsFollowing = Array.Exists(Groups, state => state.LifeFactor != null);
        _hasIdleHooks = true;
    }

    void Follow(GroupState state, in ChoiceSnapshot.Boss before, in ChoiceSnapshot.Boss now)
    {
        bool isNew = (now.Applied, now.Added) != (before.Applied, before.Added);
        if (state.HasShared && (isNew || !now.HasShared))
            Share(state, false);
        // What does not work here is not tried again before the server changes it.
        state.Force(isNew ? now.Applied : state.Applied, now.Life, isNew ? now.Added : state.Added);
        if (isNew)
        {
            if (Apply(state))
                Mod.Logger.Info($"{state.Group.Key}: {before.Added?.Id ?? before.Applied.ToString()} -> {state.Name}, as on the server");
            else
            {
                // On Auto here, but the server still says how much life it has.
                state.Force(AiOwner.Auto, now.Life);
                NoteDifferent(state);
            }
        }
        if (!now.HasShared || state.HasShared || (state.Applied, state.Added) != (now.Applied, now.Added) || state.Group.SharedPart == null)
            return;
        Share(state, true);
        if (state.IsSharedRefused)
            NoteDifferent(state);
    }

    void NoteDifferent(GroupState state)
    {
        Mod.Logger.Warn($"{state.Group.Key} runs differently here than on the server.");
        if (!_different.Contains(state))
            _different.Add(state);
    }

    void WarnPlayer(GroupState state) =>
        Main.NewText(Mod.GetLocalization("Status.DifferentHere").Format(Mod.GetLocalization($"Configs.ChoiceConfig.{state.Group.Key}.Label")), Color.Red);

    // This is the thread that saves the world, while the main thread already draws the menu. So the hooks only go out over there.
    public override void OnWorldUnload()
    {
        if (!IsClient)
        {
            Restore();
            Main.QueueMainThreadAction(RemoveIdleHooks);
            return;
        }
        // When the server is gone, the main thread can still be in the middle of a boss.
        Main.QueueMainThreadAction(() =>
        {
            Restore();
            RemoveIdleHooks();
        });
    }

    // Leaving the world has done all this. Just in case: without it, the other mods would keep what we changed. Most of them are
    // unloaded before us, so their lists can be gone, and the game has already undone our hooks.
    public override void Unload()
    {
        Restore();
        RemoveIdleHooks();
        _life?.Dispose();
        _comingOfMechdusa?.Dispose();
        AddedAI.Registered.Clear();
        Added = [];
    }

    void Restore()
    {
        SetLifeNeeded(false);
        if (_life != null)
            _life.IsFollowing = false;
        _isMechdusaHere = _hadLife = false;
        foreach (var adapter in _adapters)
            adapter.RestoreAll();
        foreach (var state in Groups)
            state.Reset();
        _known = ChoiceSnapshot.Empty(Groups.Length);
        _different.Clear();
        _named = 0;
    }

    void RemoveIdleHooks()
    {
        foreach (var adapter in _adapters)
            adapter.RemoveIdleHooks();
        if (!Array.Exists(Groups, KeepsHelpersInRush))
            _rush?.Remove();
    }

    void WarnAbout(ModAdapter adapter)
    {
        if (adapter.Problem != null)
            Mod.Logger.Warn($"Cannot control {adapter.Owner}, so choices that need it stay on Auto. Missing or changed: {adapter.Problem}");
        LogNotes(adapter);
    }

    void LogNotes(ModAdapter adapter)
    {
        foreach (string note in adapter.TakeNotes())
            Mod.Logger.Warn($"{adapter.Owner} has changed. Choices still work, but we do without: {note}");
    }

    static bool AnyAlive(BossGroup group)
    {
        foreach (var npc in Main.ActiveNPCs)
        {
            if (Array.IndexOf(group.NpcTypes, npc.type) >= 0)
                return true;
        }
        return false;
    }

    static Assembly CodeOf(string mod) => ModLoader.TryGetMod(mod, out var found) ? found.Code : null;

    static ModContents ContentsOf(string mod) => !ModLoader.TryGetMod(mod, out var found) ? null : new ModContents(
        found.GetContent<ModNPC>().Select(npc => new ModContents.Npc(npc.GetType().Namespace, npc.Name, npc.Type)),
        ModContents.FoldersOf(found.Code),
        name => found.TryFind(name, out ModProjectile projectile) ? projectile.Type : null);
}
