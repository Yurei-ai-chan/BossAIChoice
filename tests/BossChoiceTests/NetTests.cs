using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BossAIChoice;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.IO;

namespace BossChoiceTests;

/// <summary>What a server tells its clients, and that they do the same and nothing else. Without a connection.</summary>
static class NetTests
{
    const string Untouched = "Calamity[]0 Infernum[]0 Overhaul[]0";
    static readonly int Count = BossTable.All.Length;

    static int Place(string key) => Array.FindIndex(BossTable.All, group => group.Key == key);

    static GroupState State(SystemTests.World world, string key) => world.System.Groups[Place(key)];

    static string Applied(SystemTests.World world, params string[] keys) => string.Join(" ", keys.Select(key => State(world, key).Applied));

    static int Changes(SystemTests.World world) => world.Calamity.Changes + world.Infernum.Changes + world.Overhaul.Changes;

    /// <summary>What a server with these bosses says.</summary>
    static ChoiceSnapshot Say(bool isMechdusaHere = false, params (string Key, AiOwner Applied, bool HasShared, float? Life)[] bosses)
    {
        GroupState[] states = [.. BossTable.All.Select(group => new GroupState(group))];
        foreach (var (key, applied, hasShared, life) in bosses)
        {
            states[Place(key)].Force(applied, life is { } factor ? new LifeDecision(factor, LifeSource.Boss) : default);
            states[Place(key)].HasShared = hasShared;
        }
        return ChoiceSnapshot.Of(states, isMechdusaHere);
    }

    static ChoiceSnapshot Say(string key, AiOwner applied, bool hasShared = false, float? life = null) => Say(false, (key, applied, hasShared, life));

    static byte[] Bytes(Action<BinaryWriter> write)
    {
        var stream = new MemoryStream();
        write(new BinaryWriter(stream));
        return stream.ToArray();
    }

    /// <summary>Reads it with something behind it, that has to be left there.</summary>
    static ChoiceSnapshot Read(byte[] bytes, List<string> ignored = null)
    {
        var stream = new MemoryStream([.. bytes, 1, 2, 3]);
        var snapshot = ChoiceSnapshot.Read(new BinaryReader(stream), Count, text => (ignored ?? throw new Exception(text)).Add(text));
        Check.Equal(bytes.Length, stream.Position, "bytes read");
        return snapshot;
    }

    /// <summary>Runs as a client or a server. Everything that is sent goes on the list, with the number of the client that gets it.</summary>
    static void As(int netMode, Action<SystemTests.World, List<(ChoiceSnapshot Snapshot, int To)>> test, SystemTests.World world = null)
    {
        world ??= new SystemTests.World();
        var sent = new List<(ChoiceSnapshot, int)>();
        world.System.SendPacket = (snapshot, client) => sent.Add((snapshot, client));
        world.System.TellPlayer = state => throw new Exception("told about " + state.Group.Key);
        Main.netMode = netMode;
        try
        {
            test(world, sent);
        }
        finally
        {
            Main.netMode = NetmodeID.SinglePlayer;
            InstalledModTests.ClearNpcs();
            world.System.Unload();
        }
    }

    /// <summary>What is left for the main thread, and only what this test has left there.</summary>
    static void WithMainThread(Action<Action> test)
    {
        var field = typeof(Main).GetField("_mainThreadActions", InstalledModTests.Any);
        object before = field.GetValue(null);
        var queue = new ConcurrentQueue<Action>();
        field.SetValue(null, queue);
        try
        {
            test(() =>
            {
                while (queue.TryDequeue(out var action))
                    action();
            });
        }
        finally
        {
            field.SetValue(null, before);
        }
    }

