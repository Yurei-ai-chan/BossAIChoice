using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using BossAIChoice;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using Newtonsoft.Json;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace BossChoiceTests;

/// <summary>How much life a boss gets: which number counts, and that it counts once.</summary>
static class LifeTests
{
    public static readonly MethodInfo Defaults = typeof(NPC).GetMethod("SetDefaults", [typeof(int), typeof(NPCSpawnParams)]);

    static readonly ModFacts On = new(Present: true, Problem: null, ModeActive: true), Off = On with { ModeActive = false };

    static WorldFacts Modes(bool calamity = false, bool infernum = false, bool overhaul = false) => new(false, calamity ? On : Off, infernum ? On : Off, overhaul ? On : Off);

    static Func<string, float?> Numbers(params (string Name, float Number)[] numbers) => name => numbers.Where(set => set.Name == name).Select(set => (float?)set.Number).FirstOrDefault();

    public static void On_Auto_the_AI_is_that_of_the_mod_that_wins()
    {
        string Owners(string key) => string.Join(" ", new[] { Modes(), Modes(calamity: true), Modes(true, true), Modes(true, true, true), Modes(true, false, true) }
            .Select(world => LifePolicy.OwnerOf(Bosses.Of(key), AiOwner.Auto, world)));
        Check.Equal("Vanilla Calamity Infernum Overhaul Overhaul", Owners("EyeOfCthulhu"), "a vanilla boss");
        Check.Equal("Vanilla Calamity Infernum Infernum Calamity", Owners("EmpressOfLight"), "one without an AI of Overhaul");
        Check.Equal("Calamity Calamity Infernum Infernum Calamity", Owners("Yharon"), "one of Calamity");
        foreach (var applied in Enum.GetValues<AiOwner>().Skip(1))
            Check.Equal(applied, LifePolicy.OwnerOf(Bosses.Eye, applied, Modes(true, true, true)), "a choice");
    }

    public static void The_number_of_the_boss_comes_before_that_of_its_AI()
    {
        LifeDecision Eye(AiOwner applied, float boost, params (string, float)[] numbers) => LifePolicy.Decide(Bosses.Eye, applied, Modes(true, true), Numbers(numbers), boost);
        Check.Equal(new LifeDecision(3, LifeSource.Boss), Eye(AiOwner.Infernum, 150, ("EyeOfCthulhu", 3), ("Infernum", 2)), "its own");
        Check.Equal(new LifeDecision(2, LifeSource.Ai, AiOwner.Infernum), Eye(AiOwner.Infernum, 150, ("Infernum", 2), ("Vanilla", 9)), "that of its AI");
        Check.Equal(new LifeDecision(2, LifeSource.Ai, AiOwner.Infernum), Eye(AiOwner.Auto, 150, ("Infernum", 2)), "that of its AI on Auto");
        Check.Equal(new LifeDecision(9, LifeSource.Ai, AiOwner.Vanilla), Eye(AiOwner.Vanilla, 0, ("Infernum", 2), ("Vanilla", 9)), "that of the chosen AI");
        Check.Equal(new LifeDecision(2.5f, LifeSource.CalamitysSetting), Eye(AiOwner.Auto, 150, ("Vanilla", 9), ("Overhaul", 9), ("KingSlime", 9)), "Calamity's setting");
    }

    public static void Calamitys_setting_only_needs_help_under_Infernum()
    {
        LifeDecision Eye(AiOwner applied, WorldFacts world, float boost = 150) => LifePolicy.Decide(Bosses.Eye, applied, world, Numbers(), boost);
        Check.Equal(default, Eye(AiOwner.Auto, Modes(true, true, true), 0), "nothing set");
        Check.Equal(default, Eye(AiOwner.Auto, Modes(true, false, true)), "without Infernum's mode");
        Check.Equal(2.5f, Eye(AiOwner.Auto, Modes(true, true)).Factor, "with it");
        // Overhaul's AI, but Infernum's fixed life.
        Check.Equal(2.5f, Eye(AiOwner.Auto, Modes(true, true, true)).Factor, "with Brutal World too");
        Check.Equal(2.5f, Eye(AiOwner.Infernum, Modes(true, true, true)).Factor, "chosen");
        foreach (var applied in new[] { AiOwner.Vanilla, AiOwner.Calamity, AiOwner.Overhaul })
            Check.Equal(default, Eye(applied, Modes(true, true, true)), $"{applied}: Infernum leaves it alone");
    }

