using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using GuardTests;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossChoiceTests;

/// <summary>
/// Runs the adapters on the installed mods. The mods are only loaded, not started, so the tests set the few things that the
/// hooked methods read. Then they call the real methods, with and without the hooks.
/// </summary>
static class InstalledModTests
{
    public const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    const string Prime = "CalamityOverhaul.Content.NPCs.BrutalNPCs.BrutalSkeletronPrime.";

    static readonly int[] MechTypes = [NPCID.SkeletronPrime, NPCID.TheDestroyer, NPCID.Retinazer, NPCID.Spazmatism];

    public static Assembly CodeOf(string mod) => InstalledMods.Find(mod)?.Code ?? throw new NotInstalledException(mod);

    public static object Read(Assembly code, string type, string field) => code.GetType(type, true).GetField(field, Any).GetValue(null);

    public static void Write(Assembly code, string type, string field, object value) => code.GetType(type, true).GetField(field, Any).SetValue(null, value);

    internal static void ClearNpcs()
    {
        for (int i = 0; i < Main.npc.Length; i++)
            Main.npc[i] = new NPC { whoAmI = i };
    }

    public static NPC Npc(int type) => new() { type = type, lifeMax = 1000, damage = 100, active = true };

    public static object New(Assembly code, string type) => RuntimeHelpers.GetUninitializedObject(code.GetType(type, true));

    public static int HooksOn(MethodInfo method) => DetourManager.GetDetourInfo(method).Detours.Count();

    // The game tells the player which mod a hook belongs to by the assembly of its method.
    public static void CheckHook(MethodInfo method)
    {
        var hook = DetourManager.GetDetourInfo(method).Detours.Single();
        Check.Equal(typeof(ModAdapter).Assembly, hook.Entry.DeclaringType.Assembly, "whose hook it is on " + method.Name);
    }

    // As the game goes through the players of the mods, and as short.
    static void HitAll(ModPlayer[] players, NPC npc, Player.HurtInfo hit)
    {
        foreach (var player in players)
            player.OnHitByNPC(npc, hit);
    }

