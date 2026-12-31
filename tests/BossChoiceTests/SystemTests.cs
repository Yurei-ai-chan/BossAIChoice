using System;
using System.Collections.Generic;
using System.Linq;
using BossAIChoice;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using log4net;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossChoiceTests;

/// <summary>The system as the game calls it, with mods that only take notes.</summary>
static class SystemTests
{
    internal sealed class FakeMod(AiOwner owner, bool present = true) : ModAdapter(owner, present)
    {
        public readonly HashSet<string> Blocked = [];
        public int Hooks, Changes;
        public bool Breaks;
        public string Keeps;
        /// <summary>Called after each change that has worked.</summary>
        public Action Changed;
        public bool ModeOff, BossRush, HasLooks;
        public readonly HashSet<int> AIs = [];
        public readonly List<int> Left = [];

        public override bool LetsWaitingLeave => Owner == AiOwner.Infernum && !ModeOff && !BossRush;

        public override bool HasAI(int npcType) => AIs.Contains(npcType);

        public override void HasLeft(NPC npc) => Left.Add(npc.whoAmI);

        public bool HandsOff(int npcType) => IsBlocked(npcType);

        public bool OnlyLosesItsAI(int npcType) => IsReplaced(npcType);

        public bool LetsHit(int projectileType) => IsBlockedHit(projectileType);

        public string State => $"{Owner}[{string.Join(" ", Blocked)}]{Hooks}";

        protected override bool IsModeActive() => !ModeOff;

        protected override IEnumerable<IDisposable> Install()
        {
            yield return new FakeHook(this);
            if (Breaks)
                throw new InvalidOperationException("no second hook");
            yield return new FakeHook(this);
        }

        protected override IEnumerable<IDisposable> InstallLooks()
        {
            if (HasLooks)
                yield return new FakeHook(this);
        }

        protected override void Block(BossGroup group)
        {
            Changes++;
            if (group.Key == Keeps)
                throw new InvalidOperationException("mine");
            Blocked.Add(group.Key);
            Changed?.Invoke();
        }

        protected override void Unblock(BossGroup group)
        {
            Changes++;
            Blocked.Remove(group.Key);
            Changed?.Invoke();
        }

        sealed class FakeHook : IDisposable
        {
            readonly FakeMod _mod;

            public FakeHook(FakeMod mod) => (_mod = mod).Hooks++;

            public void Dispose() => _mod.Hooks--;
        }
    }

    /// <summary>What the game does with a mod before PostSetupContent, as far as we need it.</summary>
    public static void Register(BossAIChoiceMod mod, ChoiceSystem system, ChoiceConfig config, LifeConfig life = null)
    {
        typeof(Mod).GetProperty("Logger").SetValue(mod, LogManager.GetLogger(typeof(SystemTests)));
        typeof(ModType).GetProperty("Mod").SetValue(system, mod);
        // What ModContent.GetInstance reads.
        foreach (object instance in new object[] { config, life ?? new(), system })
            typeof(ContentInstance<>).MakeGenericType(instance.GetType()).GetProperty("Instance").SetValue(null, instance);
    }

    internal sealed class World
    {
        public readonly FakeMod Calamity = new(AiOwner.Calamity), Infernum, Overhaul = new(AiOwner.Overhaul);
        public readonly ChoiceConfig Config = new();
        public readonly LifeConfig Life = new();
        public readonly ChoiceSystem System = new();
        public readonly BossAIChoiceMod Mod = new();

        public string State => $"{Calamity.State} {Infernum.State} {Overhaul.State}";