    public static void A_boss_without_a_choice_has_only_Infernums_number()
    {
        LifeDecision Other(bool infernums, WorldFacts world, float boost, params (string, float)[] numbers) => LifePolicy.DecideWithoutChoice(infernums, world, Numbers(numbers), boost);
        Check.Equal(2f, Other(true, Modes(infernum: true), 150, ("Infernum", 2)).Factor, "Infernum's");
        Check.Equal(2.5f, Other(false, Modes(infernum: true), 150, ("Infernum", 2)).Factor, "not Infernum's");
        Check.Equal(null, Other(true, Modes(calamity: true), 150, ("Infernum", 2), ("Calamity", 3)).Factor, "without the mode");
        Check.Equal(null, Other(false, Modes(infernum: true), 0, ("Infernum", 2), ("Calamity", 3)).Factor, "nothing to save");
    }

    public static void Only_our_numbers_count_for_one_that_sleeps_at_first()
    {
        LifeDecision Scourge(params (string, float)[] numbers) => LifePolicy.Decide(Bosses.Of("AquaticScourge"), AiOwner.Auto, Modes(true, true), Numbers(numbers), 150);
        Check.Equal(default, Scourge(), "Calamity's setting does not");
        Check.Equal(new LifeDecision(3, LifeSource.Boss), Scourge(("AquaticScourge", 3), ("Infernum", 2)), "its own");
        Check.Equal(new LifeDecision(2, LifeSource.Ai, AiOwner.Infernum), Scourge(("Infernum", 2)), "that of its AI");
    }

    public static void Life_stays_between_one_and_what_a_number_can_hold()
    {
        Check.Equal(63600, LifePolicy.Scale(636000, 0.1f), "a tenth, to the last digit");
        Check.Equal(3900000 * 50, LifePolicy.Scale(3900000, 50), "the most that there is");
        Check.Equal(int.MaxValue, LifePolicy.Scale(1000000000, 50), "too much");
        Check.Equal(1, LifePolicy.Scale(2, 0.1f), "too little");
    }

    public static void The_slider_has_steps_that_grow()
    {
        var steps = LifeSteps.All;
        Check.Equal(1 + 30 + 14 + 10 + 6, steps.Length, "steps");
        Check.Equal("0 0.1 0.2 2.9 3 3.5 9.5 10 11 20 25 50", string.Join(" ", new[] { 0, 1, 2, 29, 30, 31, 43, 44, 45, 54, 55, 60 }.Select(i => LifeSteps.Text(steps[i]))), "some of them");
        for (int i = 0; i < steps.Length; i++)
        {
            Check.True(i == 0 || steps[i] > steps[i - 1], $"{steps[i]} is more than the one before");
            Check.Equal(i, LifeSteps.Nearest(steps[i]), $"the place of {steps[i]}");
            Check.Equal(i == 0 ? null : steps[i], LifeSteps.Read(steps[i]), $"{steps[i]} as it is read");
        }
        Check.Equal("2.5 7 44", $"{LifeSteps.Text(steps[LifeSteps.Nearest(2.52f)])} {LifeSteps.Nearest(0.74f)} {LifeSteps.Nearest(10.4f)}", "numbers between two steps");
        Check.Equal("0.1 0.1 50 50 ", string.Join(" ", new[] { 0.01f, -3, 51, float.PositiveInfinity, float.NaN }.Select(LifeSteps.Read)), "what a file can have in it");
    }

    static readonly JsonSerializerSettings Rules = (JsonSerializerSettings)typeof(ConfigManager).GetField("serializerSettings", InstalledModTests.Any).GetValue(null);