    public static void A_snapshot_is_the_same_on_the_other_side()
    {
        var empty = ChoiceSnapshot.Empty(Count);
        Check.Equal(2, Bytes(empty.Write).Length, "bytes when nothing is touched");
        Check.Equal(empty, Read(Bytes(empty.Write)), "nothing is touched");
        Check.Equal(empty, Say(), "the same as made from the groups");
        var all = new List<ChoiceSnapshot> { empty, Say(true) };
        foreach (var applied in Enum.GetValues<AiOwner>())
        {
            foreach (var life in new LifeDecision[] { default, new(0.1f, LifeSource.Boss), new(2.5f, LifeSource.CalamitysSetting), new(50, LifeSource.Ai, applied) })
            {
                foreach (bool hasShared in new[] { false, true })
                {
                    GroupState[] states = [.. BossTable.All.Select(group => new GroupState(group))];
                    states[0].Force(applied, life);
                    states[^1].Force(applied, life);
                    states[^1].HasShared = hasShared;
                    var snapshot = ChoiceSnapshot.Of(states, hasShared);
                    var read = Read(Bytes(snapshot.Write));
                    Check.Equal(snapshot, read, $"{applied}, {life}, {hasShared}");
                    Check.Equal(snapshot.GetHashCode(), read.GetHashCode(), "hash code");
                    Check.Equal((new ChoiceSnapshot.Boss(applied, false, life), new ChoiceSnapshot.Boss(applied, hasShared, life), hasShared), (read[0], read[Count - 1], read.IsMechdusaHere), "what it says");
                    all.Add(read);
                }
            }
        }
        // Auto without life and without shared ones is the empty one again.
        Check.Equal(all.Count - 1, all.Distinct().Count(), "different ones");
        // Every boss at once still fits in what a packet can hold.
        Check.True(Bytes(Say(true, [.. BossTable.All.Select(group => (group.Key, AiOwner.Vanilla, true, (float?)3))]).Write).Length == 2 + 9 * Count, "the longest one");
    }

    public static void What_a_snapshot_does_not_know_is_left_out_and_read_to_its_end()
    {
        byte[] known = Bytes(Say("Plantera", AiOwner.Vanilla, true, 3).Write), life = known[5..];
        byte place = (byte)Place("Plantera");
        void Expect(ChoiceSnapshot expected, int left, string what, params byte[][] bosses)
        {
            var ignored = new List<string>();
            Check.Equal(expected, Read([1, (byte)bosses.Length, .. bosses.SelectMany(boss => boss)], ignored), what);
            Check.Equal(left, ignored.Count, what + ", lines for the log");
        }
        var plantera = Say(true, ("Plantera", AiOwner.Vanilla, true, 3));
        byte[] good = known[2..];
        Expect(plantera, 0, "all known", good);
        Expect(plantera, 2, "a boss that is not on the list", [(byte)Count, 1, 3, .. life], good, [255, 1, 0]);
        Expect(plantera, 1, "an unknown AI", [0, 77, 3, .. life], good);
        Expect(plantera, 1, "an unknown source of its life", [0, 1, 2, .. life[..4], 77, 0], good);
        Expect(plantera, 1, "an unknown AI as the source", [0, 1, 2, .. life[..4], 1, 77], good);
        Expect(Say(true), 1, "nothing that is known", [place, 77, 0]);
    }

    public static void A_client_never_decides() => As(NetmodeID.MultiplayerClient, (world, sent) =>
    {
        world.Config.Default = AiOwner.Vanilla;
        world.Life.Vanilla = 3;
        SystemTests.Spawn(1, NPCID.KingSlime);
        world.Tick();
        // The chat command does this, to say why.
        world.System.Decide();
        world.Tick();
        Check.Equal(Untouched, world.State, "with other settings");
        Check.True(world.System.Groups.All(state => state.Applied == AiOwner.Auto && state.Life == default), "nothing is in force");
        Check.Equal((0, 0), (Changes(world), sent.Count), "nothing was tried or sent");

        world.System.Follow(Say("EyeOfCthulhu", AiOwner.Infernum));
        world.System.Decide();
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[EyeOfCthulhu]2", world.State, "only what the server says");
        Check.Equal((1, 0), (Changes(world), sent.Count), "tried and sent");
    });

