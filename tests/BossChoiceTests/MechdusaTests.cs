using System;
using System.Collections.Generic;
using System.Linq;
using BossAIChoice;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;

namespace BossChoiceTests;

/// <summary>Mechdusa has the NPCs of three bosses. Her choice may only count for those that come together with her.</summary>
static class MechdusaTests
{
    static readonly string[] Parts = ["Twins", "Destroyer", "SkeletronPrime"];
    static readonly int[] Joined = [NPCID.SkeletronPrime, NPCID.Retinazer, NPCID.Spazmatism, NPCID.TheDestroyer, NPCID.Probe];

    /// <summary>In a zenith world, with Calamity's setting for life if there is one.</summary>
    static void InZenith(Action<SystemTests.World> test, float? boost = null)
    {
        var world = new SystemTests.World(life: boost is { } percent ? new LifeMembers { Boost = () => percent, SetBoost = value => percent = value, IsScaledToo = _ => true } : null);
        // As in the game: Infernum turns its mode off there.
        world.Infernum.ModeOff = true;
        Main.remixWorld = Main.getGoodWorld = true;
        try
        {
            test(world);
        }
        finally
        {
            Main.remixWorld = Main.getGoodWorld = false;
            Main.netMode = NetmodeID.SinglePlayer;
            InstalledModTests.ClearNpcs();
            world.System.Unload();
        }
    }

    static GroupState State(SystemTests.World world, string key) => world.System.Groups.Single(state => state.Group.Key == key);

    static string Applied(SystemTests.World world) => string.Join(" ", Parts.Append("Mechdusa").Select(key => world.Mod.Call("Applied", key)));

    static string HandsOff(SystemTests.World world, int type) => string.Join(" ", new[] { world.Calamity, world.Infernum, world.Overhaul }.Where(mod => mod.HandsOff(type)).Select(mod => mod.Owner));

    /// <summary>What the game does when she comes.</summary>
    /// <param name="seen">Called before the first of her parts spawns.</param>
    static bool Call(SystemTests.World world, Action seen = null, bool comes = true) => world.System.SpawnMechQueen(_ =>
    {
        seen?.Invoke();
        for (int i = 0; comes && i < Joined.Length; i++)
            SystemTests.Spawn(20 + i, Joined[i]);
        return comes;
    }, 0);

    static void Kill(params int[] types)
    {
        foreach (var npc in Main.npc.Where(npc => types.Contains(npc.type)))
            npc.active = false;
    }

    static void ChooseAll(SystemTests.World world)
    {
        world.Config.Mechdusa = MechdusaChoice.Vanilla;
        (world.Config.Twins, world.Config.Destroyer, world.Config.SkeletronPrime) = (BossChoice.Overhaul, BossChoice.Calamity, BossChoice.UseDefault);
    }

    public static void Her_choice_never_counts_for_a_single_boss() => InZenith(world =>
    {
        ChooseAll(world);
        for (int i = 0; i < 3; i++)
            world.Tick();
        Check.Equal("Overhaul Calamity Auto Auto", Applied(world), "nobody is here");
        Check.True(State(world, "Mechdusa").IsPending, "hers waits for her");
        SystemTests.Spawn(1, NPCID.TheDestroyer);
        world.Tick();
        Check.Equal("Infernum Overhaul", HandsOff(world, NPCID.TheDestroyer), "a single Destroyer has Calamity's AI");
        Check.Equal("", HandsOff(world, NPCID.SkeletronPrime), "a single Skeletron Prime is on Auto");
        Check.Equal(false, Call(world, comes: false), "she does not come when one of them is here");
        Check.Equal("Overhaul Calamity Auto Auto", Applied(world), "and nothing changes");
    });