    public static void The_page_for_life_has_the_same_bosses_and_keeps_what_was_typed()
    {
        Check.Equal(string.Join(" ", Enum.GetNames<AiOwner>().Skip(1).Concat(BossTable.All.Select(group => group.Key))), string.Join(" ", LifeConfig.Keys), "fields");
        Check.Equal(string.Join(" ", ChoiceConfig.Keys), string.Join(" ", LifeConfig.Keys.Skip(4)), "in the order of the other page");
        foreach (var field in typeof(LifeConfig).GetFields(InstalledModTests.Any).Where(field => field.IsPublic && !field.IsStatic))
        {
            Check.Equal(typeof(LifeElement), field.GetCustomAttribute<CustomModConfigItemAttribute>()?.Type, "slider of " + field.Name);
            Check.Equal(field.Name is "Vanilla" or "KingSlime" or "DesertScourge", field.GetCustomAttribute<HeaderAttribute>() != null, "header above " + field.Name);
            var config = new LifeConfig();
            Check.True(config.HasNoNumber && config.NumberOf(field.Name) == null, "nothing at first");
            field.SetValue(config, 2.52f);
            string file = JsonConvert.SerializeObject(config, Rules);
            Check.True(file.Contains($"\"{field.Name}\": 2.52") && file.Split(':').Length == 2, file);
            var loaded = new LifeConfig();
            JsonConvert.PopulateObject(file, loaded, Rules);
            Check.True(!loaded.HasNoNumber, "something is set");
            foreach (string key in LifeConfig.Keys)
                Check.Equal(key == field.Name ? 2.52f : null, loaded.NumberOf(key), $"{key} when {field.Name} is set");
        }
        Check.Equal("{}", JsonConvert.SerializeObject(new LifeConfig(), Rules), "nothing to save");
        Check.Equal(null, new LifeConfig().NumberOf("Auto"), "a name without a field");
        Check.Equal((0.1f, 50f), (new LifeConfig { Yharon = 0.001f }.NumberOf("Yharon"), new LifeConfig { Yharon = 900 }.NumberOf("Yharon")), "out of range");
    }

    /// <summary>Calamity's setting, and a game that multiplies with it as Calamity does.</summary>
    sealed class Game
    {
        public float Boost = 150;
        public readonly List<float> Seen = [];
        public readonly Dictionary<int, float?> Factors = [];
        public readonly HashSet<int> OnlyScaledByUs = [];
        public readonly BossLife Life;
        /// <summary>Runs in the middle, after the setting has counted.</summary>
        public Action<NPC, int> Inside = (_, _) => { };

        public Game()
        {
            Life = new BossLife(Members(() => Boost, boost => Boost = boost), type => Factors.GetValueOrDefault(type), OnlyScaledByUs.Contains) { IsNeeded = true };
            Life.ReadBoost();
        }

        public void Original(NPC npc, int type, NPCSpawnParams spawnParams)
        {
            Seen.Add(Boost);
            npc.type = NPCID.FromNetId(type);
            npc.lifeMax = 1000;
            if (npc.type != NPCID.Bunny)
                npc.lifeMax += (int)Math.Round(npc.lifeMax * Boost * 0.01);
            Inside(npc, type);
            npc.life = npc.lifeMax;
        }

        public void Spawn(NPC npc, int type) => Life.SetDefaults(Original, npc, type, default);

        public int LifeOf(int type)
        {
            var npc = new NPC();
            Seen.Clear();
            Spawn(npc, type);
            Check.Equal(npc.lifeMax, npc.life, "all of it");
            Check.Equal(150f, Boost, "Calamity's setting afterwards");
            return npc.life;
        }
    }

    static LifeMembers Members(Func<float> read, Action<float> write) => new() { Boost = read, SetBoost = write, IsScaledToo = type => type != NPCID.Bunny };

    static void InWorld(Action test)
    {
        Main.gameMenu = false;
        try
        {
            test();
        }
        finally
        {
            Main.gameMenu = true;
        }
    }

    public static void A_factor_replaces_Calamitys_setting() => InWorld(() =>
    {
        var game = new Game { Factors = { [NPCID.EyeofCthulhu] = 4, [NPCID.Bunny] = 4 } };
        Check.Equal("4000 0", $"{game.LifeOf(NPCID.EyeofCthulhu)} {string.Join(" ", game.Seen)}", "ours");
        Check.Equal("2500 150", $"{game.LifeOf(NPCID.SkeletronPrime)} {string.Join(" ", game.Seen)}", "not ours");
        Check.Equal("1000 300", $"{game.LifeOf(NPCID.Bunny)} {string.Join(" ", game.Seen)}", "one that the setting does not count for, but it can read it");
        game.OnlyScaledByUs.Add(NPCID.Bunny);
        Check.Equal("4000 0", $"{game.LifeOf(NPCID.Bunny)} {string.Join(" ", game.Seen)}", "one that only ours counts for");

        // Infernum writes a fixed life over it.
        game.Inside = (npc, _) => npc.lifeMax = 636000;
        Check.Equal(4 * 636000, game.LifeOf(NPCID.EyeofCthulhu), "a fixed life");

        game.Inside = (_, _) => throw new InvalidOperationException();
        Check.Throws(() => game.LifeOf(NPCID.EyeofCthulhu), "an error");
        Check.Equal(150f, game.Boost, "Calamity's setting after an error");
        game.Inside = (_, _) => { };
        Check.Equal(4000, game.LifeOf(NPCID.EyeofCthulhu), "after an error");
    });