    public static void A_client_follows_at_once_and_only_once() => As(NetmodeID.MultiplayerClient, (world, _) =>
    {
        // Something of the boss can still be here. The server knows that it is gone.
        SystemTests.Spawn(1, NPCID.EyeofCthulhu);
        world.System.Follow(Say(false, ("EyeOfCthulhu", AiOwner.Vanilla, false, 2), ("Plantera", AiOwner.Infernum, false, null)));
        Check.Equal("Calamity[EyeOfCthulhu]2 Infernum[EyeOfCthulhu]2 Overhaul[EyeOfCthulhu Plantera]2", world.State, "before the next update");
        Check.Equal(2f, State(world, "EyeOfCthulhu").LifeFactor, "life");
        int before = Changes(world);
        void Same() => world.System.Follow(Say(false, ("EyeOfCthulhu", AiOwner.Vanilla, false, 2), ("Plantera", AiOwner.Infernum, false, null)));
        Same();
        world.Tick();
        Same();
        Check.Equal(before, Changes(world), "the same again");

        world.System.Follow(Say(false, ("EyeOfCthulhu", AiOwner.Vanilla, false, 5), ("Plantera", AiOwner.Infernum, false, null)));
        Check.Equal((before, 5f), (Changes(world), State(world, "EyeOfCthulhu").LifeFactor), "only other life");

        world.System.Follow(Say("Plantera", AiOwner.Infernum));
        Check.Equal("Calamity[]2 Infernum[]2 Overhaul[Plantera]2", world.State, "one is back on Auto, and hooks do not go out in the middle of an update");
        Check.Equal(before + 3, Changes(world), "the other one is not touched");
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[Plantera]2", world.State, "after the next update");
        world.System.Follow(Say());
        world.Tick();
        Check.Equal(Untouched, world.State, "all back");
    });

    public static void The_game_hands_over_what_it_has_received()
    {
        byte[] bytes = Bytes(Say("Plantera", AiOwner.Infernum).Write);
        void Receive(Action<BinaryReader> receive, string what)
        {
            var stream = new MemoryStream(bytes);
            receive(new BinaryReader(stream));
            Check.Equal(stream.Length, stream.Position, what + ", bytes read");
        }
        As(NetmodeID.MultiplayerClient, (world, _) =>
        {
            Receive(world.System.NetReceive, "with the world");
            Check.Equal("Infernum", Applied(world, "Plantera"), "with the world");
            world.System.Follow(Say());
            Receive(reader => world.Mod.HandlePacket(reader, 256), "as a packet");
            Check.Equal("Infernum", Applied(world, "Plantera"), "as a packet");
        });
        As(NetmodeID.Server, (world, _) =>
        {
            Receive(reader => world.Mod.HandlePacket(reader, 3), "from a client");
            Check.Equal(Untouched, world.State, "a client cannot tell a server what to do");
        });
    }

    public static void Mechdusa_and_her_parts_never_have_a_choice_together() => As(NetmodeID.MultiplayerClient, (world, _) =>
    {
        // Of each mod, the bosses that it leaves alone, after every single change.
        var seen = new List<string>();
        world.Infernum.Changed = () => seen.Add(string.Join("+", world.Infernum.Blocked.Order()));
        var parts = Say(false, ("Twins", AiOwner.Vanilla, false, null), ("Destroyer", AiOwner.Calamity, false, null));
        var whole = Say(true, ("Mechdusa", AiOwner.Vanilla, true, 7));
        world.System.Follow(parts);
        seen.Clear();
        world.System.Follow(whole);
        Check.Equal("Destroyer, , Mechdusa, Mechdusa+Mechdusa (shared)", string.Join(", ", seen), "she comes");
        Check.Equal("Auto Auto Vanilla", Applied(world, "Twins", "Destroyer", "Mechdusa"), "in the fight");
        seen.Clear();
        world.System.Follow(parts);
        Check.Equal("Mechdusa, , Twins, Destroyer+Twins", string.Join(", ", seen), "she is gone");
        Check.Equal("Vanilla Calamity Auto", Applied(world, "Twins", "Destroyer", "Mechdusa"), "after the fight");
    });