    public static void Her_choice_is_in_force_before_her_first_part_spawns() => InZenith(world =>
    {
        ChooseAll(world);
        world.Tick();
        // Left from a Destroyer before. It must not hold her choice back.
        SystemTests.Spawn(1, NPCID.Probe);
        string seen = null;
        Check.True(Call(world, () => seen = $"{Applied(world)}, {string.Join(", ", Joined.Select(type => HandsOff(world, type)).Distinct())}"), "she comes");
        Check.Equal("Auto Auto Auto Vanilla, Calamity Infernum Overhaul", seen, "before she spawns");
        world.Tick();
        Check.Equal("Auto Auto Auto Vanilla", Applied(world), "in the fight");
        Check.True(world.Calamity.LetsHit(ProjectileID.EyeFire), "what the Twins shoot");
        foreach (string key in Parts.Take(2))
            Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.PartOfMechdusa), State(world, key).Wanted, key);
        Check.Equal(default, State(world, "SkeletronPrime").Wanted, "one on Auto needs no reason");
    });

    public static void The_choice_stays_until_the_last_probe_is_gone() => InZenith(world =>
    {
        ChooseAll(world);
        world.Tick();
        Call(world);
        world.Tick();
        Kill(NPCID.SkeletronPrime);
        world.Config.Mechdusa = MechdusaChoice.Calamity;
        world.Tick();
        Check.Equal("Auto Auto Auto Vanilla", Applied(world), "Skeletron Prime is dead, and she is not whole any more");
        Kill(NPCID.Retinazer, NPCID.Spazmatism);
        world.Tick();
        Check.Equal("Auto Auto Auto Vanilla", Applied(world), "the Twins are dead");
        Check.Equal("Calamity Infernum Overhaul", HandsOff(world, NPCID.TheDestroyer), "the Destroyer fights on as before");
        Kill(NPCID.TheDestroyer);
        world.Tick();
        Check.Equal("Auto Auto Auto Vanilla", Applied(world), "a probe is left");
        // She can come again now, with the new choice.
        Call(world);
        Check.Equal("Auto Auto Auto Calamity", Applied(world), "the next one");
        Check.Equal("Infernum Overhaul", HandsOff(world, NPCID.TheDestroyer), "the next Destroyer");
        Kill(Joined);
        world.Tick();
        Check.Equal("Overhaul Calamity Auto Auto", Applied(world), "after the fight");
        world.Tick();
        Check.Equal(ChoiceReason.None, State(world, "Twins").Wanted.Reason, "no reason is left");

        world.Config.Twins = world.Config.Destroyer = BossChoice.Auto;
        world.Config.Mechdusa = MechdusaChoice.Auto;
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[]0", world.State, "all back on Auto");
    });

    public static void On_Auto_she_is_as_without_us_whatever_her_parts_have() => InZenith(world =>
    {
        ChooseAll(world);
        world.Config.Mechdusa = MechdusaChoice.Auto;
        world.Tick();
        string seen = null;
        Call(world, () => seen = string.Concat(Joined.Select(type => HandsOff(world, type))));
        Check.Equal("", seen, "nobody is blocked");
        // The settings alone would not say that there is anything left to do.
        world.Config.Twins = world.Config.Destroyer = BossChoice.Auto;
        world.Tick();
        world.Config.Destroyer = BossChoice.Vanilla;
        Kill(NPCID.SkeletronPrime, NPCID.Retinazer, NPCID.Spazmatism);
        world.Config.Twins = BossChoice.Vanilla;
        world.Tick();
        Check.Equal("Auto Auto Auto Auto", Applied(world), "in the fight");
        Kill(Joined);
        world.Tick();
        Check.Equal("Vanilla Vanilla Auto Auto", Applied(world), "after it");
    });

    public static void When_she_does_not_come_everything_goes_back() => InZenith(world =>
    {
        ChooseAll(world);
        world.Life.Destroyer = 3;
        world.Life.Mechdusa = 7;
        world.Tick();
        // Still alive, so the loop could not give the Destroyer his choice back.
        SystemTests.Spawn(1, NPCID.Probe);
        world.Config.Destroyer = BossChoice.Vanilla;
        string before = world.State;
        Check.Equal(false, Call(world, () => Check.Equal("Auto Auto Auto Vanilla", Applied(world), "while she is asked"), comes: false), "another mod says no");
        Check.Equal("Overhaul Calamity Auto Auto", Applied(world), "as before");
        Check.Equal((3f, null), (State(world, "Destroyer").LifeFactor, State(world, "Mechdusa").LifeFactor), "life");
        Check.Equal(ChoiceReason.None, State(world, "Destroyer").Wanted.Reason, "no reason is left");
        world.Tick();
        Check.Equal(before, world.State, "and the probe still holds the new choice back");
    }, boost: 0);

    public static void All_or_nothing_also_for_her() => InZenith(world =>
    {
        ChooseAll(world);
        world.Tick();
        world.Overhaul.Keeps = "Mechdusa";
        Call(world);
        Check.Equal("Auto Auto Auto Auto", Applied(world), "one mod does not let go");
        Check.Equal("", string.Concat(Joined.Select(type => HandsOff(world, type))), "so none does");
        world.Tick();
        Check.Equal("Auto Auto Auto Auto", Applied(world), "her parts wait for the end");
    });

    public static void Only_worlds_that_have_her_explain_or_wait() => InZenith(world =>
    {
        foreach (var (remix, good) in new[] { (false, false), (true, false), (false, true) })
        {
            (Main.remixWorld, Main.getGoodWorld) = (remix, good);
            world.Config.Default = AiOwner.Auto;
            ChooseAll(world);
            world.Life.Mechdusa = 5;
            world.Tick();
            var state = State(world, "Mechdusa");
            Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.OnlyInZenithWorlds), state.Wanted, "her own choice");
            Check.True(!state.IsPending && !state.IsLifePending, "never pending");
            Check.Equal("Overhaul Calamity Auto Auto", Applied(world), "her parts are ordinary bosses");
            world.Config.Default = AiOwner.Vanilla;
            world.Config.Mechdusa = MechdusaChoice.UseDefault;
            world.Tick();
            Check.Equal(default, state.Wanted, "a default is not about her");
            Check.Equal("Overhaul Calamity Vanilla Auto", Applied(world), "but about her parts");
        }
        // The game asks for one seed only, so another mod could call her there.
        Call(world, () => Check.Equal("Auto Auto Auto Auto", Applied(world), "in a world with one seed"));
    }, boost: 0);

    public static void The_system_lets_the_game_decide_when_she_cannot_come() => InZenith(world =>
    {
        ChooseAll(world);
        world.Tick();
        void Expect(string when) => Call(world, () => Check.Equal("Overhaul Calamity Auto Auto", Applied(world), when), comes: false);
        foreach (int type in new[] { NPCID.SkeletronPrime, NPCID.TheDestroyer, NPCID.Retinazer, NPCID.Spazmatism })
        {
            SystemTests.Spawn(1, type);
            Expect("when one is here: " + type);
            Kill(type);
        }
        Main.netMode = NetmodeID.MultiplayerClient;
        Expect("on a client");
        Main.netMode = NetmodeID.SinglePlayer;
        Main.remixWorld = Main.getGoodWorld = false;
        Expect("in another world");
    });

    public static void Leaving_the_world_ends_it() => InZenith(world =>
    {
        ChooseAll(world);
        world.Tick();
        Call(world);
        world.System.OnWorldUnload();
        InstalledModTests.ClearNpcs();
        world.Tick();
        Check.Equal("Overhaul Calamity Auto Auto", Applied(world), "the next world");
    });

    public static void Her_parts_get_her_life() => InZenith(world =>
    {
        ChooseAll(world);
        world.Life.Mechdusa = 7;
        world.Life.Destroyer = 3;
        world.Life.Vanilla = 2;
        world.Tick();
        float? Of(int type) => (float?)typeof(ChoiceSystem).GetMethod("LifeFactorOf", InstalledModTests.Any).Invoke(world.System, [type]);
        bool IsNeeded() => ((BossLife)typeof(ChoiceSystem).GetField("_life", InstalledModTests.Any).GetValue(world.System)).IsNeeded;
        Check.Equal((3f, null), (Of(NPCID.TheDestroyer), Of(NPCID.SkeletronPrime)), "single bosses");
        Call(world, () => Check.True(IsNeeded() && Joined.All(type => Of(type) == 7), "before she spawns"));
        world.Life.Mechdusa = 0;
        world.Tick();
        Check.True(Joined.All(type => Of(type) == 7), "in the fight");
        Kill(Joined);
        world.Tick();
        Check.Equal((3f, null), (Of(NPCID.TheDestroyer), Of(NPCID.SkeletronPrime)), "single bosses again");
        Call(world);
        Check.True(Joined.All(type => Of(type) == 2), "the number of the AI that she has");
    }, boost: 0);

    public static void A_mod_that_cannot_let_go_of_one_part_keeps_all_of_her()
    {
        var on = new ModFacts(Present: true, Problem: null, ModeActive: true);
        foreach (string part in Parts)
        {
            var world = new WorldFacts(true, on with { ProblemWith = new Dictionary<string, string> { [part] = "gone" } }, on, on);
            Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.CannotControl, "gone"), ChoicePolicy.Decide(Bosses.Resolved("Mechdusa"), AiOwner.Vanilla, world), part);
            Check.Equal(new Decision(AiOwner.Calamity), ChoicePolicy.Decide(Bosses.Resolved("Mechdusa"), AiOwner.Calamity, world), "Calamity's AI needs nothing from Calamity");
        }
    }

    public static void The_group_is_what_her_parts_are()
    {
        var group = Bosses.Of("Mechdusa");
        BossGroup[] parts = [.. Parts.Select(Bosses.Of)];
        Check.Equal(string.Join(" ", parts.SelectMany(part => part.NpcTypes).Order()), string.Join(" ", group.NpcTypes.Order()), "NPCs");
        Check.Equal("125 126 127 128 129 130 131 134 135 136 139", string.Join(" ", group.NpcTypes.Order()), "their numbers");
        Check.Equal(NPCID.SkeletronPrime, group.NpcTypes[0], "the one that carries the others");
        Check.Equal(string.Join(" ", Parts.Order()), string.Join(" ", group.JoinedFrom.Order()), "parts");
        // Something new on a part has to come to her too.
        Check.Equal(0, parts.Sum(part => part.Shared.Length + part.SharedOfCalamity.Length + part.Callers.Length + part.CalamityProjectiles.Length), "lists that she does not take over");
        Check.Equal(string.Join(" ", parts.SelectMany(part => part.HitProjectiles)), string.Join(" ", group.HitProjectiles), "projectiles");
    }

    public static void The_game_still_has_this_door()
    {
        // The game itself cannot run here, so an answer stands in for it.
        var door = typeof(NPC).GetMethod(nameof(NPC.SpawnMechQueen), [typeof(int)]);
        Check.Equal(typeof(bool), door.ReturnType, "says whether she has come");
        InZenith(world =>
        {
            ChooseAll(world);
            world.Tick();
            string seen = null;
            using var game = new Hook(door, (Func<Func<int, bool>, int, bool>)((_, player) =>
            {
                seen = $"{player} {Applied(world)}";
                return true;
            }));
            world.System.WatchForMechdusa();
            Check.True((bool)door.Invoke(null, [3]), "the answer");
            Check.Equal("3 Auto Auto Auto Vanilla", seen, "through the hook");
        });
        Check.Equal(0, InstalledModTests.HooksOn(door), "hooks left");
    }
}