    public static void One_call_inside_another_does_not_multiply_twice() => InWorld(() =>
    {
        const int Ours = NPCID.EyeofCthulhu, AlsoOurs = NPCID.SkeletronPrime, Other = NPCID.Plantera;
        var game = new Game { Factors = { [Ours] = 4, [AlsoOurs] = 3 } };
        int inner = 0;
        // As NPC.CloneDefaults does it.
        void Copy(int from) => game.Inside = (npc, type) =>
        {
            if (type == from)
                return;
            game.Spawn(npc, from);
            npc.type = type;
        };
        Copy(AlsoOurs);
        Check.Equal(4000, game.LifeOf(Ours), "ours copies ours");
        Copy(Other);
        Check.Equal(4000, game.LifeOf(Ours), "ours copies another");
        Copy(Ours);
        Check.Equal(2500, game.LifeOf(Other), "another copies ours");

        // One that spawns another in the middle.
        void Bring(int type) => game.Inside = (_, outer) =>
        {
            if (outer == type)
                return;
            var npc = new NPC();
            game.Spawn(npc, type);
            inner = npc.lifeMax;
        };
        Bring(AlsoOurs);
        Check.Equal("4000 3000", $"{game.LifeOf(Ours)} {inner}", "both are ours");
        Bring(Other);
        Check.Equal("4000 2500 0 150", $"{game.LifeOf(Ours)} {inner} {string.Join(" ", game.Seen)}", "the inner one is not");
        Bring(Ours);
        Check.Equal("2500 4000 150 0", $"{game.LifeOf(Other)} {inner} {string.Join(" ", game.Seen)}", "the outer one is not");
    });

    public static void In_the_menu_and_on_other_threads_nothing_happens()
    {
        var game = new Game { Factors = { [NPCID.EyeofCthulhu] = 4 } };
        Check.Equal(2500, game.LifeOf(NPCID.EyeofCthulhu), "in the menu");
        InWorld(() =>
        {
            int life = 0;
            var thread = new Thread(() => life = game.LifeOf(NPCID.EyeofCthulhu));
            thread.Start();
            thread.Join();
            Check.Equal(2500, life, "on another thread");
            game.Life.IsNeeded = false;
            Check.Equal(2500, game.LifeOf(NPCID.EyeofCthulhu), "when nobody needs it");
            game.Life.IsNeeded = true;
            Check.Equal(4000, game.LifeOf(NPCID.EyeofCthulhu), "otherwise");
        });
    }

    sealed class Void : ModNPC;

    public static void The_Ceaseless_Void_hears_of_the_life_that_its_Dark_Energies_have() => InWorld(() =>
    {
        var self = new Void();
        typeof(ModType<NPC, ModNPC>).GetProperty("Entity").SetValue(self, new NPC { type = NPCID.EyeofCthulhu });
        var game = new Game();
        string seen = "";
        int energy = 0;
        void Think(object npc)
        {
            Check.True(npc == self, "itself");
            seen = $"{game.Boost}";
            energy = SpawnInside(NPCID.SkeletronPrime);
            Check.Equal(seen, $"{game.Boost}", "after it has made one");
        }
        int SpawnInside(int type)
        {
            var npc = new NPC();
            game.Spawn(npc, type);
            return npc.lifeMax;
        }
        string Ask()
        {
            game.Life.CeaselessVoidAI(Think, self);
            Check.Equal(150f, game.Boost, "afterwards");
            return $"{seen} {energy}";
        }
        Check.Equal("150 2500", Ask(), "without a factor");
        game.Factors[NPCID.EyeofCthulhu] = game.Factors[NPCID.SkeletronPrime] = 4;
        Check.Equal("300 4000", Ask(), "with one");
        game.Factors[NPCID.EyeofCthulhu] = game.Factors[NPCID.SkeletronPrime] = 0.5f;
        Check.Equal("-50 500", Ask(), "with less than one");
        game.Factors.Remove(NPCID.SkeletronPrime);
        Check.Equal("-50 2500", Ask(), "one that is not ours gets the real setting");
        (game.Life.IsNeeded, game.Life.IsFollowing) = (false, true);
        Check.Equal("-50 500", Ask(), "on a client, where nothing is multiplied");
        game.Life.IsFollowing = false;
        Check.Equal("150 2500", Ask(), "when nobody needs it");
    });