    public static void Shared_NPCs_follow_the_server_and_not_the_fight() => As(NetmodeID.MultiplayerClient, (world, _) =>
    {
        world.System.Follow(Say("KingSlime", AiOwner.Infernum));
        SystemTests.Spawn(1, NPCID.KingSlime);
        world.Tick();
        Check.True(!world.Overhaul.HandsOff(NPCID.BlueSlime), "the boss is here, but the server has not said so");
        world.System.Follow(Say("KingSlime", AiOwner.Infernum, hasShared: true));
        Check.True(world.Overhaul.HandsOff(NPCID.BlueSlime) && !world.Infernum.HandsOff(NPCID.BlueSlime), "in the fight");
        world.System.Follow(Say("KingSlime", AiOwner.Calamity, hasShared: true));
        Check.True(world.Overhaul.HandsOff(NPCID.BlueSlime) && world.Infernum.HandsOff(NPCID.BlueSlime), "another choice for the next fight");
        world.System.Follow(Say("KingSlime", AiOwner.Calamity));
        Check.True(!world.Overhaul.HandsOff(NPCID.BlueSlime) && world.Overhaul.HandsOff(NPCID.KingSlime), "after the fight");
    });

    public static void A_client_that_cannot_follow_says_so_once() => As(NetmodeID.MultiplayerClient, (world, _) =>
    {
        var told = new List<string>();
        world.System.TellPlayer = state => told.Add(state.Group.Key);
        world.Infernum.Keeps = "Plantera";
        world.System.Follow(Say(false, ("Plantera", AiOwner.Vanilla, false, 3), ("EyeOfCthulhu", AiOwner.Infernum, false, null)));
        Check.Equal("Calamity[]2 Infernum[]2 Overhaul[EyeOfCthulhu]2", world.State, "all or nothing for this one, and the others follow");
        Check.Equal(("Auto", 3f), (Applied(world, "Plantera"), State(world, "Plantera").LifeFactor), "the life is still that of the server");
        Check.Equal(0, told.Count, "while the player joins there is no chat");
        int before = Changes(world);
        world.Tick();
        world.Tick();
        Check.Equal("Plantera", string.Join(" ", told), "in the world");
        world.System.Follow(Say(false, ("Plantera", AiOwner.Vanilla, false, 4), ("EyeOfCthulhu", AiOwner.Infernum, false, null)));
        Check.Equal((before, 4f), (Changes(world), State(world, "Plantera").LifeFactor), "not tried again for new life");

        world.System.Follow(Say("Plantera", AiOwner.Infernum));
        Check.Equal("Infernum", Applied(world, "Plantera"), "a choice that does not need the mod works");
        world.System.Follow(Say("Plantera", AiOwner.Calamity));
        world.Tick();
        Check.Equal("Auto, Plantera", $"{Applied(world, "Plantera")}, {string.Join(" ", told)}", "one that does need it, but the player knows");
        world.System.Follow(Say("KingSlime", AiOwner.Vanilla));
        world.Tick();
        Check.Equal("Plantera KingSlime", string.Join(" ", told), "another boss");
    });

