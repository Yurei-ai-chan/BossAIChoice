using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BossAIChoice;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using Newtonsoft.Json;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.Config.UI;
using Terraria.ModLoader.Core;

namespace BossChoiceTests;

/// <summary>AIs from add-ons. What happens without any of them is in <see cref="UnchangedTests"/>.</summary>
static class AddedTests
{
    sealed class Addon : Mod;

    /// <summary>As an add-on writes it, but with everything as an argument.</summary>
    internal sealed class TestAI(string name, string boss, AiOwner basis = AiOwner.Overhaul, string[] helpers = null, Func<string> problem = null) : AddedAI
    {
        public override string Name => name;

        public override string Boss => boss;

        public override AiOwner Basis => basis;

        public override IReadOnlyList<string> Helpers => helpers ?? base.Helpers;

        public override string FindProblem() => problem == null ? base.FindProblem() : problem();
    }

    static readonly string[] Mechs = ["SkeletronPrime", "Twins", "Destroyer"];

    /// <summary>Gives it a mod with this name, as the game does when it loads the mod.</summary>
    internal static T From<T>(this T ai, string mod = "OldFights") where T : AddedAI
    {
        var file = RuntimeHelpers.GetUninitializedObject(typeof(TmodFile));
        typeof(TmodFile).GetProperty("Name").SetValue(file, mod);
        var addon = new Addon();
        typeof(Mod).GetProperty("File", InstalledModTests.Any).SetValue(addon, file);
        typeof(Mod).GetProperty("DisplayName").SetValue(addon, "Old Fights");
        typeof(ModType).GetProperty("Mod").SetValue(ai, addon);
        return ai;
    }

    static TestAI OldPrime(AiOwner basis = AiOwner.Overhaul, string[] helpers = null, Func<string> problem = null) => new TestAI("OldPrime", "SkeletronPrime", basis, helpers, problem).From();

    /// <summary>A system in a world, which is over when the test is.</summary>
    static void InWorld(Action<SystemTests.World> test, params AddedAI[] added) => Run(new SystemTests.World(added: added), test);

    static void Run(SystemTests.World world, Action<SystemTests.World> test)
    {
        try
        {
            test(world);
        }
        finally
        {
            Main.netMode = NetmodeID.SinglePlayer;
            InstalledModTests.ClearNpcs();
            world.System.Unload();
        }
    }

    static GroupState State(SystemTests.World world, string key) => world.System.Groups.Single(state => state.Group.Key == key);

    static string Applied(SystemTests.World world, params string[] keys) => string.Join(" ", keys.Select(key => world.Mod.Call("Applied", key)));

    static void Kill(params int[] types)
    {
        foreach (var npc in Main.npc.Where(npc => types.Contains(npc.type)))
            npc.active = false;
    }

    // ---- What add-ons register

    public static void What_cannot_work_is_never_offered() => InWorld(world =>
        Check.Equal("A/Good Z/Good a/Good", string.Join(" ", world.System.Added.Select(ai => ai.Id)), "sorted by the id, whatever the language"),
        new TestAI("Good", "Yharon", AiOwner.Calamity).From("a"),
        new TestAI("Good", "KingSlime", helpers: ["QueenSlime"]).From("Z"),
        new TestAI("Good", "KingSlime", AiOwner.Vanilla).From("A"),
        new TestAI("NoBoss", "Nobody").From(),
        new TestAI("NullBoss", null).From(),
        new TestAI("NoHelper", "KingSlime", helpers: ["Nobody"]).From(),
        new TestAI("Mechdusa", "Mechdusa").From(),
        new TestAI("CallsMechdusa", "KingSlime", helpers: ["Mechdusa"]).From(),
        new TestAI("NoBasis", "Yharon", AiOwner.Overhaul).From(),
        new TestAI("NoBasisForHelper", "KingSlime", AiOwner.Vanilla, ["Yharon"]).From(),
        new TestAI("OnAuto", "KingSlime", AiOwner.Auto).From(),
        new TestAI("OnInfernum", "KingSlime", AiOwner.Infernum).From(),
        new TestAI("Itself", "KingSlime", helpers: ["Twins", "KingSlime"]).From());

    public static void The_number_is_the_place_on_the_list() => InWorld(world =>
    {
        Check.Equal("0 1", string.Join(" ", world.System.Added.Select(ai => ai.Number)), "numbers");
        world.System.Unload();
        Check.Equal(0, world.System.Added.Length, "after unloading");
    }, new TestAI("B", "KingSlime").From(), new TestAI("A", "KingSlime").From());

    // ---- The decision

    static readonly ModFacts Off = new(true, null, false), Gone = new(false, null, false);

    static readonly WorldFacts AllOff = new(false, Off, Off, Off);