        /// <param name="servant">The type of Infernum's servant, or null when Infernum no longer has it.</param>
        /// <param name="life">Calamity's setting. Without it, the life of bosses is not touched, and there is no hook on the game.</param>
        /// <param name="added">What add-ons bring.</param>
        /// <param name="rush">Calamity's Boss Rush.</param>
        public World(int? servant = Servant, LifeMembers life = null, AddedAI[] added = null, RushMembers rush = null, bool hasInfernum = true)
        {
            Infernum = new(AiOwner.Infernum, hasInfernum);
            Register(Mod, System, Config, Life);
            System.Start(Calamity, Infernum, Overhaul, Bosses.Both(Bosses.Calamity(), hasInfernum ? Bosses.Infernum(servant) : null), life, added: added, rush: rush);
            InstalledModTests.ClearNpcs();
        }

        public void Tick() => System.PreUpdateEntities();
    }

    const int Servant = Bosses.Servant;
    const string Untouched = "Calamity[]0 Infernum[]0 Overhaul[]0";

    public static void Auto_touches_nothing()
    {
        var world = new World();
        world.Tick();
        Check.Equal(Untouched, world.State, "mods");
    }

    public static void A_choice_waits_for_the_end_of_the_fight()
    {
        var world = new World();
        (Main.npc[7].type, Main.npc[7].active) = (NPCID.PrimeVice, true);
        world.Config.SkeletronPrime = world.Config.EyeOfCthulhu = BossChoice.Infernum;
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[EyeOfCthulhu]2", world.State, "during the fight");
        Check.Equal("Auto", world.Mod.Call("Applied", "SkeletronPrime"), "Call during the fight");
        Main.npc[7].active = false;
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[EyeOfCthulhu SkeletronPrime]2", world.State, "after it");
        Check.Equal("Infernum", world.Mod.Call("Applied", "SkeletronPrime"), "Call after it");

        world.Config.SkeletronPrime = BossChoice.Overhaul;
        world.Config.EyeOfCthulhu = BossChoice.Auto;
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[SkeletronPrime]2 Overhaul[]0", world.State, "changed");
        world.Config.SkeletronPrime = BossChoice.Auto;
        world.Tick();
        Check.Equal(Untouched, world.State, "all back on Auto");
    }

    public static void Helpers_of_a_mod_follow_the_choice_and_belong_to_the_fight()
    {
        var world = new World();
        world.Config.EyeOfCthulhu = BossChoice.Infernum;
        world.Tick();
        Check.True(world.Overhaul.HandsOff(Servant) && world.Overhaul.HandsOff(NPCID.EyeofCthulhu), "Overhaul leaves both alone");
        Check.True(!world.Infernum.HandsOff(Servant) && !world.Calamity.HandsOff(Servant), "the others do not have to");

        (Main.npc[3].type, Main.npc[3].active) = (Servant, true);
        world.Config.EyeOfCthulhu = BossChoice.Auto;
        world.Tick();
        Check.Equal("Infernum", world.Mod.Call("Applied", "EyeOfCthulhu"), "while the helper is alive");
        Main.npc[3].active = false;
        world.Tick();
        Check.Equal(Untouched, world.State, "after it");
        Check.True(!world.Overhaul.HandsOff(Servant), "given back");
    }