    public static void A_client_that_cannot_follow_with_the_shared_NPCs_keeps_the_boss() => As(NetmodeID.MultiplayerClient, (world, _) =>
    {
        var told = new List<string>();
        world.System.TellPlayer = state => told.Add(state.Group.Key);
        world.Infernum.Keeps = "KingSlime (shared)";
        world.System.Follow(Say("KingSlime", AiOwner.Vanilla, hasShared: true));
        Check.True(world.Infernum.HandsOff(NPCID.KingSlime) && !world.Calamity.HandsOff(NPCID.BlueSlime), "all or nothing for the shared ones");
        int before = Changes(world);
        world.System.Follow(Say("KingSlime", AiOwner.Vanilla, hasShared: true, life: 2));
        world.Tick();
        Check.Equal((before, "KingSlime"), (Changes(world), string.Join(" ", told)), "not tried again in this fight, and said once");
    });

    public static void A_server_only_speaks_when_something_has_changed() => As(NetmodeID.Server, (world, sent) =>
    {
        world.Tick();
        world.System.Decide();
        world.Tick();
        Check.Equal(0, sent.Count, "all on Auto");
        Check.Equal(2, Bytes(world.System.NetSend).Length, "with the world, for one who joins");

        world.Config.KingSlime = BossChoice.Vanilla;
        world.Tick();
        world.Tick();
        Check.Equal((1, (Say("KingSlime", AiOwner.Vanilla), -1)), (sent.Count, sent[^1]), "a choice, to all");
        SystemTests.Spawn(1, NPCID.KingSlime);
        world.System.HasCome(Main.npc[1]);
        Check.Equal((2, (Say("KingSlime", AiOwner.Vanilla, hasShared: true), -1)), (sent.Count, sent[^1]), "the fight, at once");
        world.System.HasCome(Main.npc[1]);
        world.Tick();
        world.Tick();
        Check.Equal(2, sent.Count, "only once");
        world.Config.KingSlime = BossChoice.Auto;
        world.Tick();
        Check.Equal(2, sent.Count, "a choice that waits");
        world.System.Tell(5);
        Check.Equal((3, (Say("KingSlime", AiOwner.Vanilla, hasShared: true), 5)), (sent.Count, sent[^1]), "to one who has joined");
        Check.Equal(sent[^1].Snapshot, Read(Bytes(world.System.NetSend)), "the same as with the world");
        Main.npc[1].active = false;
        world.Tick();
        Check.Equal((4, (Say(), -1)), (sent.Count, sent[^1]), "after it");
        world.Tick();
        Check.Equal((4, Untouched), (sent.Count, world.State), "and then nothing");
    });

    /// <summary>Calamity takes enemies away on both sides. So a client has to know what the server lets stay, before the first of them comes.</summary>
    public static void Server_and_client_keep_the_same_helpers_in_the_Boss_Rush()
    {
        const string InForce = "KingSlime RedSlime", More = "KingSlime RedSlime BlueSlime";
        var said = new List<ChoiceSnapshot>();
        As(NetmodeID.Server, (world, sent) =>
        {
            foreach (var choice in new[] { BossChoice.Calamity, BossChoice.Infernum, BossChoice.Auto })
            {
                world.Config.KingSlime = choice;
                world.Tick();
                Check.Equal(choice == BossChoice.Calamity ? More : InForce, RushTests.Slimes, "on the server with " + choice);
            }
            said.AddRange(sent.Select(packet => packet.Snapshot));
        }, RushTests.NewWorld());
        Check.Equal(3, said.Count, "packets");
        As(NetmodeID.MultiplayerClient, (world, _) =>
        {
            // The settings of a client count for nothing.
            world.Config.KingSlime = BossChoice.Vanilla;
            world.Tick();
            Check.Equal((InForce, 0), (RushTests.Slimes, RushTests.Hooks), "before the server has said anything");
            world.System.Follow(said[0]);
            Check.Equal(More, RushTests.Slimes, "at once");
            world.System.Follow(said[1]);
            Check.Equal(InForce, RushTests.Slimes, "Infernum");
            world.System.Follow(said[2]);
            world.Tick();
            Check.Equal((InForce, 0), (RushTests.Slimes, RushTests.Hooks), "Auto");
        }, RushTests.NewWorld());
        Check.Equal(0, RushTests.Hooks, "hooks after leaving");
    }