    /// <summary>The whole system with a setting of 150 % more life.</summary>
    static void InSystem(Action<SystemTests.World> test, float boost = 150, string missingForVoid = null)
    {
        int before = InstalledModTests.HooksOn(Defaults);
        var world = new SystemTests.World(life: new LifeMembers { Boost = () => boost, SetBoost = value => boost = value, IsScaledToo = _ => true, MissingForCeaselessVoid = missingForVoid });
        try
        {
            InWorld(() => test(world));
        }
        finally
        {
            InstalledModTests.ClearNpcs();
            world.System.Unload();
        }
        Check.Equal(before, InstalledModTests.HooksOn(Defaults), "hooks left");
    }

    static float? Factor(SystemTests.World world, string key) => world.System.Groups.Single(state => state.Group.Key == key).LifeFactor;

    static bool IsNeeded(SystemTests.World world) => ((BossLife)typeof(ChoiceSystem).GetField("_life", InstalledModTests.Any).GetValue(world.System)).IsNeeded;

    static float? FactorOf(SystemTests.World world, int type) => (float?)typeof(ChoiceSystem).GetMethod("LifeFactorOf", InstalledModTests.Any).Invoke(world.System, [type]);

    public static void With_every_boss_on_Auto_Calamitys_setting_counts_for_Infernum() => InSystem(world =>
    {
        world.Tick();
        foreach (var group in Bosses.Single)
            Check.Equal(group.Key == "AquaticScourge" ? null : 2.5f, Factor(world, group.Key), group.Key);
        Check.Equal(null, Factor(world, "Mechdusa"), "she only gets one when she comes");
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[]0", world.State, "no mod is touched for that");
        Check.True(IsNeeded(world), "the hooks are in use");
        // The other hooks go as soon as nobody needs them. These do not.
        world.Config.EyeOfCthulhu = BossChoice.Vanilla;
        world.Tick();
        Check.Equal((null, 2.5f), (Factor(world, "EyeOfCthulhu"), Factor(world, "KingSlime")), "one with another AI");
        world.Config.EyeOfCthulhu = BossChoice.UseDefault;
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[]0", world.State, "their hooks are gone");
        Check.True(IsNeeded(world) && InstalledModTests.HooksOn(Defaults) == 1 && Factor(world, "EyeOfCthulhu") == 2.5f, "ours are not");

        world.Infernum.ModeOff = true;
        world.Tick();
        Check.True(!IsNeeded(world) && world.System.Groups.All(state => state.IsUntouched), "without Infernum's mode there is nothing to do");
        world.System.OnWorldUnload();
        Check.True(!IsNeeded(world), "in the menu");
    });

    public static void Without_a_number_and_a_setting_nothing_is_touched() => InSystem(world =>
    {
        world.Tick();
        Check.True(!IsNeeded(world) && world.System.Groups.All(state => state.IsUntouched), "nothing");
        world.Life.Overhaul = 3;
        world.Tick();
        Check.Equal((3, 3, null), (Factor(world, "KingSlime"), Factor(world, "LunaticCultist"), Factor(world, "Yharon")), "a number for Overhaul's AI");
        world.Life.Overhaul = 0;
        world.Tick();
        Check.True(!IsNeeded(world) && world.System.Groups.All(state => state.IsUntouched), "nothing again");
        Main.netMode = NetmodeID.MultiplayerClient;
        try
        {
            world.Life.KingSlime = 3;
            world.Tick();
            Check.True(!IsNeeded(world), "in multiplayer");
        }
        finally
        {
            Main.netMode = NetmodeID.SinglePlayer;
        }
    }, boost: 0);

