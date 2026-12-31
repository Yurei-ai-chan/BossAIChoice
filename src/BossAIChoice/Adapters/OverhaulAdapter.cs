using System;
using System.Collections.Generic;
using System.Reflection;
using BossAIChoice.Core;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;

namespace BossAIChoice.Adapters;

/// <summary>What we need of Calamity Overhaul. Read in version 0.9209.</summary>
internal sealed class OverhaulMembers
{
    const string Prime = "CalamityOverhaul.Content.NPCs.BrutalNPCs.BrutalSkeletronPrime.";

    public Func<bool> BrutalActive { get; private init; }

    /// <summary>A boss whose type is in here gets no new AI when it spawns.</summary>
    public Func<HashSet<int>> DisabledReworkTypes { get; private init; }

    public MethodInfo ScaleStats { get; private init; }

    /// <summary>Only for Skeletron Prime. Null when <see cref="MissingForPrime"/> says what is missing.</summary>
    public MethodInfo FindExecutionHead { get; private init; }

    public string MissingForPrime { get; private init; }

    /// <summary>
    /// Brutal World gives about 25 groups of ordinary enemies new moves. These are the groups with helpers of a boss, and the
    /// bosses that need them. Where none is named, they only come in worlds "For the worthy".
    /// </summary>
    public static readonly (string Class, string[] Bosses)[] Mobs =
    [
        ("SlimeKin.SlimeKinNPC", ["KingSlime"]),
        ("JungleHell.JungleHellNPC", ["QueenBee"]), // also the Fire Imps of the Wall of Flesh
        ("EvilBiome.EvilBiomeMobsNPC", ["HiveMind", "Perforators"]),
        ("DungeonDeep.DungeonDeepNPC", []), // the Dark Casters of Skeletron
    ];

    /// <summary>
    /// For each of <see cref="Mobs"/>, the method that reads the mode when an enemy appears. An enemy that it leaves out has no
    /// new moves for as long as it lives. Null when the text next to it says what is missing.
    /// </summary>
    public (MethodInfo Method, string Missing)[] BindMobs { get; private init; }

    /// <summary>Only a sky, so a choice can do without it. Null when <see cref="MissingExtras"/> says what is missing.</summary>
    public MethodInfo StartMachineEffect { get; private init; }

    public Action<bool> SetMachineEffect { get; private init; }

    /// <summary>Makes the world darker while the Moon Lord is on his way, before he is there.</summary>
    public MethodInfo UpdateEclipse { get; private init; }

    public string MissingExtras { get; private init; }

    public string MissingEclipse { get; private init; }

    public static OverhaulMembers Find(Assembly overhaul, out string missing)
    {
        var find = new MemberFinder(overhaul);
        var findPrime = new MemberFinder(overhaul);
        var findExtras = new MemberFinder(overhaul);
        var head = findPrime.Method(findPrime.Type(Prime + "PrimeVicePerformancePlayer"), "FindExecutionHead", true, findPrime.Type(Prime + "HeadPrimeAI"), typeof(NPC).MakeByRefType());
        var effect = findExtras.Type(Prime + "MachineEffect");
        var start = findExtras.Method(effect, "Start", true, typeof(void));
        var set = findExtras.StaticFieldSetter<bool>(effect, "IsActive");
        var findEclipse = new MemberFinder(overhaul);
        var brutal = find.StaticProperty<bool>(find.Type("CalamityOverhaul.Content.GameModes.GameModeSystem"), "BrutalActive");
        var members = new OverhaulMembers
        {
            BrutalActive = brutal,
            DisabledReworkTypes = find.StaticField<HashSet<int>>(find.Type("CalamityOverhaul.Content.NPCs.BrutalNPCOverride"), "DisabledReworkTypes"),
            ScaleStats = find.Method(find.Type("CalamityOverhaul.Content.GameModes.GameModeNPC"), "SetDefaults", false, typeof(void), typeof(NPC)),
            FindExecutionHead = head,
            MissingForPrime = findPrime.Missing,
            BindMobs = Array.ConvertAll(Mobs, mobs =>
            {
                var findMobs = new MemberFinder(overhaul);
                var method = findMobs.Method(findMobs.Type("CalamityOverhaul.Content.GameModes.BrutalMobs." + mobs.Class), "SetDefaults", false, typeof(void), typeof(NPC));
                return (method, findMobs.Missing);
            }),
            StartMachineEffect = findExtras.Missing == null ? start : null,
            SetMachineEffect = set,
            MissingExtras = findExtras.Missing,
            UpdateEclipse = findEclipse.ThatReads(brutal?.Method, findEclipse.Method(findEclipse.Type("CalamityOverhaul.Content.NPCs.BrutalNPCs.BrutalMoonLord.Rendering.MLordEclipse"), "Update", true, typeof(void))),
            MissingEclipse = findEclipse.Missing,
        };
        missing = find.Missing;
        return missing == null ? members : null;
    }
}

