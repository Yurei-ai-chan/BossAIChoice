using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossChoiceTests;

/// <summary>Looks up every boss of the table in the installed mods. As they are not started, their NPCs get numbers from us.</summary>
static class InstalledBossTests
{
    static readonly Dictionary<int, string> Names = [];

    static ModContents ContentsOf(string mod, int first)
    {
        var code = InstalledModTests.CodeOf(mod);
        // The game registers it under this name, which a mod can also change.
        var npcs = Classes<ModNPC>(code).Select((type, i) => new ModContents.Npc(type.Namespace, ((ModNPC)RuntimeHelpers.GetUninitializedObject(type)).Name, first + i)).ToArray();
        foreach (var npc in npcs)
            Names[npc.Type] = npc.Name;
        var projectiles = Classes<ModProjectile>(code).Select(type => type.Name).ToArray();
        return new ModContents(npcs, ModContents.FoldersOf(code), name => Array.IndexOf(projectiles, name) is >= 0 and var i ? i : null);
    }

    static IEnumerable<Type> Classes<T>(Assembly code) => code.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(T)));

    static string NameOf(int type) => Names.TryGetValue(type, out string name) ? name : NPCID.Search.GetName(type);

    static BossGroup[] Resolve()
    {
        var (calamity, infernum) = (ContentsOf("CalamityMod", 1000), ContentsOf("InfernumMode", 5000));
        return [.. BossTable.All.Select(group => group.Resolve(Bosses.Both(calamity, infernum)))];
    }

    public static void Every_boss_is_complete()
    {
        var groups = Resolve();
        foreach (var group in groups)
        {
            Console.WriteLine($"      {group.Key}: {string.Join(", ", group.NpcTypes.Select(NameOf))}"
                + (group.Shared.Length > 0 ? $" | shared: {string.Join(", ", group.Shared.Select(NameOf))}" : "")
                + (group.Callers.Length > 0 ? $" | caller: {string.Join(", ", group.Callers.Select(NameOf))}" : ""));
        }
        foreach (var group in groups)
        {
            Check.Equal("", string.Join(", ", group.Gaps.Select(gap => gap.What)), "missing for " + group.Key);
            if (group.IsOfCalamity)
                Check.Equal(group.CalamityHead, NameOf(group.NpcTypes[0]), "the boss itself");
            Check.True(group.NpcTypes.All(type => !group.NotInTheFight.Contains(NameOf(type))), "nothing that lies around in the world: " + group.Key);
        }
        // Nothing that a mod adds to one of the three may be missing here.
        var mechdusa = groups.Single(group => group.IsMechdusa);
        Check.Equal(string.Join(", ", groups.Where(group => group.JoinsMechdusa).SelectMany(group => group.NpcTypes).Order().Select(NameOf)), string.Join(", ", mechdusa.NpcTypes.Order().Select(NameOf)), "Mechdusa");
        foreach (var types in groups.Where(group => group != mechdusa).SelectMany(group => group.FollowingTypes).GroupBy(type => type))
            Check.Equal(1, types.Count(), "groups with " + NameOf(types.Key));
        Check.Equal("", string.Join(", ", groups.SelectMany(group => group.Shared).Intersect(groups.SelectMany(group => group.FollowingTypes)).Select(NameOf)), "shared, but owned");
    }

    public static void Every_helper_is_an_NPC_of_its_mod()
    {
        foreach (var (mod, name) in BossTable.All.SelectMany(group => group.CalamityHelpers.Concat(group.SharedOfCalamity)).Select(name => ("CalamityMod", name)).Append(("InfernumMode", "ExplodingServant")))
            Check.Equal(1, Classes<ModNPC>(InstalledModTests.CodeOf(mod)).Count(type => ((ModNPC)RuntimeHelpers.GetUninitializedObject(type)).Name == name), $"{mod}/{name}");
    }

    // When one of our NPCs turns up in another group of Brutal World, that group has to join OverhaulMembers.Mobs.
    public static void Every_group_of_Brutal_World_with_an_enemy_of_ours_is_known()
    {
        const string Mobs = "CalamityOverhaul.Content.GameModes.";
        var ours = Resolve().SelectMany(group => group.FollowingTypes.Concat(group.Shared)).Distinct().Order().ToArray();
        int classes = 0;
        var known = OverhaulMembers.Mobs.Select(mobs => Mobs + "BrutalMobs." + mobs.Class).ToArray();
        var found = new List<string>();
        foreach (var type in Classes<GlobalNPC>(InstalledModTests.CodeOf("CalamityOverhaul")).Where(type => type.Namespace.StartsWith(Mobs + "BrutalMobs.")))
        {
            classes++;
            var mobs = (GlobalNPC)RuntimeHelpers.GetUninitializedObject(type);
            bool Has(int npc)
            {
                try
                {
                    return mobs.AppliesToEntity(InstalledModTests.Npc(npc), true);
                }
                catch (IndexOutOfRangeException) when (npc >= NPCID.Count)
                {
                    return false; // it asks a list of the game, which has no room for mods here
                }
            }
            var applies = ours.Where(Has).Select(NameOf).ToArray();
            Check.Equal(known.Contains(type.FullName), applies.Length > 0, type.FullName + ": " + string.Join(", ", applies));
            if (applies.Length > 0)
                found.Add($"{type.Name}: {string.Join(" ", applies)}");
        }
        Check.True(classes >= 25, $"{classes} groups");
        Check.Equal("DungeonDeepNPC: DarkCaster DiabolistWhite | EvilBiomeMobsNPC: EaterofSouls DevourerHead Corruptor Crimera"
            + " | JungleHellNPC: FireImp Hellbat RedDevil HornetFatty HornetHoney HornetStingy | SlimeKinNPC: BlueSlime", string.Join(" | ", found.Order()), "ours");
    }

    // A new NPC in one of the folders may be one that lies around in the world. Then somebody has to look at it.
    public static void Only_the_Aquatic_Scourge_also_comes_without_a_fight()
    {
        var spawning = new[] { "CalamityMod", "InfernumMode" }.SelectMany(mod => Classes<ModNPC>(InstalledModTests.CodeOf(mod)))
            .Where(type => type.GetMethod(nameof(ModNPC.SpawnChance)).DeclaringType != typeof(ModNPC)).Select(type => type.Name).ToHashSet();
        Check.True(spawning.Contains("PlagueCharger"), "Plague Chargers spawn in the world");
        Check.Equal("AquaticScourgeHead", string.Join(", ", Resolve().SelectMany(group => group.FollowingTypes).Select(NameOf).Where(spawning.Contains)), "with a chance to spawn");
    }
}