    public static void Shared_NPCs_that_the_server_did_not_get_are_not_asked_of_the_clients() => As(NetmodeID.Server, (world, sent) =>
    {
        world.Infernum.Keeps = "KingSlime (shared)";
        world.Config.KingSlime = BossChoice.Vanilla;
        world.Tick();
        SystemTests.Spawn(1, NPCID.KingSlime);
        world.Tick();
        world.Tick();
        Check.Equal((1, Say("KingSlime", AiOwner.Vanilla)), (sent.Count, sent[^1].Snapshot), "said");
    });

    public static void The_clients_know_of_Mechdusa_before_her_first_part_comes()
    {
        Main.remixWorld = Main.getGoodWorld = true;
        try
        {
            As(NetmodeID.Server, (world, sent) =>
            {
                world.Infernum.ModeOff = true;
                (world.Config.Mechdusa, world.Config.Twins) = (MechdusaChoice.Vanilla, BossChoice.Overhaul);
                world.Tick();
                var parts = Say("Twins", AiOwner.Overhaul);
                Check.Equal((1, parts), (sent.Count, sent[^1].Snapshot), "before");
                int during = 0;
                world.System.SpawnMechQueen(_ =>
                {
                    during = sent.Count;
                    return false;
                }, 0);
                Check.Equal((2, Say(true, ("Mechdusa", AiOwner.Vanilla, false, null))), (during, sent[1].Snapshot), "while she comes");
                Check.Equal((3, parts), (sent.Count, sent[2].Snapshot), "when she does not");
                world.Tick();
                Check.Equal(3, sent.Count, "afterwards");
            });
        }
        finally
        {
            Main.remixWorld = Main.getGoodWorld = false;
        }
    }

    /// <summary>What a server sends for one NPC and what a client makes of it, in the order of NPCLoader.WriteExtraAI and ReceiveExtraAI.</summary>
    static string Sync(NPC npc)
    {
        var (sync, bits) = (new LifeSync(), new BitWriter());
        byte[] payload = Bytes(writer => sync.SendExtraAI(npc, bits, writer));
        var stream = new MemoryStream(Bytes(writer =>
        {
            bits.Flush(writer);
            writer.Write(payload);
        }));
        var reader = new BinaryReader(stream);
        var read = new BitReader(reader);
        // What the client has worked out itself.
        var copy = new NPC { type = npc.type, lifeMax = 1000, life = 700 };
        sync.ReceiveExtraAI(copy, read, reader);
        Check.Equal((1, 1, stream.Length), (read.MaxBits, read.BitsRead, stream.Position), "bits written, bits read and bytes read");
        return $"{copy.life}/{copy.lifeMax}";
    }

    public static void The_clients_get_the_life_of_the_server()
    {
        float boost = 0;
        var world = new SystemTests.World(life: new LifeMembers { Boost = () => boost, SetBoost = value => boost = value, IsScaledToo = type => type == NPCID.SkeletronHand });
        As(NetmodeID.Server, (_, _) =>
        {
            string Life(int type, bool active = true) => Sync(new NPC { type = type, active = active, life = 5000, lifeMax = 9000 });
            world.Tick();
            Check.Equal("700/1000", Life(NPCID.EyeofCthulhu), "without any number");
            world.Life.EyeOfCthulhu = 3;
            world.Tick();
            Check.Equal("5000/9000 700/1000", $"{Life(NPCID.EyeofCthulhu)} {Life(NPCID.Bunny)}", "a boss and somebody else");
            Check.Equal("5000/9000 5000/9000", $"{Life(NPCID.BlueSlime)} {Life(NPCID.SkeletronHand)}", "a helper that also lives without its boss, and one that Calamity's setting counts for");
            Check.Equal("0/9000", Life(NPCID.EyeofCthulhu, active: false), "one that has left");
            world.Life.EyeOfCthulhu = 0;
            world.Tick();
            Check.Equal("5000/9000", Life(NPCID.EyeofCthulhu), "one can still be there from before");
            world.System.OnWorldUnload();
            Check.Equal("700/1000", Life(NPCID.EyeofCthulhu), "in the next world");
        }, world);
    }