internal sealed class OverhaulAdapter : ModAdapter
{
    // MonoMod takes object for a class that we cannot name.
    delegate object FindHead(out NPC head);

    delegate object FindHeadHook(FindHead original, out NPC head);

    OverhaulMembers _members;
    AddedTypes _disabled;

    /// <param name="overhaul">The code of the mod, or null when it is not loaded.</param>
    public OverhaulAdapter(Assembly overhaul) : base(AiOwner.Overhaul, overhaul != null) => Look(() =>
    {
        _members = OverhaulMembers.Find(overhaul, out string missing);
        _disabled = new AddedTypes(_members?.DisabledReworkTypes);
        SetProblemWith("SkeletronPrime", _members?.MissingForPrime);
        for (int i = 0; i < _members?.BindMobs.Length; i++)
        {
            string missingMobs = _members.BindMobs[i].Missing;
            foreach (string boss in OverhaulMembers.Mobs[i].Bosses)
                SetProblemWith(boss, missingMobs);
            if (OverhaulMembers.Mobs[i].Bosses.Length == 0)
                Note(missingMobs);
        }
        Note(_members?.MissingExtras);
        Note(_members?.MissingEclipse);
        return missing;
    });

    protected override bool IsModeActive() => _members.BrutalActive();

    protected override IEnumerable<IDisposable> Install()
    {
        yield return new Hook(_members.ScaleStats, (Action<Action<object, NPC>, object, NPC>)ScaleStats);
        yield return IfFound(_members.FindExecutionHead, (FindHeadHook)FindExecutionHead);
        foreach (var (method, _) in _members.BindMobs)
            yield return IfFound(method, (Action<Action<object, NPC>, object, NPC>)UnlessBlocked);
    }

    protected override IEnumerable<IDisposable> InstallLooks()
    {
        yield return Optional(_members.StartMachineEffect, (Action<Action>)StartMachineEffect);
        yield return Attempt(_members.UpdateEclipse, () => WithoutMode(_members.UpdateEclipse, _members.BrutalActive.Method, () => IsBlocked(NPCID.MoonLordCore)));
    }

    protected override void Block(BossGroup group) => _disabled.Add([.. group.FollowingTypes]);

    protected override void Unblock(BossGroup group) => _disabled.Remove(group.NpcTypes);

    // The life, damage and speed of Brutal World, decided when an enemy appears. An AI from an add-on wants them as they are today.
    void ScaleStats(Action<object, NPC> original, object self, NPC npc)
    {
        if (!IsBlocked(npc.type) || IsReplaced(npc.type))
            original(self, npc);
    }

    // The new moves of Brutal World. Also decided when an enemy appears, and nothing without the mode.
    void UnlessBlocked(Action<object, NPC> original, object self, NPC npc)
    {
        if (!IsBlocked(npc.type))
            original(self, npc);
    }

    // Looks for a Skeletron Prime in the middle of one of its own attacks. It reads the state from ai[2], which counts time
    // for every other AI, and then throws because the boss has no AI of its mod.
    object FindExecutionHead(FindHead original, out NPC head)
    {
        if (!IsBlocked(NPCID.SkeletronPrime))
            return original(out head);
        head = null;
        return null;
    }

    // The sky and the music message for the mechanical bosses, which belong to the mod's own fights, and to what replaces them.
    void StartMachineEffect(Action original)
    {
        bool blocked = false;
        foreach (var npc in Main.ActiveNPCs)
        {
            if (npc.type is not (NPCID.SkeletronPrime or NPCID.TheDestroyer or NPCID.Retinazer or NPCID.Spazmatism))
                continue;
            blocked = IsBlocked(npc.type) && !IsReplaced(npc.type);
            if (!blocked)
                break;
        }
        if (blocked)
            _members.SetMachineEffect(false);
        else
            original();
    }
}