    public static void The_life_of_a_boss_waits_for_the_end_of_the_fight() => InSystem(world =>
    {
        world.Life.SkeletronPrime = 3;
        world.Tick();
        SystemTests.Spawn(7, NPCID.PrimeVice);
        world.Life.SkeletronPrime = world.Life.EyeOfCthulhu = 5;
        world.Config.SkeletronPrime = BossChoice.Vanilla;
        world.Tick();
        Check.Equal((3, 5), (Factor(world, "SkeletronPrime"), Factor(world, "EyeOfCthulhu")), "during the fight");
        Check.Equal(3f, FactorOf(world, NPCID.PrimeSaw), "an arm that comes later");
        world.Life.SkeletronPrime = 0;
        world.Life.Vanilla = 7;
        world.Tick();
        Check.Equal(3f, Factor(world, "SkeletronPrime"), "still during the fight");
        Main.npc[7].active = false;
        world.Tick();
        Check.Equal(7f, Factor(world, "SkeletronPrime"), "after it, with the choice of the same moment");

        world.Infernum.Keeps = "Plantera";
        world.Life.Infernum = 2;
        world.Config.Plantera = BossChoice.Vanilla;
        world.Tick();
        Check.Equal("Auto", world.Mod.Call("Applied", "Plantera"), "a choice that does not work");
        // On Auto, Overhaul wins.
        Check.Equal(new LifeDecision(2.5f, LifeSource.CalamitysSetting), world.System.Groups.Single(state => state.Group.Key == "Plantera").Life, "gets the life of Auto, in the same tick");
    });

    public static void One_that_waits_in_the_world_gets_its_new_life_there() => InSystem(world =>
    {
        foreach (string key in SystemTests.Waiting)
        {
            InstalledModTests.ClearNpcs();
            world.Tick();
            SystemTests.SpawnWaiting(key);
            var parts = Main.npc.Where(npc => npc.active).ToArray();
            foreach (var npc in parts)
                npc.life = npc.lifeMax = 2500;
            typeof(LifeConfig).GetField(key).SetValue(world.Life, 4f);
            world.Tick();
            Check.True(parts.All(npc => npc.active && npc.life == 4000 && npc.lifeMax == 4000), key + " has it");
            Check.Equal(4f, Factor(world, key), key);
            typeof(LifeConfig).GetField(key).SetValue(world.Life, 0f);
            world.Tick();
            Check.True(parts.All(npc => npc.life == 2500), key + " has the old one again");

            Main.npc[3].ai[Bosses.Of(key).WaitsWhileZero.Value] = 1;
            typeof(LifeConfig).GetField(key).SetValue(world.Life, 4f);
            world.Tick();
            Check.True(parts.All(npc => npc.life == 2500) && Factor(world, key) == 2.5f, key + " fights");
        }
    });

    public static void Bosses_without_a_choice_and_shared_helpers_get_their_factor_when_they_come() => InSystem(world =>
    {
        world.Life.Infernum = 2;
        world.Infernum.AIs.Add(NPCID.DD2Betsy);
        world.Tick();
        Check.Equal((2, 2.5f), (FactorOf(world, NPCID.DD2Betsy), FactorOf(world, NPCID.MartianSaucer)), "Betsy and one without Infernum's AI");
        int rocks = Bosses.CalamityTypes["ProfanedRocks"];
        world.Life.ProfanedGuardians = 9;
        world.Tick();
        Check.Equal(2.5f, FactorOf(world, rocks), "a helper without the fight");
        SystemTests.Spawn(1, Bosses.CalamityTypes["ProfanedGuardianCommander"]);
        Check.Equal(9f, FactorOf(world, rocks), "in the fight");
    });

    public static void Without_a_part_of_Calamity_the_Ceaseless_Void_keeps_its_life() => InSystem(world =>
    {
        world.Life.CeaselessVoid = world.Life.Signus = 3;
        world.Tick();
        Check.Equal((null, 3), (Factor(world, "CeaselessVoid"), Factor(world, "Signus")), "only this one");
    }, missingForVoid: "gone");

