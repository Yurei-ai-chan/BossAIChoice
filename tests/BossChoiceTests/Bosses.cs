using System;
using System.Collections.Generic;
using System.Linq;
using BossAIChoice.Core;

namespace BossChoiceTests;

/// <summary>The real table, on made-up mods that have everything in it. So a boss that leaves the table takes nothing else along.</summary>
static class Bosses
{
    public const int Servant = 700;
    public const string ServantFolder = "InfernumMode.Content.BehaviorOverrides.BossAIs.EyeOfCthulhu";

    /// <summary>What lies in the folder of a boss without being named in the table. Only for those where a test needs it.</summary>
    static readonly Dictionary<string, string[]> Company = new()
    {
        ["CeaselessVoid"] = ["DarkEnergy"],
        ["StormWeaver"] = ["StormWeaverBody", "StormWeaverTail"],
        ["Signus"] = ["CosmicLantern"],
        ["ExoMechs"] = ["Ares/AresBody", "Apollo/Apollo"],
    };

    /// <summary>Everything Calamity has, with numbers from 1000 on.</summary>
    public static readonly Dictionary<string, int> CalamityTypes = NamesOfCalamity().Select(npc => npc.Name).Distinct().Select((name, i) => (name, i)).ToDictionary(npc => npc.name, npc => 1000 + npc.i);

    public static BossGroup Of(string key) => BossTable.All.Single(group => group.Key == key);

    /// <summary>All but Mechdusa, who has the NPCs of three others and no choice that counts before she comes.</summary>
    public static readonly BossGroup[] Single = [.. BossTable.All.Where(group => !group.IsMechdusa)];

    public static BossGroup Eye => Of("EyeOfCthulhu");

    static IEnumerable<(string Folder, string Name)> NamesOfCalamity() => BossTable.All.SelectMany(group =>
        group.NotInTheFight.Concat(group.CalamityHelpers).Concat(group.SharedOfCalamity).Concat(group.IsOfCalamity ? [group.CalamityHead] : [])
            .Concat(Company.GetValueOrDefault(group.Key, []))
            .Select(name => name.Split('/')).Select(path => (string.Join('.', ["CalamityMod.NPCs", group.CalamityFolder ?? "NormalNPCs", .. path[..^1]]), path[^1])));

    public static ModContents Calamity(params string[] without) => new(
        NamesOfCalamity().Where(npc => !without.Contains(npc.Name)).Distinct().Select(npc => new ModContents.Npc(npc.Folder, npc.Name, CalamityTypes[npc.Name])),
        NamesOfCalamity().Select(npc => npc.Folder), name => without.Contains(name) ? null : 800);

    /// <param name="servant">The type of Infernum's servant, or null when Infernum no longer has its folder.</param>
    public static ModContents Infernum(int? servant = Servant) => new(
        servant is { } type ? [new(ServantFolder, "ExplodingServant", type)] : [],
        BossTable.All.Select(group => "InfernumMode.Content.BehaviorOverrides.BossAIs." + group.InfernumFolder).Where(folder => servant != null || folder != ServantFolder), _ => null);

    public static Func<AiOwner, ModContents> Both(ModContents calamity, ModContents infernum) => owner => owner == AiOwner.Calamity ? calamity : infernum;

    public static BossGroup WithServant(this BossGroup group, int? servant) => group.Resolve(Both(null, Infernum(servant)));

    public static BossGroup Resolved(string key) => Of(key).Resolve(Both(Calamity(), Infernum()));
}