    static void Expect(string expected, AddedAI ai, WorldFacts world, string boss = "SkeletronPrime")
    {
        var decision = ChoicePolicy.Decide(Bosses.Resolved(boss), ai, world);
        Check.Equal(expected, $"{decision.Owner} {decision.Reason} {decision.Problem}".TrimEnd(), $"{ai.Basis} for {boss} in {world}");
        Check.Equal(decision.Owner == AiOwner.Auto ? null : ai, decision.Added, "the AI itself");
    }

    public static void It_needs_its_mods_but_no_mode()
    {
        foreach (var basis in new[] { AiOwner.Vanilla, AiOwner.Calamity, AiOwner.Overhaul })
            Expect($"{basis} None", OldPrime(basis), AllOff);
        Expect("Auto ModMissing", OldPrime(), AllOff with { Overhaul = Gone });
        Expect("Auto ModMissing", OldPrime(AiOwner.Calamity), AllOff with { Calamity = Gone });
        Expect("Overhaul None", OldPrime(), AllOff with { Infernum = Gone, Calamity = Gone });
        Expect("Vanilla None", OldPrime(AiOwner.Vanilla), AllOff with { Infernum = Gone, Calamity = Gone, Overhaul = Gone });
        Expect("Auto ModMissing", new TestAI("Old", "Yharon", AiOwner.Calamity).From(), AllOff with { Calamity = Gone }, "Yharon");
    }

    public static void Every_mod_that_has_to_let_go_must_be_able_to()
    {
        ModFacts broken = new(true, "gone", true), brokenForPrime = new(true, null, true, new Dictionary<string, string> { ["SkeletronPrime"] = "arms" });
        Expect("Auto CannotControl gone", OldPrime(), AllOff with { Overhaul = broken });
        Expect("Auto CannotControl gone", OldPrime(), AllOff with { Infernum = broken });
        Expect("Overhaul None", OldPrime(), AllOff with { Calamity = broken });
        Expect("Auto CannotControl arms", OldPrime(), AllOff with { Infernum = brokenForPrime });
        // The own choice Overhaul does not need this, because then the mod keeps the boss.
        Expect("Auto CannotControl arms", OldPrime(), AllOff with { Overhaul = brokenForPrime });
        Check.Equal(new Decision(AiOwner.Overhaul), ChoicePolicy.Decide(Bosses.Resolved("SkeletronPrime"), AiOwner.Overhaul, AllOff with { Overhaul = brokenForPrime }), "Overhaul itself");
        Expect("Overhaul None", OldPrime(), AllOff with { Overhaul = brokenForPrime }, "Twins");
    }

    public static void What_the_addon_misses_is_asked_once_and_never_throws()
    {
        int asked = 0;
        var ai = OldPrime(problem: () => "no textures " + ++asked);
        for (int i = 0; i < 3; i++)
            Expect("Auto AddonProblem no textures 1", ai, AllOff);
        Expect("Auto AddonProblem OldFights/OldPrime: InvalidOperationException: oops", OldPrime(problem: () => throw new InvalidOperationException("oops")), AllOff);
    }

    public static void Mechdusa_and_gaps_count_as_always()
    {
        var zenith = AllOff with { MechdusaPossible = true, MechdusaIsHere = true };
        foreach (string part in Mechs)
            Expect("Auto PartOfMechdusa", OldPrime(), zenith, part);
        Expect("Overhaul None", OldPrime(), zenith, "KingSlime");

        var withGap = Bosses.Of("Plantera").Resolve(Bosses.Both(Bosses.Calamity(without: Bosses.Of("Plantera").CalamityHelpers), Bosses.Infernum()));
        Check.True(withGap.Gaps.Length > 0, "a helper of Calamity is gone");
        Check.Equal(ChoiceReason.CannotControl, ChoicePolicy.Decide(withGap, new TestAI("Old", "Plantera", AiOwner.Calamity).From(), AllOff).Reason, "with Calamity as its basis");
        Check.Equal(ChoiceReason.None, ChoicePolicy.Decide(withGap, new TestAI("Old", "Plantera").From(), AllOff).Reason, "with another one");
    }

    // ---- The settings

    static readonly JsonSerializerSettings Rules = (JsonSerializerSettings)typeof(ConfigManager).GetField("serializerSettings", InstalledModTests.Any).GetValue(null),
        OnTheWay = (JsonSerializerSettings)typeof(ConfigManager).GetField("serializerSettingsCompact", InstalledModTests.Any).GetValue(null);

    static ChoiceConfig Load(string file, ChoiceConfig into = null, JsonSerializerSettings rules = null)
    {
        into ??= new ChoiceConfig();
        JsonConvert.PopulateObject(file, into, rules ?? Rules);
        return into;
    }

    static string Save(ChoiceConfig config, JsonSerializerSettings rules = null) => JsonConvert.SerializeObject(config, rules ?? Rules).ReplaceLineEndings("\n");