    public static void A_helper_that_is_gone_is_a_reason_and_not_a_gap()
    {
        var world = new World(servant: null);
        world.Config.EyeOfCthulhu = world.Config.SkeletronPrime = BossChoice.Infernum;
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[SkeletronPrime]2", world.State, "only the other boss");
        var state = world.System.Groups.Single(group => group.Group.Key == "EyeOfCthulhu");
        Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.CannotControl, Bosses.ServantFolder), state.Wanted, "decision");
    }

    public static void One_mod_that_fails_undoes_the_others()
    {
        var world = new World();
        world.Overhaul.Breaks = true;
        world.Config.EyeOfCthulhu = BossChoice.Vanilla;
        world.Tick();
        Check.Equal(Untouched, world.State, "all or nothing");
        world.Tick();
        Check.Equal(Untouched, world.State, "not tried again");
        var state = world.System.Groups.Single(group => group.Group.Key == "EyeOfCthulhu");
        Check.Equal(AiOwner.Auto, state.Applied, "applied");
        Check.Equal(ChoiceReason.CannotControl, state.Wanted.Reason, "reason");
        Check.True(state.Wanted.Problem.Contains("no second hook"), state.Wanted.Problem);
    }

    public static void Leaving_a_world_restores_everything()
    {
        var world = new World();
        world.Config.EyeOfCthulhu = BossChoice.Vanilla;
        world.Tick();
        Check.Equal("Calamity[EyeOfCthulhu]2 Infernum[EyeOfCthulhu]2 Overhaul[EyeOfCthulhu]2", world.State, "in the world");
        world.System.OnWorldUnload();
        Check.Equal("Calamity[]2 Infernum[]2 Overhaul[]2", world.State, "the hooks wait for the main thread");
        Check.Equal("Auto", world.Mod.Call("Applied", "EyeOfCthulhu"), "applied");
        world.System.Unload();
        Check.Equal(Untouched, world.State, "unloaded");
    }

    public static void A_client_does_not_decide_and_Mechdusas_seeds_change_nothing()
    {
        var world = new World();
        world.Config.EyeOfCthulhu = world.Config.SkeletronPrime = BossChoice.Vanilla;
        try
        {
            Main.netMode = NetmodeID.MultiplayerClient;
            world.Tick();
            Check.Equal(Untouched, world.State, "on a client");
            Main.netMode = NetmodeID.SinglePlayer;
            foreach (var (remix, good) in new[] { (true, false), (false, true), (true, true) })
            {
                (Main.remixWorld, Main.getGoodWorld) = (remix, good);
                world.Tick();
                Check.Equal("Vanilla", world.Mod.Call("Applied", "SkeletronPrime"), "Skeletron Prime");
                Check.Equal("Vanilla", world.Mod.Call("Applied", "EyeOfCthulhu"), "Eye of Cthulhu");
            }
        }
        finally
        {
            Main.netMode = NetmodeID.SinglePlayer;
            Main.remixWorld = Main.getGoodWorld = false;
        }
    }

    public static void Unknown_calls_return_null()
    {
        var mod = new World().Mod;
        Check.Equal(null, mod.Call(), "nothing");
        Check.Equal(null, mod.Call("Applied"), "no boss");
        Check.Equal(null, mod.Call("Applied", "Nobody"), "unknown boss");
        Check.Equal(null, mod.Call("Applied", 4), "a number");
        Check.Equal(null, mod.Call("Other", "SkeletronPrime"), "unknown call");
    }

    /// <summary>Which of the mods leave this NPC alone.</summary>
    static string HandsOff(World world, int type) => string.Join(" ", new[] { world.Calamity, world.Infernum, world.Overhaul }.Where(mod => mod.HandsOff(type)).Select(mod => mod.Owner));

    internal static void Spawn(int slot, int type) => (Main.npc[slot].type, Main.npc[slot].active) = (type, true);

    public static void One_default_for_all_and_exceptions_for_single_bosses()
    {
        var world = new World();
        world.Config.Default = AiOwner.Infernum;
        world.Config.EyeOfCthulhu = BossChoice.Vanilla;
        world.Config.SkeletronPrime = BossChoice.Auto;
        world.Config.DesertScourge = CalamityBossChoice.Calamity;
        world.Tick();
        foreach (var group in BossTable.All)
        {
            string expected = group.Key switch { "EyeOfCthulhu" => "Vanilla", "SkeletronPrime" => "Auto", "DesertScourge" => "Calamity", "Mechdusa" => "Auto", _ => "Infernum" };
            Check.Equal(expected, world.Mod.Call("Applied", group.Key), group.Key);
        }

        world.Config.Default = AiOwner.Overhaul;
        world.Tick();
        Check.Equal("Overhaul", world.Mod.Call("Applied", "KingSlime"), "King Slime");
        foreach (string key in new[] { "EmpressOfLight", "Yharon" })
        {
            Check.Equal("Auto", world.Mod.Call("Applied", key), key);
            Check.Equal(ChoiceReason.DefaultNotOffered, world.System.Groups.Single(state => state.Group.Key == key).Wanted.Reason, key + " reason");
        }

        world.Config.Default = AiOwner.Auto;
        (world.Config.EyeOfCthulhu, world.Config.DesertScourge) = (BossChoice.UseDefault, CalamityBossChoice.UseDefault);
        Check.True(world.Config.IsAllAuto, "all on Auto");
        world.Tick();
        Check.Equal(Untouched, world.State, "mods");
    }

    public static void Every_boss_can_be_chosen_and_given_back()
    {
        foreach (var group in Bosses.Single)
        {
            foreach (var owner in group.Offered)
            {
                var world = new World();
                // As another mod would do it: without telling us.
                var field = typeof(ChoiceConfig).GetField(group.Key);
                field.SetValue(world.Config, Enum.Parse(field.FieldType, owner.ToString()));
                world.Tick();
                string blocks = string.Join(" ", new[] { AiOwner.Calamity, AiOwner.Infernum, AiOwner.Overhaul }.Where(mod => ChoicePolicy.Blocks(owner, mod) || (group.Key, owner, mod) == ("BrainOfCthulhu", AiOwner.Overhaul, AiOwner.Calamity)));
                Check.Equal(owner.ToString(), world.Mod.Call("Applied", group.Key), $"{group.Key} with {owner}");
                foreach (var state in world.System.Groups.Where(state => !state.Group.IsMechdusa))
                {
                    foreach (int type in state.Group.NpcTypes)
                        Check.Equal(state.Group.Key == group.Key ? blocks : "", HandsOff(world, type), $"NPC {type} of {state.Group.Key} when {group.Key} has {owner}");
                }
                field.SetValue(world.Config, Enum.Parse(field.FieldType, "Auto"));
                world.Tick();
                Check.Equal(Untouched, world.State, $"{group.Key} back from {owner}");
            }
        }
    }

    /// <summary>With the AI of Overhaul, Calamity only takes its own AI off the Brain of Cthulhu. Where that fails, the choice is as good as before.</summary>
    public static void Calamity_only_loses_its_AI_for_the_Brain_of_Cthulhu()
    {
        foreach (bool breaks in new[] { false, true })
        {
            var world = new World();
            world.Calamity.Breaks = breaks;
            foreach (var (choice, isGone, isOnlyItsAI) in new[] { (BossChoice.Overhaul, true, true), (BossChoice.Calamity, false, false), (BossChoice.Infernum, false, false), (BossChoice.Auto, false, false) })
            {
                world.Config.BrainOfCthulhu = choice;
                world.Tick();
                // Whoever cannot control Calamity cannot have its AI either, as after any other choice.
                Check.Equal(breaks && choice == BossChoice.Calamity ? "Auto" : choice.ToString(), world.Mod.Call("Applied", "BrainOfCthulhu"), "the choice");
                foreach (int type in new[] { NPCID.BrainofCthulhu, NPCID.Creeper })
                    Check.Equal((isGone && !breaks, isOnlyItsAI && !breaks), (world.Calamity.HandsOff(type), world.Calamity.OnlyLosesItsAI(type)), $"{type} with {choice}, {breaks}");
            }
            Check.Equal(Untouched, world.State, "on Auto");
        }
    }

    public static void Shared_NPCs_follow_only_during_the_fight()
    {
        var world = new World();
        Spawn(1, NPCID.BlueSlime);
        world.Config.KingSlime = BossChoice.Infernum;
        world.Tick();
        Check.Equal("Infernum", world.Mod.Call("Applied", "KingSlime"), "a slime in the world does not hold it back");
        Check.Equal("", HandsOff(world, NPCID.BlueSlime), "before the fight");
        Spawn(2, NPCID.KingSlime);
        world.Tick();
        Check.Equal("Overhaul", HandsOff(world, NPCID.BlueSlime), "in the fight");
        // During the fight the choice changes, but not the fight.
        world.Config.KingSlime = BossChoice.Auto;
        world.Tick();
        Check.Equal("Overhaul", HandsOff(world, NPCID.BlueSlime), "until its end");
        Main.npc[2].active = false;
        world.Tick();
        Check.Equal(Untouched, world.State, "after it, with the slime still there");
    }

    public static void Hits_by_projectiles_follow_only_during_the_fight()
    {
        var world = new World();
        world.Config.Twins = BossChoice.Vanilla;
        world.Tick();
        Check.True(!world.Calamity.LetsHit(ProjectileID.EyeFire), "before the fight");
        Spawn(1, NPCID.Spazmatism);
        world.Tick();
        Check.True(world.Calamity.LetsHit(ProjectileID.EyeFire) && !world.Calamity.LetsHit(ProjectileID.ThornBall), "in the fight");
        Main.npc[1].active = false;
        world.Tick();
        Check.True(!world.Calamity.LetsHit(ProjectileID.EyeFire), "after it");
    }

    public static void What_a_boss_calls_in_its_first_update_follows_too()
    {
        var world = new World();
        world.Config.Cryogen = CalamityBossChoice.Calamity;
        world.Tick();
        int cryogen = world.System.Groups.Single(state => state.Group.Key == "Cryogen").Group.NpcTypes[0];
        Spawn(2, NPCID.IceGolem);
        world.System.HasCome(Main.npc[2]);
        Check.Equal("", HandsOff(world, NPCID.IceGolem), "a golem without a boss");
        Spawn(1, cryogen);
        world.System.HasCome(Main.npc[1]);
        Check.Equal("Infernum Overhaul", HandsOff(world, NPCID.IceGolem), "before the next update");
        world.Tick();
        Check.Equal("Infernum Overhaul", HandsOff(world, NPCID.IceGolem), "and in it");
        Main.npc[1].active = false;
        world.Tick();
        Check.Equal("", HandsOff(world, NPCID.IceGolem), "after the fight");

        world.Config.Cryogen = CalamityBossChoice.Auto;
        world.Tick();
        Spawn(1, cryogen);
        world.System.HasCome(Main.npc[1]);
        Check.Equal(Untouched, world.State, "on Auto");
    }

    public static void Shared_NPCs_that_one_mod_keeps_are_given_back_to_all()
    {
        var world = new World();
        world.Infernum.Keeps = "KingSlime (shared)";
        world.Config.KingSlime = BossChoice.Vanilla;
        world.Tick();
        Spawn(1, NPCID.KingSlime);
        world.Tick();
        world.Tick();
        Check.Equal("", HandsOff(world, NPCID.BlueSlime), "the slimes");
        Check.Equal("Calamity Infernum Overhaul", HandsOff(world, NPCID.KingSlime), "the boss, until the end of the fight");
        Main.npc[1].active = false;
        world.Tick();
        Check.Equal("Auto", world.Mod.Call("Applied", "KingSlime"), "after the fight");
        Check.Equal(ChoiceReason.CannotControl, world.System.Groups.Single(state => state.Group.Key == "KingSlime").Wanted.Reason, "reason");
        Check.Equal("", HandsOff(world, NPCID.KingSlime), "nothing is left");
    }

    public static void A_type_of_two_bosses_is_given_back_after_the_second()
    {
        var world = new World();
        world.Config.DukeFishron = BossChoice.Vanilla;
        world.Config.Leviathan = CalamityBossChoice.Calamity;
        world.Tick();
        Spawn(1, NPCID.DukeFishron);
        Spawn(2, Bosses.CalamityTypes["Leviathan"]);
        world.Tick();
        Check.Equal("Calamity Infernum Overhaul", HandsOff(world, NPCID.DetonatingBubble), "both");
        Main.npc[1].active = false;
        world.Tick();
        Check.Equal("Infernum Overhaul", HandsOff(world, NPCID.DetonatingBubble), "only the Leviathan");
        Main.npc[2].active = false;
        world.Tick();
        Check.Equal("", HandsOff(world, NPCID.DetonatingBubble), "none");
    }

    // Each mod keeps its hands off as long as one of the two bosses wants that. So the common enemies of the other boss can lose the
    // AI that was chosen for it, but only until the first boss is gone.
    public static void Two_fights_at_once_with_different_choices()
    {
        int pairs = 0;
        for (int i = 0; i < BossTable.All.Length; i++)
        {
            for (int j = i + 1; j < BossTable.All.Length; j++)
            {
                var (one, two) = (Bosses.Resolved(BossTable.All[i].Key), Bosses.Resolved(BossTable.All[j].Key));
                int[] common = [.. one.Shared.Intersect(two.Shared)];
                if (common.Length == 0)
                    continue;
                pairs++;
                foreach (var first in one.Offered)
                {
                    foreach (var second in two.Offered)
                    {
                        Try(one, first, two, second, common);
                        Try(two, second, one, first, common);
                    }
                }
            }
        }
        Check.Equal(2, pairs, "pairs with common enemies: Duke Fishron and the Leviathan, the Lunatic Cultist and the Primordial Wyrm");

        // The first one goes first.
        static void Try(BossGroup one, AiOwner first, BossGroup two, AiOwner second, int[] common)
        {
            string what = $"{one.Key} {first}, {two.Key} {second}: ";
            var world = new World();
            Set(one.Key, first);
            Set(two.Key, second);
            world.Tick();
            All("", "without a fight");
            Spawn(1, one.NpcTypes[0]);
            Spawn(2, two.NpcTypes[0]);
            world.Tick();
            All(Blocks(first, second), "both");
            Check.Equal(Blocks(first), HandsOff(world, one.NpcTypes[0]), what + "the first boss itself");
            Check.Equal(Blocks(second), HandsOff(world, two.NpcTypes[0]), what + "the second boss itself");
            Main.npc[1].active = false;
            world.Tick();
            All(Blocks(second), "only the second");
            Main.npc[2].active = false;
            world.Tick();
            All("", "none");
            Set(one.Key, AiOwner.Auto);
            Set(two.Key, AiOwner.Auto);
            world.Tick();
            Check.Equal(Untouched, world.State, what + "given back");

            void Set(string key, AiOwner owner)
            {
                var field = typeof(ChoiceConfig).GetField(key);
                field.SetValue(world.Config, Enum.Parse(field.FieldType, owner.ToString()));
            }

            void All(string expected, string when)
            {
                foreach (int type in common)
                    Check.Equal(expected, HandsOff(world, type), $"{what}{type}, {when}");
            }
        }

        static string Blocks(params AiOwner[] owners) =>
            string.Join(" ", new[] { AiOwner.Calamity, AiOwner.Infernum, AiOwner.Overhaul }.Where(mod => owners.Any(owner => ChoicePolicy.Blocks(owner, mod))));
    }

    internal static readonly string[] Waiting = [.. BossTable.All.Where(group => group.WaitsWhileZero != null).Select(group => group.Key)];

    static string Applied(World world, string key) => (string)world.Mod.Call("Applied", key);

    internal static void Choose(World world, string key, CalamityBossChoice choice) => typeof(ChoiceConfig).GetField(key).SetValue(world.Config, choice);

    /// <summary>The boss in place 3, and in 4 and 5 two parts of its body when it has any.</summary>
    internal static void SpawnWaiting(string key)
    {
        var group = Bosses.Resolved(key);
        for (int i = 3; i < 6; i++)
            Main.npc[i] = new NPC { whoAmI = i };
        Spawn(3, group.NpcTypes[0]);
        // Everything else can have any number.
        for (int i = 0; i < 4; i++)
            Main.npc[3].ai[i] = i == group.WaitsWhileZero ? 0 : 7;
        if (key != "StormWeaver")
            return;
        for (int i = 1; i < 3; i++)
        {
            Spawn(3 + i, group.NpcTypes[i]);
            Main.npc[3 + i].realLife = 3;
            Main.npc[3 + i].ai[1] = 3;
        }
    }

    static string Places() => string.Join(" ", Main.npc.Where(npc => npc.active).Select(npc => npc.whoAmI));

    public static void One_that_only_waits_leaves_when_Calamity_is_chosen()
    {
        foreach (string key in Waiting)
        {
            string all = key == "StormWeaver" ? "3 4 5" : "3";
            foreach (var (from, to, leaves) in new[]
            {
                (CalamityBossChoice.Infernum, CalamityBossChoice.Calamity, true), (CalamityBossChoice.Auto, CalamityBossChoice.Calamity, true),
                // The same AI as before.
                (CalamityBossChoice.Infernum, CalamityBossChoice.Auto, false), (CalamityBossChoice.Auto, CalamityBossChoice.Infernum, false),
            })
            {
                string what = $"{key} from {from} to {to}: ";
                var world = new World();
                Choose(world, key, from);
                world.Tick();
                SpawnWaiting(key);
                Spawn(9, NPCID.Bunny);
                world.Tick();
                Check.Equal(all + " 9", Places(), what + "before");
                Choose(world, key, to);
                world.Tick();
                Check.Equal(leaves ? "9" : all + " 9", Places(), what + "after");
                Check.Equal(leaves ? all : "", string.Join(" ", world.Infernum.Left), what + "Calamity's places");
                Check.Equal((leaves ? to : from).ToString(), Applied(world, key), what + "in the same tick");
            }
        }
    }

    public static void One_that_fights_stays_and_holds_the_choice_back()
    {
        foreach (string key in Waiting)
        {
            var group = Bosses.Resolved(key);
            void Expect(bool stays, string when, Action<World> change)
            {
                var world = new World();
                Choose(world, key, CalamityBossChoice.Infernum);
                world.Tick();
                SpawnWaiting(key);
                change(world);
                string before = Places();
                Choose(world, key, CalamityBossChoice.Calamity);
                world.Tick();
                Check.Equal(stays ? before : "", Places(), $"{key}: {when}");
                Check.Equal(stays ? "Infernum" : "Calamity", Applied(world, key), $"{key}, applied: {when}");
            }

            Expect(false, "it waits", _ => { });
            Expect(true, "it fights", _ => Main.npc[3].ai[group.WaitsWhileZero.Value] = 1);
            Expect(true, "a second one fights", _ =>
            {
                Spawn(6, group.NpcTypes[0]);
                Main.npc[6].ai[group.WaitsWhileZero.Value] = 1;
            });
            Expect(true, "something else of it is there, such as Dark Energy", _ =>
            {
                Main.npc[6] = new NPC { whoAmI = 6 };
                Spawn(6, group.NpcTypes[1]);
            });
            Expect(true, "a part of a boss that is gone", _ =>
            {
                Main.npc[6] = new NPC { whoAmI = 6 };
                Spawn(6, group.NpcTypes[1]);
                Main.npc[6].realLife = 8;
            });
            Expect(true, "the Boss Rush", world => world.Infernum.BossRush = true);
            Expect(true, "Infernum's mode was turned off, so Calamity's AI goes on", world => world.Infernum.ModeOff = true);
        }
    }

    public static void Without_Infernum_nobody_waits()
    {
        foreach (string key in Waiting)
        {
            // The same numbers mean something else in Calamity's AI.
            var world = new World();
            Choose(world, key, CalamityBossChoice.Calamity);
            world.Tick();
            SpawnWaiting(key);
            string before = Places();
            Choose(world, key, CalamityBossChoice.Infernum);
            world.Tick();
            Check.Equal(before + " Calamity", $"{Places()} {Applied(world, key)}", key + " with Calamity's AI");

            world = new World();
            world.Infernum.ModeOff = true;
            SpawnWaiting(key);
            Choose(world, key, CalamityBossChoice.Calamity);
            world.Tick();
            Check.Equal(before + " Auto", $"{Places()} {Applied(world, key)}", key + " on Auto without Infernum's mode");
        }
    }

    public static void One_that_waits_stays_as_long_as_its_choice_does()
    {
        foreach (string key in Waiting)
        {
            var world = new World();
            SpawnWaiting(key);
            string before = Places();
            world.Tick();
            Check.Equal($"{before} {Untouched}", $"{Places()} {world.State}", key + " when everything is on Auto");
            world.Config.EyeOfCthulhu = BossChoice.Vanilla;
            world.Tick();
            Check.Equal(before, Places(), key + " when another boss changes");
        }
    }

    public static void The_Lacewing_follows_the_Empress_but_holds_nothing_back()
    {
        var world = new World();
        Spawn(1, NPCID.EmpressButterfly);
        world.Config.EmpressOfLight = BossChoice.Calamity;
        world.Tick();
        Check.Equal("Infernum Overhaul", HandsOff(world, NPCID.EmpressButterfly), "chosen, without a fight");
        world.Config.EmpressOfLight = BossChoice.Infernum;
        world.Tick();
        Check.Equal("Overhaul", HandsOff(world, NPCID.EmpressButterfly), "changed while it is alive");
    }

    public static void A_trail_that_a_mod_has_changed_is_put_back_with_the_next_choice()
    {
        var (lengths, modes) = (NPCID.Sets.TrailCacheLength, NPCID.Sets.TrailingMode);
        var (length, mode, other) = (lengths[NPCID.Retinazer], modes[NPCID.Retinazer], lengths[NPCID.Plantera]);
        var world = new World();
        world.System.OnWorldLoad();
        try
        {
            // What Infernum does while it draws them.
            void Fight() => (lengths[NPCID.Retinazer], modes[NPCID.Retinazer], lengths[NPCID.Plantera]) = (length + 3, mode + 1, other + 3);

            Fight();
            world.Tick();
            Check.Equal((length + 3, mode + 1), (lengths[NPCID.Retinazer], modes[NPCID.Retinazer]), "Auto touches nothing");

            world.System.OnWorldLoad();
            world.Config.Twins = BossChoice.Calamity;
            (Main.npc[5].type, Main.npc[5].active) = (NPCID.Spazmatism, true);
            world.Tick();
            Check.Equal(length + 3, lengths[NPCID.Retinazer], "during a fight");
            Main.npc[5].active = false;
            world.Tick();
            Check.Equal((length, mode, other + 3), (lengths[NPCID.Retinazer], modes[NPCID.Retinazer], lengths[NPCID.Plantera]), "Calamity instead");

            Fight();
            world.Config.Twins = BossChoice.Auto;
            world.Tick();
            Check.Equal((length, mode), (lengths[NPCID.Retinazer], modes[NPCID.Retinazer]), "Auto again");
        }
        finally
        {
            (lengths[NPCID.Retinazer], modes[NPCID.Retinazer], lengths[NPCID.Plantera]) = (length, mode, other);
        }
    }

    public static void Leaving_in_a_fight_gives_back_the_shared_ones_too()
    {
        var world = new World();
        world.Config.QueenBee = BossChoice.Vanilla;
        Spawn(1, NPCID.QueenBee);
        world.Tick();
        Main.npc[1].active = false;
        world.Tick();
        Spawn(1, NPCID.QueenBee);
        world.Tick();
        Check.Equal("Calamity Infernum Overhaul", HandsOff(world, NPCID.Bee), "in the fight");
        world.System.OnWorldUnload();
        Check.Equal("", HandsOff(world, NPCID.Bee) + HandsOff(world, NPCID.QueenBee), "after leaving");
        world.System.Unload();
        Check.Equal(Untouched, world.State, "unloaded");
    }
}
