using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossChoiceTests;

/// <summary>Which helpers a boss keeps in Calamity's Boss Rush. First with a made-up event, then with the lists of the installed mods.</summary>
static class RushTests
{
    /// <summary>
    /// The event as Calamity has it. On the list in force are only the boss, and for King Slime the red slime. Calamity's own list has the blue
    /// slime in place of that one.
    /// </summary>
    sealed class Rush
    {
        public static int Boss;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public bool PreAI(NPC npc)
        {
            if (!npc.friendly)
                TakeAway(npc, null);
            return true;
        }

        void TakeAway(NPC npc, Mod mod)
        {
            if (npc.type != Boss && (Boss != NPCID.KingSlime || npc.type != NPCID.RedSlime))
                npc.active = false;
        }

        public static readonly MethodInfo Asks = typeof(Rush).GetMethod(nameof(PreAI), InstalledModTests.Any);

        public static RushMembers Members => new()
        {
            StageBoss = () => Boss,
            ReadOwnList = () => new Dictionary<int, HashSet<int>> { [NPCID.KingSlime] = [NPCID.KingSlime, NPCID.BlueSlime], [NPCID.Retinazer] = [NPCID.Retinazer, NPCID.Spazmatism, NPCID.ServantofCthulhu] },
            PreAI = Asks,
            TakesAway = typeof(Rush).GetMethod(nameof(TakeAway), InstalledModTests.Any),
        };
    }

    internal static SystemTests.World NewWorld(bool hasInfernum = true, params BossAIChoice.AddedAI[] added) => new(added: added, rush: Rush.Members, hasInfernum: hasInfernum);

    /// <summary>Those of these NPCs that are still there after the event has looked at them.</summary>
    static string Left(int boss, params int[] types)
    {
        Rush.Boss = boss;
        var npcs = types.Select(InstalledModTests.Npc).ToArray();
        foreach (var npc in npcs)
            new Rush().PreAI(npc);
        return string.Join(" ", npcs.Where(npc => npc.active).Select(npc => NPCID.Search.GetName(npc.type)));
    }

    internal static string Slimes => Left(NPCID.KingSlime, NPCID.KingSlime, NPCID.RedSlime, NPCID.BlueSlime, NPCID.Bunny);

    internal static int Hooks => InstalledModTests.HooksOn(Rush.Asks) + DetourManager.GetDetourInfo(Rush.Asks).ILHooks.Count();

    static void Run(SystemTests.World world, Action test)
    {
        try
        {
            test();
        }
        finally
        {
            InstalledModTests.ClearNpcs();
            world.System.Unload();
        }
        Check.Equal(0, Hooks, "hooks after unloading");
    }

    public static void Only_a_choice_without_Infernums_AI_keeps_more()
    {
        const string InForce = "KingSlime RedSlime", More = "KingSlime RedSlime BlueSlime";
        var world = NewWorld();
        Run(world, () =>
        {
            void Expect(BossChoice choice, string slimes, int hooks)
            {
                world.Config.KingSlime = choice;
                world.Tick();
                Check.Equal(slimes, Slimes, "left with " + choice);
                Check.Equal(hooks, Hooks, "hooks with " + choice);
            }
            Expect(BossChoice.Auto, InForce, 0);
            Expect(BossChoice.Vanilla, More, 1);
            Expect(BossChoice.Infernum, InForce, 0);
            Expect(BossChoice.Calamity, More, 1);
            Expect(BossChoice.Overhaul, More, 1);
            Expect(BossChoice.Auto, InForce, 0);
            // The hook is there for somebody else.
            world.Config.EyeOfCthulhu = BossChoice.Vanilla;
            Expect(BossChoice.Auto, InForce, 1);
            Expect(BossChoice.Infernum, InForce, 1);
            Expect(BossChoice.Vanilla, More, 1);
            Check.Equal("EyeofCthulhu", Left(NPCID.EyeofCthulhu, NPCID.EyeofCthulhu, NPCID.BlueSlime, NPCID.ServantofCthulhu), "nothing is known about this stage");
            Check.Equal("", Left(-1, NPCID.KingSlime, NPCID.BlueSlime), "after the last stage");
        });
    }