    public static void A_client_knows_the_factor_but_does_not_multiply()
    {
        float boost = 150;
        var world = new SystemTests.World(life: new LifeMembers { Boost = () => boost, SetBoost = value => boost = value, IsScaledToo = _ => true });
        As(NetmodeID.MultiplayerClient, (_, _) =>
        {
            var life = (BossLife)typeof(ChoiceSystem).GetField("_life", InstalledModTests.Any).GetValue(world.System);
            world.Tick();
            Check.Equal((false, false), (life.IsNeeded, life.IsFollowing), "at first");
            world.System.Follow(Say("CeaselessVoid", AiOwner.Auto, life: 3));
            world.Tick();
            Check.Equal((false, true), (life.IsNeeded, life.IsFollowing), "with a factor");
            Check.Equal(3f, State(world, "CeaselessVoid").LifeFactor, "its factor");
            world.System.Follow(Say());
            Check.Equal((false, false), (life.IsNeeded, life.IsFollowing), "without one again");
        }, world);
    }

    public static void Leaving_a_server_waits_for_the_main_thread() => WithMainThread(run => As(NetmodeID.MultiplayerClient, (world, _) =>
    {
        const string InForce = "Calamity[]0 Infernum[]0 Overhaul[EyeOfCthulhu]2";
        world.System.OnWorldLoad();
        run();
        world.System.Follow(Say("EyeOfCthulhu", AiOwner.Infernum));
        // With "Save & Exit", the game does this first.
        Main.netMode = NetmodeID.SinglePlayer;
        world.System.OnWorldUnload();
        Check.Equal(InForce, world.State, "the main thread can be in the middle of the boss");
        world.Config.KingSlime = BossChoice.Vanilla;
        world.Tick();
        Check.Equal(InForce, world.State, "it does not decide in its last update either");
        run();
        Check.Equal(Untouched, world.State, "then all at once");

        world.System.OnWorldLoad();
        world.Tick();
        Check.Equal("Vanilla", Applied(world, "KingSlime"), "in a world of its own it decides again");
    }));

    public static void What_a_lost_connection_has_left_is_gone_before_the_next_world() => WithMainThread(run => As(NetmodeID.MultiplayerClient, (world, _) =>
    {
        var told = new List<string>();
        world.System.TellPlayer = state => told.Add(state.Group.Key);
        world.Infernum.Keeps = "Plantera";
        world.System.Follow(Say(false, ("EyeOfCthulhu", AiOwner.Infernum, false, null), ("Plantera", AiOwner.Vanilla, false, null)));
        world.System.OnWorldLoad();
        Check.Equal("Calamity[]2 Infernum[]2 Overhaul[]2", world.State, "given back, and the hooks wait for the main thread");
        // The next server can speak before the main thread gets to it.
        world.System.Follow(Say("EyeOfCthulhu", AiOwner.Infernum));
        run();
        world.Tick();
        Check.Equal("Calamity[]0 Infernum[]0 Overhaul[EyeOfCthulhu]2", world.State, "the next server");
        Check.Equal(0, told.Count, "nothing from the world before");
    }));

    public static void The_player_who_joins_hears_it_once() => As(NetmodeID.Server, (_, sent) =>
    {
        var player = new ChoicePlayer();
        typeof(ModType<Player, ModPlayer>).GetProperty("Entity").SetValue(player, new Player { whoAmI = 5 });
        // As NetMessage.SyncConnectedPlayer does it: this player to all, and then all others to them.
        player.SyncPlayer(-1, 5, false);
        Check.Equal((1, 5), (sent.Count, sent[^1].To), "one packet");
        player.SyncPlayer(7, -1, false);
        player.SyncPlayer(-1, 7, false);
        Main.netMode = NetmodeID.MultiplayerClient;
        player.SyncPlayer(-1, 5, true);
        Check.Equal(1, sent.Count, "somebody else joins, and on a client");
    });