    /// <summary>
    /// The method is short, and a player is hit many times in one world before the choice changes in the next. The runtime can
    /// build such a method into a caller that runs often, and then no hook is reached. It does not do so with classes of mods,
    /// which can be unloaded. This test comes before all others with hooks: a hook also keeps the method out of its callers.
    /// The title cards are as short. Infernum itself asks them here, whether one covers the screen.
    /// </summary>
    public static void Infernum_leaves_the_debuffs_of_a_blocked_Wyrm()
    {
        var code = CodeOf("InfernumMode");
        FillInfernum(code);
        var adapter = new InfernumAdapter(code, CodeOf("Luminance"), CodeOf("CalamityMod"));
        const string Players = "InfernumMode.Core.GlobalInstances.Players.InfernumPlayer";
        var self = (ModPlayer)New(code, Players);
        var field = self.GetType().GetFields(Any).Single(found => found.Name == "OnHitByNPCEvent");
        var handler = field.FieldType.GetMethod("Invoke").GetParameters().Select(parameter => Expression.Parameter(parameter.ParameterType)).ToArray();
        int calls = 0;
        Action count = () => calls++;
        object before = field.GetValue(null);
        field.SetValue(null, Expression.Lambda(field.FieldType, Expression.Invoke(Expression.Constant(count)), handler).Compile());
        ModPlayer[] players = [self];
        BossGroup wyrm = new("PrimordialWyrm", [NPCID.Bunny], [], []), calamitas = new("SupremeCalamitas", [NPCID.Worm], [], []);
        const string Cards = "InfernumMode.Content.BossIntroScreens.";
        var manager = code.GetType(Cards + "IntroScreenManager", true);
        var covers = manager.GetProperty("ScreenIsObstructed", Any).GetMethod.CreateDelegate<Func<bool>>();
        var cards = manager.GetFields(Any).Single(found => found.FieldType.IsGenericType && found.FieldType.GetGenericArguments()[0].Name == "BaseIntroScreen");
        object cardsBefore = cards.GetValue(null);
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(cards.FieldType.GetGenericArguments()));
        list.Add(New(code, Cards + "InfernumScreens.SCalIntroScreen"));
        cards.SetValue(null, list);
        var config = typeof(ContentInstance<>).MakeGenericType(code.GetType("InfernumMode.Core.InfernumConfig", true)).GetProperty("Instance");
        object configBefore = config.GetValue(null), allowed = New(code, "InfernumMode.Core.InfernumConfig");
        allowed.GetType().GetProperty("BossIntroductionAnimationsAreAllowed").SetValue(allowed, true);
        config.SetValue(null, allowed);
        // Types of a mod that has not started are 0.
        ClearNpcs();
        Main.npc[0].active = true;
        Write(code, "InfernumMode.Core.GlobalInstances.Systems.WorldSaveSystem", "infernumModeEnabled", true);
        int Hits(int type)
        {
            calls = 0;
            HitAll(players, Npc(type), default);
            return calls;
        }
        try
        {
            for (int round = 0; round < 8; round++)
            {
                for (int i = 0; i < 3000; i++)
                {
                    HitAll(players, null, default);
                    covers();
                }
                Thread.Sleep(150);
            }
            Check.Equal("1 True", $"{Hits(NPCID.Bunny)} {covers()}", "on Auto");
            Check.True(adapter.SetBlocked(wyrm, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            Check.Equal("0 1 True", $"{Hits(NPCID.Bunny)} {Hits(NPCID.Bird)} {covers()}", "the blocked one and another");
            adapter.SetBlocked(calamitas, true);
            Check.True(!covers(), "the card of Supreme Calamitas is gone");
            adapter.SetBlocked(calamitas, false);
            adapter.SetBlocked(Bosses.Eye, true);
            adapter.SetBlocked(wyrm, false);
            Check.Equal("1 True", $"{Hits(NPCID.Bunny)} {covers()}", "given back");
        }
        finally
        {
            field.SetValue(null, before);
            cards.SetValue(null, cardsBefore);
            config.SetValue(null, configBefore);
            Write(code, "InfernumMode.Core.GlobalInstances.Systems.WorldSaveSystem", "infernumModeEnabled", false);
            ClearNpcs();
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
        }
        Check.Equal(0, HooksOn(self.GetType().GetMethod("OnHitByNPC", Any)), "hooks left");
    }

    public static void All_members_are_found()
    {
        var calamity = CodeOf("CalamityMod");
        var infernum = CodeOf("InfernumMode");
        var luminance = CodeOf("Luminance");
        var overhaul = CodeOf("CalamityOverhaul");
        var ofCalamity = CalamityMembers.Find(calamity, out string missing);
        Check.Equal(null, missing ?? ofCalamity.MissingExtras ?? ofCalamity.MissingForWorms ?? ofCalamity.MissingForGolem ?? ofCalamity.MissingForCultist, "Calamity");
        var ofInfernum = InfernumMembers.Find(infernum, luminance, calamity, overhaul, out missing);
        Check.Equal(null, missing ?? ofInfernum.MissingExtras ?? ofInfernum.MissingForGolem ?? ofInfernum.MissingForCeaselessVoid ?? ofInfernum.MissingForStormWeaver ?? ofInfernum.MissingForSignus
            ?? ofInfernum.MissingForProvidence ?? ofInfernum.MissingForMoonLord ?? ofInfernum.MissingForExoMechs ?? ofInfernum.MissingInOverhaul, "Infernum");
        var ofOverhaul = OverhaulMembers.Find(overhaul, out missing);
        Check.Equal(null, missing ?? ofOverhaul.MissingExtras ?? ofOverhaul.MissingEclipse ?? ofOverhaul.MissingForPrime ?? ofOverhaul.BindMobs.Select(mobs => mobs.Missing).FirstOrDefault(text => text != null), "Overhaul");
        var life = LifeMembers.Find(calamity, out missing);
        Check.Equal(null, missing ?? life.MissingForCeaselessVoid, "for the life of bosses");
        foreach (string mod in new[] { "CalamityMod", "InfernumMode", "Luminance", "CalamityOverhaul" })
            Console.WriteLine($"      {mod} {InstalledMods.Find(mod).Version}");
    }

    public static void A_wrong_assembly_is_a_problem_and_not_a_crash()
    {
        var wrong = typeof(InstalledModTests).Assembly;
        Check.Equal(null, CalamityMembers.Find(wrong, out string missing), "Calamity");
        Check.True(missing.Contains("CalamityMod.World.CalamityWorld"), missing);
        Check.Equal(null, LifeMembers.Find(wrong, out missing), "life");
        Check.True(missing.Contains("CalamityServerConfig") && missing.Contains("CalamityNPCSets"), missing);
        Check.Equal(null, InfernumMembers.Find(wrong, wrong, wrong, wrong, out missing), "Infernum");
        Check.True(missing.Contains("BehaviorOverride") && missing.Contains("InternalBalancingManager"), missing);
        Check.Equal(null, InfernumMembers.Find(wrong, null, wrong, null, out missing), "Infernum alone");
        Check.Equal("Luminance", missing, "its library");
        Check.Equal(null, OverhaulMembers.Find(wrong, out missing), "Overhaul");
        Check.True(missing.Contains("GameModeSystem") && !missing.Contains("MachineEffect"), missing);

        foreach (var adapter in new ModAdapter[] { new CalamityAdapter(wrong), new InfernumAdapter(wrong, null, null), new OverhaulAdapter(wrong) })
        {
            Check.True(adapter.Facts is { Present: true, Problem: not null, ModeActive: false }, adapter.Owner + " reports it");
            Check.True(!adapter.SetBlocked(Bosses.Eye, true), adapter.Owner + " refuses");
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
        }
    }

    public static void A_member_of_another_kind_counts_as_missing()
    {
        var find = new MemberFinder(typeof(Kinds).Assembly);
        var kinds = find.Type(typeof(Kinds).FullName);
        find.StaticField<bool>(kinds, nameof(Kinds.Flag))();
        find.StaticProperty<int>(kinds, nameof(Kinds.Number))();
        find.Method(kinds, nameof(Kinds.Run), true, typeof(void), typeof(int));
        Check.Equal(null, find.Missing, "right ones");

        Check.Equal(null, find.StaticField<bool>(kinds, nameof(Kinds.Number)), "a property is no field");
        Check.Equal(null, find.StaticField<HashSet<int>>(kinds, nameof(Kinds.Flag)), "another type");
        Check.Equal(null, find.StaticProperty<int>(kinds, nameof(Kinds.Own)), "not static");
        Check.Equal(null, find.Method(kinds, nameof(Kinds.Run), false, typeof(void), typeof(int)), "static");
        Check.Equal(null, find.Method(kinds, nameof(Kinds.Run), true, typeof(void), typeof(long)), "other parameters");
        Check.Equal(null, find.Method(kinds, nameof(Kinds.Run), true, typeof(int), typeof(int)), "another result");
        Check.Equal(6, find.Missing.Split(", ").Length, find.Missing);
    }

    public static void A_method_that_no_longer_asks_for_the_mode_counts_as_missing()
    {
        var kinds = typeof(Kinds);
        var flag = kinds.GetField(nameof(Kinds.Flag));
        var find = new MemberFinder(kinds.Assembly);
        Check.True(find.MethodThatReads(flag, kinds, nameof(Kinds.Asks), false, typeof(bool), typeof(int)) != null && find.Missing == null, "it asks: " + find.Missing);
        Check.True(find.MethodThatReads(flag, kinds, nameof(Kinds.AsksToo), true, typeof(bool), typeof(int)) != null && find.Missing == null, "a static one: " + find.Missing);
        Check.Equal(null, find.MethodThatReads(flag, kinds, nameof(Kinds.AsksNothing), false, typeof(bool), typeof(int)), "it does not");
        Check.True(find.Missing.EndsWith("Kinds.AsksNothing (Flag)"), find.Missing);

        var getter = kinds.GetProperty(nameof(Kinds.Number)).GetMethod;
        find = new MemberFinder(kinds.Assembly);
        MethodInfo Asking(string name) => find.ThatReads(getter, kinds.GetMethod(name));
        Check.True(Asking(nameof(Kinds.AsksProperty)) != null && find.Missing == null, "it asks a property: " + find.Missing);
        Check.True(find.ThatReads(null, getter) == null && find.ThatReads(getter, null) == null && find.Missing == null, "what is missing is only said once");
        Check.Equal(null, Asking(nameof(Kinds.Asks)), "it asks for something else");
        Check.True(find.Missing.EndsWith("Kinds.Asks (get_Number)"), find.Missing);
    }

    public static void A_detour_is_found_by_what_comes_after_the_original()
    {
        var find = new MemberFinder(typeof(Kinds).Assembly);
        Check.True(find.Detour(typeof(Kinds), nameof(Kinds.Detour), true, typeof(void), typeof(int)) != null, "the right one");
        Check.Equal(null, find.Detour(typeof(Kinds), nameof(Kinds.Detour), true, typeof(void), typeof(long)), "another parameter");
        Check.Equal(null, find.Detour(typeof(Kinds), nameof(Kinds.Detour), true, typeof(void)), "one parameter too many");
        Check.Equal(null, find.Detour(typeof(Kinds), nameof(Kinds.Detour), false, typeof(void), typeof(int)), "not static");
        Check.Equal(3, find.Missing.Split(", ").Length, find.Missing);
    }

    sealed class Kinds
    {
        public static bool Flag = true;
        public static int Number => 1;
        public int Own => 1;
        public static void Run(int number) => Number.ToString();
        public bool Asks(int number) => Flag && number > Own;
        public static bool AsksToo(int number) => Flag && number > 1;
        public static bool AsksProperty(int number) => number > Number;
        public bool AsksNothing(int number) => number > Own;
        public static void Detour(Action original, object self, int number) => Run(number);
    }

    public static void A_mod_that_is_not_there_needs_nothing()
    {
        foreach (var adapter in new ModAdapter[] { new CalamityAdapter(null), new InfernumAdapter(null, null, null), new OverhaulAdapter(null) })
        {
            Check.Equal(default, adapter.Facts, adapter.Owner + " facts");
            Check.True(adapter.SetBlocked(Bosses.Eye, true), adapter.Owner + " has nothing to block");
        }
    }

    public static void Calamity_leaves_blocked_bosses_alone()
    {
        const string Overrides = "CalamityMod.NPCs.CalamityVanillaAIOverrideNPC";
        var code = CodeOf("CalamityMod");
        var adapter = new CalamityAdapter(code);
        Check.Equal(null, adapter.Problem, "problem");

        Check.True(!adapter.Facts.ModeActive, "mode off");
        Write(code, "CalamityMod.Events.BossRushEvent", "BossRushActive", true);
        Check.True(adapter.Facts.ModeActive, "on in the Boss Rush");
        Write(code, "CalamityMod.Events.BossRushEvent", "BossRushActive", false);
        Write(code, "CalamityMod.World.CalamityWorld", "revenge", true);
        Check.True(adapter.Facts.ModeActive, "on in Revengeance");

        var stats = code.GetType("CalamityMod.NPCs.CalamityGlobalNPC", true).GetMethod("RevDeathStatChanges", Any);
        object global = New(code, "CalamityMod.NPCs.CalamityGlobalNPC");
        int Life(int type)
        {
            var npc = Npc(type);
            stats.Invoke(global, [npc, null]);
            return npc.lifeMax;
        }
        int eye = Life(NPCID.EyeofCthulhu), prime = Life(NPCID.SkeletronPrime);
        Check.True(eye != 1000 && prime != 1000, "Calamity changes the life of both");

        // Another mod's handler, to see that both fit into the event.
        var context = code.GetType("CalamityMod.NPCs.VanillaNPCAIOverrides.VanillaAIOverrideContext", true);
        var modify = code.GetType(Overrides, true).GetEvent("ModifyAIOverride", Any);
        var seen = new List<object>();
        var other = Delegate.CreateDelegate(modify.EventHandlerType, seen, typeof(List<object>).GetMethod("Add"));
        modify.AddMethod.Invoke(null, [other]);
        bool KeepsAI(int type) => KeepsCalamitysAI(code, type);
        // Calamity leaves out what it does to these enemies in every world. A choice must not do that.
        var blacklist = (HashSet<int>)code.GetType(Overrides, true).GetProperty("GlobalChangeBlacklist", Any).GetValue(null);
        Check.Equal(0, blacklist.Count, "nobody on Calamity's list");
        int hooks = HooksOn(stats);

        Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
        CheckHook(stats);
        Check.Equal(1000, Life(NPCID.EyeofCthulhu), "life of the blocked boss");
        Check.Equal(prime, Life(NPCID.SkeletronPrime), "life of the other boss");
        Check.True(!KeepsAI(NPCID.EyeofCthulhu) && !KeepsAI(NPCID.ServantofCthulhu), "no AI for the blocked boss");
        Check.True(KeepsAI(NPCID.SkeletronPrime) && seen.Count == 3, "AI for the other boss, and the other handler still runs");
        Check.Equal(0, blacklist.Count, "still nobody on Calamity's list");

        int brain = Life(NPCID.BrainofCthulhu);
        Check.True(brain != 1000 && KeepsAI(NPCID.BrainofCthulhu) && KeepsAI(NPCID.Creeper), "the Brain is as Calamity wants it");
        Check.True(adapter.SetBlocked(Bosses.Of("BrainOfCthulhu"), true, isReplaced: true), "replaced: " + adapter.Problem);
        Check.True(!KeepsAI(NPCID.BrainofCthulhu) && !KeepsAI(NPCID.Creeper), "no AI for the Brain and its creepers");
        Check.Equal(brain, Life(NPCID.BrainofCthulhu), "but everything else of Calamity");

        adapter.RestoreAll();
        Check.Equal(eye, Life(NPCID.EyeofCthulhu), "life again");
        Check.True(KeepsAI(NPCID.EyeofCthulhu), "AI again");
        adapter.RemoveIdleHooks();
        Check.Equal(hooks, HooksOn(stats), "hooks left");
        Check.True(ReferenceEquals(seen, ((Delegate)Read(code, Overrides, "ModifyAIOverride")).GetInvocationList().Single().Target), "only the other handler left");

        modify.RemoveMethod.Invoke(null, [other]);
        Write(code, "CalamityMod.World.CalamityWorld", "revenge", false);
    }

    /// <summary>Asks the event that Calamity raises at each spawn.</summary>
    public static bool KeepsCalamitysAI(Assembly code, int type)
    {
        var context = code.GetType("CalamityMod.NPCs.VanillaNPCAIOverrides.VanillaAIOverrideContext", true);
        var toApply = context.GetProperty("OverrideToApply");
        object argument = RuntimeHelpers.GetUninitializedObject(context);
        context.GetProperty("NPCType").SetValue(argument, type);
        toApply.SetValue(argument, RuntimeHelpers.GetUninitializedObject(code.GetTypes().First(found => !found.IsAbstract && found.IsSubclassOf(toApply.PropertyType))));
        ((Delegate)Read(code, "CalamityMod.NPCs.CalamityVanillaAIOverrideNPC", "ModifyAIOverride"))?.DynamicInvoke(argument);
        return toApply.GetValue(argument) != null;
    }

    /// <summary>Infernum fills its lists while the game loads.</summary>
    public static Array[] FillInfernum(Assembly code) => new[] { "NPCBehaviorOverride", "ProjectileBehaviorOverride" }.Select(name =>
    {
        var field = code.GetType("InfernumMode.Core.OverridingSystem." + name, true).GetField("BehaviorOverrideSet", Any);
        var element = field.FieldType.GetElementType();
        var real = element.IsAbstract ? code.GetTypes().First(type => !type.IsAbstract && type.IsSubclassOf(element)) : element;
        var array = Array.CreateInstance(element, 1000);
        // As in Infernum: nothing for the servants.
        foreach (int type in new[] { 4, 127, 128, 129, 130, 131 })
            array.SetValue(RuntimeHelpers.GetUninitializedObject(real), type);
        field.SetValue(null, array);
        return array;
    }).ToArray();

    public static void Infernum_leaves_blocked_bosses_alone()
    {
        var code = CodeOf("InfernumMode");
        var library = CodeOf("Luminance");
        // As in the game, where we look first and Infernum fills its lists later.
        var adapter = new InfernumAdapter(code, library, CodeOf("CalamityMod"));
        Check.Equal(null, adapter.Problem, "problem");
        var npcs = FillInfernum(code)[0];
        object[] before = [.. npcs.Cast<object>()];

        var balanced = library.GetType("Luminance.Core.Balancing.InternalBalancingManager", true).GetMethod("GetBalancedHP", Any);
        var change = library.GetType("Luminance.Core.Balancing.NPCHPBalancingChange", true);
        var changes = Array.CreateInstance(change, 2);
        var constructor = change.GetConstructors(Any).Single(found => found.GetParameters().Length == 4);
        object priority = Enum.ToObject(constructor.GetParameters()[2].ParameterType, 1);
        changes.SetValue(constructor.Invoke([(int)NPCID.EyeofCthulhu, 5555, priority, null]), 0);
        changes.SetValue(constructor.Invoke([(int)NPCID.SkeletronPrime, 7777, priority, null]), 1);
        Write(library, "Luminance.Core.Balancing.InternalBalancingManager", "npcHPBalancingChanges", changes);
        int Life(int type) => (int)balanced.Invoke(null, [Npc(type)]);
        Check.Equal(5555, Life(NPCID.EyeofCthulhu), "life by Luminance");

        Check.True(adapter.SetBlocked(Bosses.Of("SkeletronPrime"), true) && adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
        CheckHook(balanced);
        Check.Equal(0, npcs.Cast<object>().Count(entry => entry != null), "AIs left");
        Check.Equal(1000, Life(NPCID.EyeofCthulhu), "its own life");
        adapter.SetBlocked(Bosses.Eye, false);
        Check.True(npcs.GetValue(4) == before[4] && npcs.GetValue(127) == null, "one is back");
        Check.Equal(5555, Life(NPCID.EyeofCthulhu), "life by Luminance again");
        Check.Equal(1000, Life(NPCID.SkeletronPrime), "still blocked");

        adapter.RestoreAll();
        adapter.RemoveIdleHooks();
        Check.True(npcs.Cast<object>().SequenceEqual(before), "the same AIs as before");

        // An NPC of a mod that has a higher number than the list has places.
        var eye = Bosses.Eye.WithServant(npcs.Length + 5);
        Check.True(adapter.SetBlocked(eye, true) && npcs.GetValue(4) == null, "beyond the end: " + adapter.Problem);
        adapter.RestoreAll();
        adapter.RemoveIdleHooks();
        Check.True(npcs.Cast<object>().SequenceEqual(before), "the same AIs again");
        Check.Equal(0, HooksOn(balanced), "hooks left");
        Write(library, "Luminance.Core.Balancing.InternalBalancingManager", "npcHPBalancingChanges", null);
    }

    public static void Overhaul_leaves_blocked_bosses_alone()
    {
        const string World = "CalamityOverhaul.Content.CWRWorld", Modes = "CalamityOverhaul.Content.GameModes.GameModeSystem";
        var code = CodeOf("CalamityOverhaul");
        var adapter = new OverhaulAdapter(code);
        Check.Equal(null, adapter.Problem, "problem");
        var brutal = code.GetType(Modes, true).GetProperty("BrutalActive", Any);
        Check.True(!adapter.Facts.ModeActive, "mode off");
        brutal.SetValue(null, true);
        Check.True(adapter.Facts.ModeActive, "mode on");

        var disabled = (HashSet<int>)Read(code, "CalamityOverhaul.Content.NPCs.BrutalNPCOverride", "DisabledReworkTypes");
        int before = disabled.Count;
        var stats = code.GetType("CalamityOverhaul.Content.GameModes.GameModeNPC", true).GetMethod("SetDefaults", Any);
        var findHead = code.GetType(Prime + "PrimeVicePerformancePlayer", true).GetMethod("FindExecutionHead", Any);
        var start = code.GetType(Prime + "MachineEffect", true).GetMethod("Start", Any);
        object global = New(code, "CalamityOverhaul.Content.GameModes.GameModeNPC");
        // The mod fills this while the game loads.
        ((HashSet<int>)Read(code, "CalamityOverhaul.Content.GameModes.GameModeNPCLoader", "BrutalOverriddenTypes")).UnionWith([4, 127]);
        (int Life, int Damage) Stats(int type)
        {
            var npc = Npc(type);
            stats.Invoke(global, [npc]);
            return (npc.lifeMax, npc.damage);
        }
        bool StartsEffect(params int[] types)
        {
            ClearNpcs();
            for (int i = 0; i < types.Length; i++)
                (Main.npc[i].type, Main.npc[i].active) = (types[i], true);
            Write(code, Prime + "MachineEffect", "IsActive", types.Length == 0);
            start.Invoke(null, null);
            return (bool)Read(code, Prime + "MachineEffect", "IsActive");
        }
        Write(code, World, "HasBoss", true);
        var (eye, prime) = (Stats(NPCID.EyeofCthulhu), Stats(NPCID.SkeletronPrime));
        Check.True(prime.Life != 1000 && eye.Life != 1000, "Brutal World changes both");
        foreach (int type in MechTypes)
            Check.True(StartsEffect(type), $"effect for {type}");

        Check.True(adapter.SetBlocked(Bosses.Of("SkeletronPrime"), true), "blocked: " + adapter.Problem);
        foreach (var method in new[] { stats, findHead, start })
            CheckHook(method);
        Check.Equal(before + 5, disabled.Count, "disabled types");
        Check.Equal((1000, 100), Stats(NPCID.SkeletronPrime), "stats of the blocked boss");
        Check.Equal(eye, Stats(NPCID.EyeofCthulhu), "stats of the other boss");
        Check.True(!StartsEffect(NPCID.SkeletronPrime), "no effect for the blocked boss alone");
        Check.True(StartsEffect(NPCID.SkeletronPrime, NPCID.TheDestroyer) && StartsEffect(NPCID.Retinazer), "effect for the other mechs");
        Check.True(!StartsEffect(), "without a mech the original decides");

        // A Skeletron Prime without the mod's AI, whose timer happens to be the number of the mod's grab attack.
        ClearNpcs();
        Main.npc[0] = Npc(NPCID.SkeletronPrime);
        Main.npc[0].ai[2] = 18;
        object[] arguments = [Main.npc[0]];
        Check.True(findHead.Invoke(null, arguments) == null && arguments[0] == null, "no head");

        // Replaced by the AI of an add-on: only the mod's own one stays away.
        int[] parts = [NPCID.SkeletronPrime, NPCID.PrimeCannon, NPCID.PrimeSaw, NPCID.PrimeVice, NPCID.PrimeLaser];
        Check.True(adapter.SetBlocked(Bosses.Of("SkeletronPrime"), true, isReplaced: true), "replaced: " + adapter.Problem);
        Check.True(disabled.Count == before + 5 && parts.All(disabled.Contains), "the head and all four arms have no AI of the mod");
        Check.Equal(prime, Stats(NPCID.SkeletronPrime), "stats of the replaced boss");
        Check.True(StartsEffect(NPCID.SkeletronPrime), "effect for the replaced boss");
        ClearNpcs();
        Main.npc[0] = Npc(NPCID.SkeletronPrime);
        Main.npc[0].ai[2] = 18;
        Check.Equal(null, findHead.Invoke(null, arguments), "no head for the new moves of the mod");
        adapter.SetBlocked(Bosses.Of("SkeletronPrime"), false);
        Check.True(disabled.Count == before && Stats(NPCID.SkeletronPrime) == prime, "given back");
        adapter.SetBlocked(Bosses.Of("SkeletronPrime"), true);
        Check.Equal((1000, 100), Stats(NPCID.SkeletronPrime), "blocked again");

        // A helper gets the multiplier for ordinary enemies. Another enemy stands in for it, because Infernum has not started.
        const int Helper = NPCID.EaterofSouls;
        var scaled = Stats(Helper);
        Check.True(scaled.Life > 1000 && scaled.Damage > 100, "Brutal World changes the helper");
        var withHelper = Bosses.Eye.WithServant(Helper);
        Check.True(adapter.SetBlocked(withHelper, true), "blocked with helper: " + adapter.Problem);
        Check.Equal((1000, 100), Stats(Helper), "stats of the helper");
        adapter.SetBlocked(withHelper, false);
        Check.Equal(scaled, Stats(Helper), "stats of the helper again");

        adapter.RestoreAll();
        Check.Throws(() => findHead.Invoke(null, [null]), "the reason for this hook");

        Check.Equal(before, disabled.Count, "disabled types as before");
        Check.True(Stats(NPCID.SkeletronPrime).Life != 1000, "stats again");
        adapter.RemoveIdleHooks();
        foreach (var method in new[] { stats, findHead, start })
            Check.Equal(0, HooksOn(method), "hooks left on " + method.Name);
        ClearNpcs();
        brutal.SetValue(null, false);
        Write(code, World, "HasBoss", false);
    }

    public static void A_hook_that_does_not_fit_is_refused()
    {
        // So the tests above also show that the hooks fit.
        var stats = CodeOf("CalamityOverhaul").GetType("CalamityOverhaul.Content.GameModes.GameModeNPC", true).GetMethod("SetDefaults", Any);
        Check.Throws(() => new Hook(stats, (Action<Action<object, NPC, Mod>, object, NPC, Mod>)((original, self, npc, mod) => original(self, npc, mod))).Dispose(), "wrong hook");
    }
}