    public static void What_is_missing_stops_no_choice()
    {
        var gone = new RushMembers { StageBoss = Rush.Members.StageBoss, ReadOwnList = () => throw new MissingFieldException("Bosses"), PreAI = Rush.Asks, TakesAway = Rush.Members.TakesAway };
        var other = new RushMembers { StageBoss = Rush.Members.StageBoss, ReadOwnList = Rush.Members.ReadOwnList, PreAI = Rush.Asks, TakesAway = Rush.Asks };
        foreach (var (rush, hooks) in new[] { (null, 0), (gone, 1), (other, 0) })
        {
            var world = new SystemTests.World(rush: rush);
            Run(world, () =>
            {
                world.Config.KingSlime = BossChoice.Vanilla;
                world.Tick();
                Check.Equal("Vanilla", world.Mod.Call("Applied", "KingSlime"), "the choice");
                Check.Equal(hooks, Hooks, "hooks");
                Check.Equal("KingSlime RedSlime", Slimes, "left");
            });
        }
    }

    public static void An_AI_from_an_addon_keeps_the_bosses_that_it_calls()
    {
        foreach (bool hasInfernum in new[] { true, false })
        {
            var ai = new AddedTests.TestAI("OldPrime", "SkeletronPrime", helpers: ["Twins", "Destroyer"]).From();
            var world = NewWorld(hasInfernum, ai);
            Run(world, () =>
            {
                string Mechs(int boss) => Left(boss, NPCID.SkeletronPrime, NPCID.Retinazer, NPCID.Spazmatism, NPCID.ServantofCthulhu, NPCID.TheDestroyerBody, NPCID.Plantera);
                world.Config.SkeletronPrime = BossChoice.Overhaul;
                world.Tick();
                Check.Equal("SkeletronPrime", Mechs(NPCID.SkeletronPrime), "with another AI");
                world.Config.SetAdded("SkeletronPrime", ai.Id);
                world.Tick();
                Check.Equal("SkeletronPrime Retinazer Spazmatism ServantofCthulhu TheDestroyerBody", Mechs(NPCID.SkeletronPrime), "in its own stage");
                Check.Equal("Retinazer", Mechs(NPCID.Retinazer), "in the stage of the Twins, who are on Auto");
                SystemTests.Spawn(1, NPCID.SkeletronPrime);
                world.Tick();
                Check.Equal("SkeletronPrime Retinazer Spazmatism ServantofCthulhu TheDestroyerBody", Mechs(NPCID.SkeletronPrime), "when they belong to the fight");
                InstalledModTests.ClearNpcs();
                world.Config.SkeletronPrime = BossChoice.Auto;
                world.Config.SetAdded("SkeletronPrime", null);
                world.Tick();
                Check.Equal("SkeletronPrime", Mechs(NPCID.SkeletronPrime), "on Auto");
                Check.Equal(0, Hooks, "hooks on Auto");
            });
        }
    }

    public static void Without_Infernum_Calamitys_list_is_in_force_already()
    {
        var world = NewWorld(hasInfernum: false);
        Run(world, () =>
        {
            world.Config.KingSlime = BossChoice.Vanilla;
            world.Tick();
            Check.Equal((0, "KingSlime RedSlime"), (Hooks, Slimes), "hooks, and what is left");
        });
    }

    // ---- The installed mods

    const string Event = "CalamityMod.Events.BossRushEvent", Enemies = "CalamityMod.NPCs.CalamityGlobalNPC";