    public static void Only_the_host_changes_the_settings() => As(NetmodeID.Server, (world, _) =>
    {
        var file = RuntimeHelpers.GetUninitializedObject(typeof(TmodFile));
        typeof(TmodFile).GetProperty("Name").SetValue(file, "BossAIChoice");
        typeof(Mod).GetProperty("File", InstalledModTests.Any).SetValue(world.Mod, file);
        var before = Netplay.Clients[3];
        Netplay.Clients[3] = new RemoteClient();
        try
        {
            foreach (int player in new[] { 0, 3 })
            {
                NetworkText message = null;
                Check.Equal(player == 0, ChoiceConfig.Accept(world.Mod, player, ref message), "player " + player);
                Check.Equal(player == 0 ? null : "Mods.BossAIChoice.Status.OnlyHost", message?.ToString(), "why not");
            }
        }
        finally
        {
            Netplay.Clients[3] = before;
        }
    });

    static void OnServer(Action test)
    {
        Main.dedServ = true;
        try
        {
            test();
        }
        finally
        {
            Main.dedServ = false;
        }
    }

    public static void A_server_does_without_what_only_shows_something()
    {
        var mod = new SystemTests.FakeMod(AiOwner.Infernum) { HasLooks = true };
        void Expect(int hooks, string where)
        {
            Check.True(mod.SetBlocked(Bosses.Eye, true) && mod.Hooks == hooks, $"{mod.Hooks} hooks {where}");
            mod.SetBlocked(Bosses.Eye, false);
            mod.RemoveIdleHooks();
        }
        Expect(3, "for a player");
        OnServer(() => Expect(2, "on a server"));
    }

    public static void The_real_mods_hand_over_their_bosses_on_a_server() => OnServer(() =>
    {
        var (calamity, infernum, luminance, overhaul) = (InstalledModTests.CodeOf("CalamityMod"), InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityOverhaul"));
        InstalledModTests.FillInfernum(infernum);
        var ofCalamity = CalamityMembers.Find(calamity, out _);
        var ofInfernum = InfernumMembers.Find(infernum, luminance, calamity, overhaul, out _);
        var ofOverhaul = OverhaulMembers.Find(overhaul, out _);
        foreach (var (adapter, needed, looks) in new (ModAdapter, MethodInfo, MethodInfo[])[]
        {
            (new CalamityAdapter(calamity), ofCalamity.RevDeathStatChanges, [ofCalamity.ProjectilePreDraw, ofCalamity.DrawsDestroyer, ofCalamity.DrawsOver]),
            (new InfernumAdapter(infernum, luminance, calamity, overhaul), ofInfernum.GetBalancedHP, [ofInfernum.PreDraw, ofInfernum.BossHeadSlot, ofInfernum.DrawHealthBar, ofInfernum.ModifyTooltips, ofInfernum.AlterGores]),
            (new OverhaulAdapter(overhaul), ofOverhaul.ScaleStats, [ofOverhaul.StartMachineEffect, ofOverhaul.UpdateEclipse]),
        })
        {
            try
            {
                Check.True(adapter.SetBlocked(Bosses.Eye, true), $"{adapter.Owner}: {adapter.Problem}");
                Check.Equal("", string.Join("; ", adapter.TakeNotes()), adapter.Owner + ", left out");
                Check.Equal(1, InstalledModTests.HooksOn(needed), needed.Name);
                foreach (var method in looks)
                    Check.Equal(0, InstalledModTests.HooksOn(method), method.Name);
            }
            finally
            {
                adapter.RestoreAll();
                adapter.RemoveIdleHooks();
            }
        }
    });
}