    public static void An_id_that_nobody_knows_stays_in_the_file()
    {
        string file = """
            {
              "SkeletronPrime": "Vanilla",
              "FromAddons": {
                "SkeletronPrime": "OldFights/OldPrime",
                "KingSlime": "Gone/Slime"
              }
            }
            """.ReplaceLineEndings("\n");
        void With(string expected, ChoiceReason reason, params AddedAI[] added) => InWorld(world =>
        {
            Load(file, world.Config);
            string saved = Save(world.Config);
            Check.True(saved.Contains("\"SkeletronPrime\": \"OldFights/OldPrime\"") && saved.Contains("\"KingSlime\": \"Gone/Slime\"") && saved.Contains("\"SkeletronPrime\": \"Vanilla\""), saved);
            Check.Equal(saved, Save(Load(saved)), "read and saved again");
            world.Tick();
            Check.Equal(expected, Applied(world, "SkeletronPrime", "KingSlime"), "what counts");
            Check.Equal(reason, State(world, "SkeletronPrime").Wanted.Reason, "reason");
            Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.AddonMissing, "Gone/Slime"), State(world, "KingSlime").Wanted, "the other one");
        }, added);
        With("Vanilla Auto", ChoiceReason.AddonMissing);
        With("OldFights/OldPrime Auto", ChoiceReason.None, OldPrime());
        // The id is known, but it is for another boss.
        With("Vanilla Auto", ChoiceReason.AddonMissing, new TestAI("OldPrime", "Twins").From());
    }

    public static void What_is_wrong_in_the_file_is_left_out_and_no_error()
    {
        foreach (string wrong in new[] { "3", "null", "\"SkeletronPrime\"", "[\"SkeletronPrime\"]", "{}", "{ \"SkeletronPrime\": 3 }", "{ \"SkeletronPrime\": null, \"KingSlime\": { \"a\": [1] }, \"Nobody\": \"Mod/Name\" }" })
        {
            var config = Load($$"""{ "FromAddons": {{wrong}}, "KingSlime": "Vanilla" }""");
            Check.Equal("{\n  \"KingSlime\": \"Vanilla\"\n}", Save(config), wrong);
            config = Load($$"""{ "FromAddons": {{wrong}} }""");
            Check.True(config.IsAllAuto, wrong + " is nothing");
        }
        Check.Equal("Mod/Name", Load("""{ "FromAddons": { "Goozma": "a/b", "KingSlime": "Mod/Name", "Twins": 4 } }""").AddedFor("KingSlime"), "the rest of it");
    }

    public static void Copies_of_the_settings_do_not_share_a_choice()
    {
        var config = new ChoiceConfig();
        config.SetAdded("KingSlime", "a/b");
        string before = Save(config);
        var copy = (ChoiceConfig)config.Clone();
        copy.SetAdded("Twins", "c/d");
        copy.SetAdded("KingSlime", null);
        Check.Equal((before, null, "c/d"), (Save(config), copy.AddedFor("KingSlime"), copy.AddedFor("Twins")), "a copy that was changed");

        // As ConfigManager.Reset does it, and as the page goes back to what is saved.
        Load("{}", copy);
        Check.Equal("{}", Save(copy), "reset");
        Check.Equal(before, Save(Load(before, copy)), "taken back");
        // As a server gets it, whose copy has something else.
        var server = new ChoiceConfig { KingSlime = BossChoice.Vanilla };
        server.SetAdded("Destroyer", "e/f");
        Check.Equal(before, Save(Load(Save(config, OnTheWay), server, OnTheWay)), "on a server");
        Check.Equal("{}", Save(Load(Save(new ChoiceConfig(), OnTheWay), server, OnTheWay)), "nothing any more");
    }

    public static void Every_tick_knows_about_it()
    {
        var config = new ChoiceConfig();
        config.SetAdded("KingSlime", "a/b");
        Check.True(!config.IsAllAuto, "one is chosen");
        config.SetAdded("KingSlime", null);
        Check.True(config.IsAllAuto, "none any more");
    }

    // ---- The row on the page

    static ChoiceRow Row(ChoiceConfig config, string boss, params AddedAI[] added) =>
        new(config, new PropertyFieldWrapper(typeof(ChoiceConfig).GetField(boss)), added, (key, args) => string.Format(TextTests.English[key], args));

    static string Labels(ChoiceRow row) => string.Join(" | ", Enumerable.Range(0, row.Count).Select(row.Label));

    static string Labels(Type options) => string.Join(" | ", Enum.GetNames(options).Select(option => TextTests.English[$"Configs.{options.Name}.{option}.Label"]));

    public static void Without_an_addon_a_row_has_the_options_of_its_field()
    {
        foreach (string boss in ChoiceConfig.Keys)
        {
            var config = new ChoiceConfig();
            var field = typeof(ChoiceConfig).GetField(boss);
            var row = Row(config, boss, new TestAI("Other", boss == "KingSlime" ? "Twins" : "KingSlime").From());
            Check.Equal(Labels(field.FieldType), Labels(row), boss);
            foreach (object option in Enum.GetValues(field.FieldType))
            {
                row.Choose((int)option);
                Check.Equal((option, (int)option, null), (field.GetValue(config), row.Current, row.Missing), $"{boss} {option}");
                Check.Equal(TextTests.English[$"Configs.{field.FieldType.Name}.{option}.Tooltip"], row.Tooltip((int)option), "tooltip");
            }
            Check.True(!Save(config).Contains("FromAddons"), "nothing of it in the file");
            field.SetValue(config, Enum.ToObject(field.FieldType, 99));
            Check.Equal(-1, row.Current, "a number that is no option");
        }
    }

    public static void What_addons_bring_comes_behind_the_options_of_the_field()
    {
        var config = new ChoiceConfig { SkeletronPrime = BossChoice.Vanilla };
        int own = Enum.GetValues<BossChoice>().Length;
        var row = Row(config, "SkeletronPrime", new TestAI("Slime", "KingSlime").From(), OldPrime(), new TestAI("OtherPrime", "SkeletronPrime").From());
        Check.Equal(Labels(typeof(BossChoice)) + " | Old Prime | Other Prime", Labels(row), "labels");
        Check.Equal("", row.Tooltip(own), "a tooltip that nobody has written");
        Check.Equal((int)BossChoice.Vanilla, row.Current, "before");

        row.Choose(own + 1);
        Check.Equal((own + 1, "OldFights/OtherPrime", BossChoice.Vanilla), (row.Current, config.AddedFor("SkeletronPrime"), config.SkeletronPrime), "the second one, and the field stays");
        row.Choose(own);
        Check.Equal((own, "OldFights/OldPrime"), (row.Current, config.AddedFor("SkeletronPrime")), "the first one");
        row.Choose((int)BossChoice.Overhaul);
        Check.Equal(((int)BossChoice.Overhaul, null, BossChoice.Overhaul), (row.Current, config.AddedFor("SkeletronPrime"), config.SkeletronPrime), "an option of the field");

        config.SetAdded("SkeletronPrime", "Gone/Prime");
        Check.Equal(((int)BossChoice.Overhaul, "Gone/Prime"), (row.Current, row.Missing), "its add-on is gone");
        row.Choose((int)BossChoice.Overhaul);
        Check.Equal(null, row.Missing, "the player does not want it any more");
    }

    public static void Every_field_of_a_boss_has_our_row_and_the_default_has_not()
    {
        foreach (var field in typeof(ChoiceConfig).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            // As the game looks for it.
            var item = ConfigManager.GetCustomAttributeFromMemberThenMemberType<CustomModConfigItemAttribute>(new PropertyFieldWrapper(field), null, null);
            Check.Equal(field.Name == "Default" ? null : typeof(ChoiceElement), item?.Type, field.Name);
        }
        Check.True(typeof(ChoiceElement).GetConstructor(Type.EmptyTypes) != null, "the game can make one");
    }

    // ---- In a world

    public static void It_counts_from_the_next_spawn_and_other_mods_leave_the_boss() => InWorld(world =>
    {
        var ai = world.System.Added.Single();
        SystemTests.Spawn(1, NPCID.PrimeVice);
        world.Config.SetAdded("SkeletronPrime", ai.Id);
        world.Tick();
        Check.Equal("Auto", Applied(world, "SkeletronPrime"), "in the fight before");
        Check.True(State(world, "SkeletronPrime").IsPending && !ai.IsInForce("SkeletronPrime"), "waits");
        Kill(NPCID.PrimeVice);
        world.Tick();
        Check.Equal("OldFights/OldPrime", Applied(world, "SkeletronPrime"), "after it");
        Check.True(ai.IsInForce("SkeletronPrime") && !ai.IsInForce("Twins") && !ai.IsInForce("Nobody"), "in force for this boss only");
        Check.Equal("Calamity[]0 Infernum[SkeletronPrime]2 Overhaul[SkeletronPrime]2", world.State, "mods");
        Check.True(world.Overhaul.OnlyLosesItsAI(NPCID.SkeletronPrime) && !world.Infernum.OnlyLosesItsAI(NPCID.SkeletronPrime), "Overhaul is replaced, Infernum is blocked");

        // The same owner, and still something else.
        world.Config.SetAdded("SkeletronPrime", null);
        world.Config.SkeletronPrime = BossChoice.Overhaul;
        world.Tick();
        Check.Equal(("Overhaul", "Calamity[]0 Infernum[SkeletronPrime]2 Overhaul[]0"), (Applied(world, "SkeletronPrime"), world.State), "Overhaul itself");
        world.Config.SkeletronPrime = BossChoice.Vanilla;
        world.Tick();
        Check.True(world.Overhaul.HandsOff(NPCID.SkeletronPrime) && !world.Overhaul.OnlyLosesItsAI(NPCID.SkeletronPrime), "blocked");
        world.Config.SetAdded("SkeletronPrime", ai.Id);
        world.Tick();
        Check.True(world.Overhaul.OnlyLosesItsAI(NPCID.SkeletronPrime), "from blocked to replaced");
        world.Config.SetAdded("SkeletronPrime", null);
        world.Tick();
        Check.True(world.Overhaul.HandsOff(NPCID.SkeletronPrime) && !world.Overhaul.OnlyLosesItsAI(NPCID.SkeletronPrime), "and back");

        world.Config.SkeletronPrime = BossChoice.UseDefault;
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[]0", world.State, "all back on Auto");
        Check.True(State(world, "SkeletronPrime").IsUntouched, "untouched");
    }, OldPrime());

    public static void Another_basis_only_blocks()
    {
        foreach (var (basis, state) in new[] { (AiOwner.Vanilla, "Calamity[KingSlime]2 Infernum[KingSlime]2 Overhaul[KingSlime]2"), (AiOwner.Calamity, "Calamity[]0 Infernum[KingSlime]2 Overhaul[KingSlime]2") })
        {
            InWorld(world =>
            {
                world.Config.SetAdded("KingSlime", "OldFights/Old");
                world.Tick();
                Check.Equal(("OldFights/Old", state), (Applied(world, "KingSlime"), world.State), basis.ToString());
                Check.True(!world.Overhaul.OnlyLosesItsAI(NPCID.KingSlime), "nothing is replaced");
            }, new TestAI("Old", "KingSlime", basis).From());
        }
    }

    public static void What_the_boss_shares_is_replaced_in_the_fight() => InWorld(world =>
    {
        world.Config.SetAdded("KingSlime", "OldFights/Old");
        world.Tick();
        Check.True(!world.Overhaul.HandsOff(NPCID.BlueSlime), "before the fight");
        SystemTests.Spawn(1, NPCID.KingSlime);
        world.Tick();
        Check.True(world.Overhaul.OnlyLosesItsAI(NPCID.BlueSlime) && world.Infernum.HandsOff(NPCID.BlueSlime), "in the fight");
        Kill(NPCID.KingSlime);
        world.Tick();
        Check.True(!world.Overhaul.HandsOff(NPCID.BlueSlime) && !world.Infernum.HandsOff(NPCID.BlueSlime), "after it");
    }, new TestAI("Old", "KingSlime").From());

    public static void Those_that_it_calls_belong_to_its_fight() => InWorld(world =>
    {
        var ai = world.System.Added.Single();
        world.Config.SetAdded("SkeletronPrime", ai.Id);
        (world.Config.Twins, world.Config.Destroyer) = (BossChoice.Infernum, BossChoice.Vanilla);
        world.Tick();
        world.Tick();
        Check.Equal("OldFights/OldPrime Infernum Vanilla", Applied(world, Mechs), "before it comes");
        Check.True(!ai.IsInForce("Twins"), "not yet");

        SystemTests.Spawn(1, NPCID.SkeletronPrime);
        // This one was here before. It keeps its AI until it is gone.
        SystemTests.Spawn(2, NPCID.TheDestroyer);
        world.Tick();
        Check.Equal("OldFights/OldPrime OldFights/OldPrime Vanilla", Applied(world, Mechs), "in the next update");
        Check.True(ai.IsInForce("Twins") && !ai.IsInForce("Destroyer"), "in force for whom it can call");
        Check.Equal(new Decision(AiOwner.Overhaul, ChoiceReason.PartOfFight, null, ai), State(world, "Twins").Wanted, "decision");
        Check.True(world.Overhaul.OnlyLosesItsAI(NPCID.Retinazer) && world.Overhaul.OnlyLosesItsAI(NPCID.Spazmatism), "replaced too");
        SystemTests.Spawn(3, NPCID.Retinazer);
        SystemTests.Spawn(4, NPCID.Spazmatism);
        Kill(NPCID.TheDestroyer);
        world.Tick();
        Check.True(ai.IsInForce("Destroyer"), "nothing of the Destroyer is left");

        // The boss dies first. Its last helper still has the AI.
        Kill(NPCID.SkeletronPrime, NPCID.Retinazer);
        world.Tick();
        Check.Equal("OldFights/OldPrime OldFights/OldPrime Vanilla", Applied(world, Mechs), "one of the Twins is left");
        Kill(NPCID.Spazmatism);
        world.Tick();
        Check.Equal("OldFights/OldPrime Infernum Vanilla", Applied(world, Mechs), "all are gone");
    }, OldPrime(helpers: ["Twins", "Destroyer"]));

    public static void Two_bosses_with_the_same_helper() => InWorld(world =>
    {
        world.Config.SetAdded("SkeletronPrime", "OldFights/OldPrime");
        world.Config.SetAdded("KingSlime", "OldFights/OldSlime");
        world.Tick();
        SystemTests.Spawn(1, NPCID.SkeletronPrime);
        SystemTests.Spawn(2, NPCID.KingSlime);
        world.Tick();
        Check.Equal("OldFights/OldSlime", Applied(world, "Twins"), "the first in the table");
        Kill(NPCID.KingSlime);
        world.Tick();
        Check.Equal("OldFights/OldPrime", Applied(world, "Twins"), "the other one");
    }, OldPrime(helpers: ["Twins"]), new TestAI("OldSlime", "KingSlime", helpers: ["Twins"]).From());

    public static void A_helper_with_a_choice_from_an_addon_calls_nobody() => InWorld(world =>
    {
        world.Config.SetAdded("SkeletronPrime", "OldFights/OldPrime");
        world.Config.SetAdded("Twins", "OldFights/OldTwins");
        world.Tick();
        Check.Equal("OldFights/OldPrime OldFights/OldTwins Auto", Applied(world, Mechs), "alone");
        SystemTests.Spawn(1, NPCID.SkeletronPrime);
        world.Tick();
        SystemTests.Spawn(2, NPCID.Retinazer);
        world.Tick();
        Check.Equal("OldFights/OldPrime OldFights/OldPrime Auto", Applied(world, Mechs), "called by Skeletron Prime");
        Kill(NPCID.SkeletronPrime, NPCID.Retinazer);
        world.Tick();
        SystemTests.Spawn(2, NPCID.Retinazer);
        world.Tick();
        Check.Equal("OldFights/OldPrime OldFights/OldTwins OldFights/OldTwins", Applied(world, Mechs), "alone again, with its own helper");
    }, OldPrime(helpers: ["Twins"]), new TestAI("OldTwins", "Twins", helpers: ["Destroyer"]).From());

    public static void A_mod_that_does_not_let_go_keeps_everything() => InWorld(world =>
    {
        world.Overhaul.Keeps = "Twins";
        world.Config.SetAdded("SkeletronPrime", "OldFights/OldPrime");
        world.Tick();
        SystemTests.Spawn(1, NPCID.SkeletronPrime);
        world.Tick();
        Check.Equal("OldFights/OldPrime Auto", Applied(world, "SkeletronPrime", "Twins"), "applied");
        Check.True(!world.Infernum.HandsOff(NPCID.Retinazer), "the other mods have them back");
        world.Tick();
        Check.Equal((AiOwner.Auto, ChoiceReason.CannotControl), (State(world, "Twins").Wanted.Owner, State(world, "Twins").Wanted.Reason), "and why");
    }, OldPrime(helpers: ["Twins"]));

    public static void Leaving_a_world_ends_it() => InWorld(world =>
    {
        var ai = world.System.Added.Single();
        world.Config.SetAdded("SkeletronPrime", ai.Id);
        world.Tick();
        world.System.OnWorldUnload();
        Check.True(!ai.IsInForce("SkeletronPrime") && !world.Overhaul.HandsOff(NPCID.SkeletronPrime), "in the menu");
    }, OldPrime());

    public static void The_life_is_that_of_the_basis_and_the_helpers_share_it()
    {
        float boost = 150;
        var life = new LifeMembers { Boost = () => boost, SetBoost = value => boost = value, IsScaledToo = _ => true };
        Run(new SystemTests.World(life: life, added: [OldPrime(helpers: ["Twins"])]), world =>
        {
            float? Factor(string key) => State(world, key).LifeFactor;
            world.Config.SetAdded("SkeletronPrime", "OldFights/OldPrime");
            (world.Life.Overhaul, world.Life.Vanilla) = (3, 7);
            world.Config.Twins = BossChoice.Vanilla;
            world.Tick();
            Check.Equal((3f, 7f), (Factor("SkeletronPrime"), Factor("Twins")), "the number of Overhaul, and the own choice of the Twins");
            world.Life.SkeletronPrime = 5;
            world.Life.Twins = 9;
            world.Tick();
            Check.Equal((5f, 9f), (Factor("SkeletronPrime"), Factor("Twins")), "own numbers");
            SystemTests.Spawn(1, NPCID.SkeletronPrime);
            world.Tick();
            Check.Equal((5f, 5f), (Factor("SkeletronPrime"), Factor("Twins")), "called");
            // For the next fight. The Twins of this one stay with their boss.
            world.Life.SkeletronPrime = 2;
            world.Tick();
            Check.Equal((5f, 5f), (Factor("SkeletronPrime"), Factor("Twins")), "a new number in the fight");
            Kill(NPCID.SkeletronPrime);
            world.Tick();
            Check.Equal((2f, 9f), (Factor("SkeletronPrime"), Factor("Twins")), "after it");
        });
    }

    public static void Mechdusa_takes_her_parts_and_gives_them_back() => InWorld(world =>
    {
        world.Infernum.ModeOff = true;
        Main.remixWorld = Main.getGoodWorld = true;
        try
        {
            world.Config.SetAdded("SkeletronPrime", "OldFights/OldPrime");
            world.Tick();
            Check.Equal("OldFights/OldPrime Auto Auto", Applied(world, Mechs), "alone");
            Check.True(!world.System.SpawnMechQueen(_ => false, 0), "she does not come");
            Check.Equal("OldFights/OldPrime Auto Auto", Applied(world, Mechs), "as before");
            Check.True(world.Overhaul.OnlyLosesItsAI(NPCID.SkeletronPrime), "also for the mods");
            world.System.SpawnMechQueen(_ =>
            {
                Check.Equal("Auto Auto Auto", Applied(world, Mechs), "before her parts spawn");
                SystemTests.Spawn(1, NPCID.SkeletronPrime);
                return true;
            }, 0);
            world.Tick();
            Check.Equal(("Auto Auto Auto", ChoiceReason.PartOfMechdusa), (Applied(world, Mechs), State(world, "SkeletronPrime").Wanted.Reason), "in her fight");
            Kill(NPCID.SkeletronPrime);
            world.Tick();
            Check.Equal("OldFights/OldPrime Auto Auto", Applied(world, Mechs), "after it");
        }
        finally
        {
            Main.remixWorld = Main.getGoodWorld = false;
        }
    }, OldPrime(helpers: ["Twins", "Destroyer"]));

    // ---- In multiplayer

    static byte[] Bytes(ChoiceSnapshot snapshot)
    {
        var stream = new MemoryStream();
        snapshot.Write(new BinaryWriter(stream));
        return stream.ToArray();
    }

    static ChoiceSnapshot Read(byte[] bytes, List<string> ignored, params AddedAI[] added)
    {
        // Something behind it, that has to be left there.
        var stream = new MemoryStream([.. bytes, 9, 9, 9]);
        var snapshot = ChoiceSnapshot.Read(new BinaryReader(stream), BossTable.All.Length, ignored.Add, added);
        Check.Equal(bytes.Length, stream.Position, "bytes read");
        return snapshot;
    }

    static ChoiceSnapshot Say(params (string Key, AiOwner Applied, AddedAI Added, LifeDecision Life)[] bosses)
    {
        GroupState[] states = [.. BossTable.All.Select(group => new GroupState(group))];
        foreach (var (key, applied, added, life) in bosses)
            states.Single(state => state.Group.Key == key).Force(applied, life, added);
        return ChoiceSnapshot.Of(states, false);
    }

    public static void A_snapshot_has_one_byte_more_for_it() => InWorld(world =>
    {
        var (first, second) = (world.System.Added[0], world.System.Added[1]);
        var snapshot = Say(("SkeletronPrime", AiOwner.Overhaul, first, default), ("Twins", AiOwner.Overhaul, second, new(2.5f, LifeSource.Boss)), ("KingSlime", AiOwner.Overhaul, null, default));
        Check.Equal("0003" + "000400" + "0904060100002040" + "0100" + "0B040400", Convert.ToHexString(Bytes(snapshot)), "bytes");
        var ignored = new List<string>();
        Check.Equal(snapshot, Read(Bytes(snapshot), ignored, world.System.Added), "on the other side");
        Check.Equal(0, ignored.Count, "nothing is left out");
        Check.True(!snapshot.Equals(Say(("SkeletronPrime", AiOwner.Overhaul, second, default), ("Twins", AiOwner.Overhaul, second, new(2.5f, LifeSource.Boss)), ("KingSlime", AiOwner.Overhaul, null, default))), "another AI is a difference");

        var known = Read(Bytes(snapshot), ignored, first);
        Check.Equal((1, Say(("SkeletronPrime", AiOwner.Overhaul, first, default), ("KingSlime", AiOwner.Overhaul, null, default))), (ignored.Count, known), "a number that does not exist: " + string.Join(", ", ignored));
        ignored.Clear();
        Check.Equal((Say(("KingSlime", AiOwner.Overhaul, null, default)), 2), (Read(Bytes(snapshot), ignored), ignored.Count), "without any add-on");
    }, OldPrime(), new TestAI("ZTwins", "Twins").From());

    public static void A_client_follows_and_its_addon_knows() => InWorld(world =>
    {
        var ai = world.System.Added.Single();
        world.System.SendPacket = (_, _) => throw new Exception("a client says nothing");
        world.System.TellPlayer = state => throw new Exception("told about " + state.Group.Key);
        Main.netMode = NetmodeID.MultiplayerClient;
        world.System.NetReceive(new BinaryReader(new MemoryStream(Bytes(Say(("SkeletronPrime", AiOwner.Overhaul, ai, default))))));
        Check.True(ai.IsInForce("SkeletronPrime") && !ai.IsInForce("Twins"), "as on the server");
        Check.Equal("Calamity[]0 Infernum[SkeletronPrime]2 Overhaul[SkeletronPrime]2", world.State, "mods");
        world.System.Follow(Say(("SkeletronPrime", AiOwner.Overhaul, ai, default), ("Twins", AiOwner.Overhaul, ai, default)));
        Check.True(ai.IsInForce("Twins") && world.Overhaul.OnlyLosesItsAI(NPCID.Retinazer), "the helpers, also while the boss is here");
        world.Tick();
        // The same owner on the wire, but not the same AI.
        world.System.Follow(Say(("SkeletronPrime", AiOwner.Overhaul, null, default)));
        Check.True(!ai.IsInForce("SkeletronPrime") && !ai.IsInForce("Twins"), "Overhaul itself");
        Check.Equal("Infernum[SkeletronPrime] Overhaul[]", $"Infernum[{string.Join(" ", world.Infernum.Blocked)}] Overhaul[{string.Join(" ", world.Overhaul.Blocked)}]", "mods after it");
    }, OldPrime(helpers: ["Twins"]));

    public static void A_client_that_misses_something_says_so() => InWorld(world =>
    {
        var told = new List<string>();
        world.System.TellPlayer = state => told.Add(state.Group.Key);
        Main.netMode = NetmodeID.MultiplayerClient;
        world.System.Follow(Say(("SkeletronPrime", AiOwner.Overhaul, world.System.Added.Single(), new(2, LifeSource.Boss))));
        world.Tick();
        Check.Equal("SkeletronPrime", string.Join(" ", told), "told");
        Check.Equal(("Auto", 2f), (Applied(world, "SkeletronPrime"), State(world, "SkeletronPrime").LifeFactor), "on Auto here, with the life of the server");
        Check.True(!world.System.Added.Single().IsInForce("SkeletronPrime") && !world.Overhaul.HandsOff(NPCID.SkeletronPrime), "not half of it");
    }, OldPrime(problem: () => "no textures"));

    public static void A_server_says_it_before_a_helper_can_come() => InWorld(world =>
    {
        var sent = new List<ChoiceSnapshot>();
        world.System.SendPacket = (snapshot, _) => sent.Add(snapshot);
        Main.netMode = NetmodeID.Server;
        var ai = world.System.Added.Single();
        world.Config.SetAdded("SkeletronPrime", ai.Id);
        world.Tick();
        Check.Equal((1, Say(("SkeletronPrime", AiOwner.Overhaul, ai, default))), (sent.Count, sent[^1]), "the choice");
        SystemTests.Spawn(1, NPCID.SkeletronPrime);
        world.Tick();
        world.Tick();
        Check.Equal((2, Say(("SkeletronPrime", AiOwner.Overhaul, ai, default), ("Twins", AiOwner.Overhaul, ai, default))), (sent.Count, sent[^1]), "the helpers, once");
    }, OldPrime(helpers: ["Twins"]));

    // ---- What /bossai says

    public static void The_report_names_the_AI_with_its_mod() => InWorld(world =>
    {
        world.Config.SetAdded("SkeletronPrime", "OldFights/OldPrime");
        world.Config.SetAdded("KingSlime", "Gone/Slime");
        world.Config.SetAdded("Plantera", "OldFights/OldPlantera");
        world.Config.QueenBee = BossChoice.Overhaul;
        world.Tick();
        SystemTests.Spawn(1, NPCID.SkeletronPrime);
        SystemTests.Spawn(2, NPCID.Retinazer);
        world.Tick();
        string Report() => string.Join("\n", new StatusReport(world.System.Groups, group => world.System.AddedFor(group)?.Basis ?? world.Config.ChoiceFor(group).Owner, ReportTests.Text).Lines(false));
        Check.Equal("""
            Calamity Overhaul: QueenBee.
            Old Prime (Old Fights): SkeletronPrime.
            From the next spawn, Old Prime (Old Fights): Twins.
            The choice does not count for KingSlime: Gone/Slime is not there: its add-on is not loaded, or the log says why it cannot be used. Until it is back, the option on the settings page counts.
            The choice does not count for Twins: It belongs to the fight of SkeletronPrime now, so the choice for that boss counts.
            The choice does not count for Plantera: This AI from an add-on cannot work here, so nothing is touched: no textures.
            """.ReplaceLineEndings("\n"), string.Join("\n", Report().Split('\n').SkipLast(1)), "/bossai");
    }, OldPrime(helpers: ["Twins"]), new TestAI("OldPlantera", "Plantera", problem: () => "no textures").From());
}