    /// <summary>
    /// The mods are not started, so none of their NPCs has a number. Here they get one each, in the place where the lists look it up.
    /// </summary>
    static void WithNumbers(Action<Func<int, string>> test)
    {
        var names = new Dictionary<int, string>();
        var places = new List<PropertyInfo>();
        try
        {
            foreach (string mod in new[] { "CalamityMod", "InfernumMode" })
            {
                foreach (var type in InstalledModTests.CodeOf(mod).GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(ModNPC))))
                {
                    int number = 10000 + names.Count;
                    var npc = (ModNPC)RuntimeHelpers.GetUninitializedObject(type);
                    typeof(ModType<NPC, ModNPC>).GetProperty("Entity").SetValue(npc, InstalledModTests.Npc(number));
                    var place = typeof(ContentInstance<>).MakeGenericType(type).GetProperty("Instance");
                    place.SetValue(null, npc);
                    places.Add(place);
                    names[number] = $"{mod}/{type.Name}";
                }
            }
            test(type => names.TryGetValue(type, out string name) ? name : NPCID.Search.GetName(type));
        }
        finally
        {
            foreach (var place in places)
                place.SetValue(null, null);
        }
    }

    static readonly string[] Fields = ["Bosses", "BossIDsAfterDeath", "BossDeathEffects"];

    /// <summary>The stages that the event has at the moment. A boss can have two: Infernum's list has the Lunatic Cultist twice.</summary>
    static List<(int Boss, HashSet<int> Allowed)> InForce(Assembly calamity)
    {
        var stages = new List<(int, HashSet<int>)>();
        foreach (object stage in (IEnumerable)InstalledModTests.Read(calamity, Event, "Bosses"))
            stages.Add(((int)stage.GetType().GetField("EntityID").GetValue(stage), [.. (IEnumerable<int>)stage.GetType().GetField("HostileNPCsToNotDelete").GetValue(stage)]));
        return stages;
    }

    /// <summary>When this fails, a mod has changed its list. Then somebody has to look whether what our bosses gain still makes sense.</summary>
    public static void What_each_boss_gains_from_Calamitys_list() => WithNumbers(nameOf =>
    {
        var (calamity, infernum) = (InstalledModTests.CodeOf("CalamityMod"), InstalledModTests.CodeOf("InfernumMode"));
        object[] before = Array.ConvertAll(Fields, field => InstalledModTests.Read(calamity, Event, field));
        try
        {
            const string Changes = "InfernumMode.Core.GlobalInstances.Systems.BossRushChangesSystem";
            infernum.GetType(Changes, true).GetMethod("OnModLoad", InstalledModTests.Any).Invoke(InstalledModTests.New(infernum, Changes), null);
            object[] infernums = Array.ConvertAll(Fields, field => InstalledModTests.Read(calamity, Event, field));
            Check.True(!ReferenceEquals(before[0], infernums[0]), "Infernum has put its own list there");

            var members = RushMembers.Find(calamity, out string missing);
            Check.Equal(null, missing, "missing");
            var helpers = new RushHelpers(members, (_, _) => false);
            Check.Equal(null, helpers.ReadOwnList(), "problem");
            for (int i = 0; i < Fields.Length; i++)
                Check.True(ReferenceEquals(infernums[i], InstalledModTests.Read(calamity, Event, Fields[i])), Fields[i] + " is Infernum's again");

            var inForce = InForce(calamity);
            var own = members.ReadOwnList();
            var gained = new List<string>();
            foreach (var (boss, allowed) in inForce)
            {
                Check.True(own.ContainsKey(boss), "Calamity has a stage for " + nameOf(boss));
                string[] more = [.. own[boss].Where(type => !allowed.Contains(type)).Select(type => type < 0 ? type.ToString() : nameOf(type).Replace("CalamityMod/", "")).Distinct().Order(StringComparer.Ordinal)];
                if (more.Length > 0)
                    gained.Add($"{nameOf(boss).Replace("CalamityMod/", "")}: {string.Join(" ", more)}");
                foreach (int type in own[boss].Where(type => type > 0))
                    Check.True(helpers.IsOnOwnList(boss, type), nameOf(type));
            }
            Check.Equal("""

                Anahita: AquaticAberration
                Apollo: Draedon
                BrainofCthulhu: BrainIllusion FalseBrain
                Cryogen: CryogenShield
                CultistBoss: AncientCultistSquidhead AncientDoom AncientLight CultistBossClone CultistDragonBody1 CultistDragonBody2 CultistDragonBody3 CultistDragonBody4 CultistDragonHead CultistDragonTail
                DesertScourgeHead: DesertNuisanceBody DesertNuisanceBodyYoung DesertNuisanceHead DesertNuisanceHeadYoung DesertNuisanceTail DesertNuisanceTailYoung
                EaterofWorldsHead: VileSpitEaterOfWorlds
                KingSlime: -3 -4 -7 -8 -9 BlueSlime IceSlime RainbowSlime SlimeSpiked UmbrellaSlime
                PlaguebringerGoliath: PlagueHomingMissile
                Plantera: PlanterasFreeTentacle
                ProfanedGuardianCommander: ProfanedRocks
                QueenBee: -58 -59 Bee BeeSmall
                QueenSlimeBoss: QueenSlimeMinionBlue QueenSlimeMinionPink QueenSlimeMinionPurple
                RavagerBody: RavagerHead RavagerHead2
                Signus: CosmicLantern CosmicMine
                SlimeGodCore: CorruptSlimeSpawn CorruptSlimeSpawn2 CrimsonSlimeSpawn CrimsonSlimeSpawn2
                """.ReplaceLineEndings("\n"), "\n" + string.Join("\n", gained.Order(StringComparer.Ordinal)), "gained");
        }
        finally
        {
            for (int i = 0; i < Fields.Length; i++)
                InstalledModTests.Write(calamity, Event, Fields[i], before[i]);
        }
    });

    /// <summary>We have Calamity build its list once more. So it must do nothing else than that.</summary>
    public static void Building_the_list_changes_nothing_else()
    {
        var rush = InstalledModTests.CodeOf("CalamityMod").GetType(Event, true);
        using var copy = new DynamicMethodDefinition(rush.GetMethod("OnModLoad", InstalledModTests.Any));
        var code = copy.Definition.Body.Instructions;
        Check.Equal(string.Join(" ", Fields.Order()), string.Join(" ", code.Where(line => line.OpCode == OpCodes.Stsfld).Select(line => ((Mono.Cecil.FieldReference)line.Operand).Name)
            .Where(name => !name.StartsWith("<>")).Distinct().Order()), "fields that it fills");
        Check.Equal(0, code.Count(line => line.OpCode == OpCodes.Ldarg_0 || line.OpCode == OpCodes.Stfld), "uses of the object itself");
        string[] calls = [.. code.Where(line => line.OpCode == OpCodes.Call || line.OpCode == OpCodes.Callvirt).Select(line => (Mono.Cecil.MethodReference)line.Operand).Select(method => $"{method.DeclaringType.Name}.{method.Name}").Distinct().Order(StringComparer.Ordinal)];
        Check.Equal("Array.Empty Dictionary`2.set_Item List`1.Add ModContent.NPCType RuntimeHelpers.InitializeArray", string.Join(" ", calls), "calls");
    }

    /// <summary>In place of Calamity's sets of enemies, which need a running game.</summary>
    static readonly bool[] Nobody = new bool[2000];

    public static void Calamity_asks_us_before_it_takes_a_helper_away()
    {
        var calamity = InstalledModTests.CodeOf("CalamityMod");
        var members = RushMembers.Find(calamity, out string missing);
        Check.Equal(null, missing, "missing");
        var type = calamity.GetType(Event, true);
        var stage = type.GetNestedType("Boss");
        string[] names = ["Bosses", "BossRushStage", "BossRushActive"];
        object[] before = Array.ConvertAll(names, name => InstalledModTests.Read(calamity, Event, name));
        using var sets = new ILHook(members.PreAI, il =>
        {
            foreach (var code in il.Instrs.Where(code => code.MatchLdsfld(out var field) && field.DeclaringType.Name == "CalamityNPCSets"))
                code.Operand = il.Import(typeof(RushTests).GetField(nameof(Nobody), InstalledModTests.Any));
        });
        var helpers = new RushHelpers(members, (boss, npc) => boss == NPCID.KingSlime && npc == NPCID.BlueSlime);
        try
        {
            var stages = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(stage));
            object king = RuntimeHelpers.GetUninitializedObject(stage);
            stage.GetField("EntityID").SetValue(king, NPCID.KingSlime);
            stage.GetField("HostileNPCsToNotDelete").SetValue(king, new List<int> { NPCID.KingSlime, NPCID.RedSlime });
            stages.Add(king);
            InstalledModTests.Write(calamity, Event, "Bosses", stages);
            InstalledModTests.Write(calamity, Event, "BossRushActive", true);
            object self = InstalledModTests.New(calamity, Enemies);
            self.GetType().GetField("dashImmunityTime", InstalledModTests.Any).SetValue(self, new int[256]);
            string Left(int at)
            {
                InstalledModTests.Write(calamity, Event, "BossRushStage", at);
                var npcs = new[] { NPCID.KingSlime, NPCID.RedSlime, NPCID.BlueSlime, NPCID.Bunny }.Select(number => InstalledModTests.Npc(number)).ToArray();
                foreach (var npc in npcs)
                {
                    try
                    {
                        members.PreAI.Invoke(self, [npc]);
                    }
                    catch (TargetInvocationException)
                    {
                        // What comes after that needs a running game.
                    }
                }
                return string.Join(" ", npcs.Where(npc => npc.active).Select(npc => NPCID.Search.GetName(npc.type)));
            }
            Check.Equal("KingSlime RedSlime", Left(0), "without us");
            Check.Equal(null, helpers.Install(), "problem");
            Check.Equal(null, helpers.Install(), "a second time");
            Check.Equal("KingSlime RedSlime BlueSlime", Left(0), "with us");
            Check.Equal("KingSlime RedSlime BlueSlime Bunny", Left(1), "after the last stage");
            helpers.Remove();
            Check.Equal("KingSlime RedSlime", Left(0), "after us");
        }
        finally
        {
            helpers.Remove();
            for (int i = 0; i < names.Length; i++)
                InstalledModTests.Write(calamity, Event, names[i], before[i]);
        }
    }
}