    public static void The_report_names_the_factor_and_where_it_comes_from() => InSystem(world =>
    {
        world.Life.Yharon = 0.5f;
        world.Life.Overhaul = 3;
        world.Tick();
        SystemTests.Spawn(1, NPCID.KingSlime);
        world.Life.KingSlime = 1.25f;
        world.System.Decide();
        string Report(bool all) => string.Join("\n", new StatusReport(world.System.Groups, _ => AiOwner.Auto, ReportTests.Text).Lines(all));
        int ofOverhaul = BossTable.All.Count(group => group.Offered.Contains(AiOwner.Overhaul));
        Check.True(Report(false).StartsWith($"""
            Life x 0.5 (set for the boss): Yharon.
            Life x 3 (set for the AI of Calamity Overhaul): {ofOverhaul} bosses, /bossai all names them.
            Life x 2.5 (Calamity's own setting): {Bosses.Single.Length - ofOverhaul - 2} bosses, /bossai all names them.
            From the next spawn, life x 1.25 (set for the boss): KingSlime.
            """.ReplaceLineEndings("\n")), Report(false));
        Check.True(Report(true).Contains("Life x 3 (set for the AI of Calamity Overhaul): KingSlime, EyeOfCthulhu, "), Report(true));
        world.Life.KingSlime = world.Life.Overhaul = 0;
        world.Infernum.ModeOff = true;
        world.System.Decide();
        Check.True(Report(false).Contains("From the next spawn, life as your mods set it: "), Report(false));
    });

    // The real methods of the installed Calamity, one after the other as the game calls them.
    public static void Calamity_itself_multiplies_with_the_setting_that_we_change() => InWorld(() =>
    {
        var code = InstalledModTests.CodeOf("CalamityMod");
        var members = LifeMembers.Find(code, out _);
        Check.Equal(0f, members.Boost(), "before the game has loaded the settings");
        members.SetBoost(5);
        object settings = InstalledModTests.New(code, "CalamityMod.CalamityServerConfig");
        settings.GetType().GetProperty("BossHealthBoost").SetValue(settings, 150f);
        InstalledModTests.Write(code, "CalamityMod.CalamityServerConfig", "Instance", settings);
        // Calamity's list of types only exists in the game.
        var life = new BossLife(new LifeMembers { Boost = members.Boost, SetBoost = members.SetBoost, IsScaledToo = _ => true, CeaselessVoidAI = members.CeaselessVoidAI }, _ => 4, _ => false) { IsNeeded = true };
        try
        {
            Check.Equal(150f, members.Boost(), "the setting");
            float inside = -1;
            var npc = new NPC();
            life.SetDefaults((self, type, _) => (self.type, self.lifeMax, inside) = (type, 1000, (float)settings.GetType().GetProperty("BossHealthBoost").GetValue(settings)), npc, NPCID.SkeletronHand, default);
            Check.Equal((4000, 0f, 150f), (npc.life, inside, members.Boost()), "life, the setting inside and after it");
            life.Install();
            Check.Equal(1, InstalledModTests.HooksOn(members.CeaselessVoidAI), "the hook on the Ceaseless Void");
            InstalledModTests.CheckHook(Defaults);
            // The game's own method, with its call of itself for a net ID.
            var slime = new NPC();
            slime.SetDefaults(NPCID.BlueSlime);
            int ordinary = slime.lifeMax;
            slime.SetDefaults(NPCID.Pinky);
            Check.Equal((4 * 25, 4 * 150), (ordinary, slime.lifeMax), "a slime and one with a net ID");
        }
        finally
        {
            life.Dispose();
            InstalledModTests.Write(code, "CalamityMod.CalamityServerConfig", "Instance", null);
        }
        Check.Equal(0, InstalledModTests.HooksOn(Defaults) + InstalledModTests.HooksOn(members.CeaselessVoidAI), "hooks left");
    });

    public static void Without_Calamity_the_same_vanilla_types_count()
    {
        var members = LifeMembers.Find(null, out string missing);
        Check.Equal(null, missing ?? members.MissingForCeaselessVoid, "nothing is missing");
        Check.Equal(0f, members.Boost(), "no setting");
        Check.Equal("13 14 15 36 114 128 129 130 131 135 136 246 247 248 249 372 373 396 397", string.Join(" ", Enumerable.Range(0, NPCID.Count).Where(members.IsScaledToo)), "Calamity's list");
    }
}
