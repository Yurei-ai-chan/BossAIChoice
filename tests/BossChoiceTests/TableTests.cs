using System;
using System.Linq;
using System.Reflection;
using BossAIChoice;
using BossAIChoice.Core;
using Terraria.ModLoader.Config;

namespace BossChoiceTests;

static class TableTests
{
    static readonly BossGroup[] Resolved = [.. Bosses.Single.Select(group => Bosses.Resolved(group.Key))];

    public static void Groups_have_no_type_in_common()
    {
        foreach (var types in Resolved.SelectMany(group => group.FollowingTypes).GroupBy(type => type))
            Check.Equal(1, types.Count(), $"groups with NPC {types.Key}");
        foreach (var types in Resolved.SelectMany(group => (group.SharedPart?.CalmedProjectiles ?? []).Union(group.ProjectileTypes)).GroupBy(type => type))
            Check.Equal(1, types.Count(), $"groups with projectile {types.Key}");
        foreach (var types in Resolved.SelectMany(group => group.SharedPart?.HitProjectiles ?? []).GroupBy(type => type))
            Check.Equal(1, types.Count(), $"groups that are hit by projectile {types.Key}");
        // A shared type may have two bosses, but none may own it.
        Check.Equal("", string.Join(" ", Resolved.SelectMany(group => group.Shared).Intersect(Resolved.SelectMany(group => group.FollowingTypes))), "shared, but owned");
        Check.Equal(BossTable.All.Length, BossTable.All.Select(group => group.Key).Distinct().Count(), "different keys");
    }

    public static void Every_group_begins_with_its_boss()
    {
        foreach (var group in Resolved)
        {
            Check.Equal(0, group.Gaps.Length, "gaps of " + group.Key);
            int head = group.IsOfCalamity ? Bosses.CalamityTypes[group.CalamityHead] : BossTable.All.Single(other => other.Key == group.Key).NpcTypes[0];
            Check.Equal(head, group.NpcTypes[0], group.Key);
        }
    }

    public static void Every_boss_has_one_setting_that_offers_what_it_has()
    {
        Check.Equal(string.Join(" ", BossTable.All.Select(group => group.Key)), string.Join(" ", ChoiceConfig.Keys), "bosses and settings, in the same order");
        foreach (var group in BossTable.All)
        {
            var field = typeof(ChoiceConfig).GetField(group.Key);
            Check.Equal(group.IsMechdusa ? typeof(MechdusaChoice) : group.IsOfCalamity ? typeof(CalamityBossChoice) : typeof(BossChoice), field.FieldType, group.Key);
            var offered = Enum.GetNames(field.FieldType).Skip(2).Select(Enum.Parse<AiOwner>).ToArray();
            Check.Equal("UseDefault Auto", string.Join(" ", Enum.GetNames(field.FieldType).Take(2)), "the first options");
            Check.Equal("", string.Join(" ", group.Offered.Except(offered)), "not in the settings of " + group.Key);
            // One list of options for all vanilla bosses, so the Empress has one too many.
            Check.Equal(group.Key == "EmpressOfLight" ? "Overhaul" : "", string.Join(" ", offered.Except(group.Offered)), "only in the settings of " + group.Key);
        }
        foreach (var part in BossTable.All.GroupBy(group => group.IsOfCalamity))
            Check.True(typeof(ChoiceConfig).GetField(part.First().Key).GetCustomAttribute<HeaderAttribute>() != null, "a header above " + part.First().Key);
    }

    public static void Each_setting_counts_only_for_its_boss()
    {
        foreach (var group in BossTable.All)
        {
            var config = new ChoiceConfig();
            Check.True(config.IsAllAuto, "Auto at first");
            var field = typeof(ChoiceConfig).GetField(group.Key);
            field.SetValue(config, Enum.Parse(field.FieldType, "Calamity"));
            Check.True(!config.IsAllAuto, group.Key + " counts");
            foreach (var other in BossTable.All)
                Check.Equal(other == group ? (AiOwner.Calamity, false) : (AiOwner.Auto, true), config.ChoiceFor(other), $"{other.Key} when {group.Key} is set");
        }
    }

    public static void The_numbers_are_those_of_the_specification()
    {
        // Written down once more as numbers: a constant with a similar name is easily taken for the right one.
        string Of(string key) => string.Join(" ", Bosses.Of(key).NpcTypes);
        foreach (var (key, types) in new[]
        {
            ("KingSlime", "50 535"), ("EyeOfCthulhu", "4 5"), ("BrainOfCthulhu", "266 267"), ("QueenBee", "222"), ("Skeletron", "35 36"), ("Deerclops", "668"),
            ("WallOfFlesh", "113 114 115 116 117 118 119"), ("QueenSlime", "657 658 659 660"), ("Twins", "125 126"), ("Plantera", "262 263 264 265"),
            ("EaterOfWorlds", "13 14 15"), ("Destroyer", "134 135 136 139"), ("Golem", "245 246 247 248 249"), ("DukeFishron", "370 372 373"),
            ("EmpressOfLight", "636"), ("MoonLord", "398 396 397 400 401"),
        })
            Check.Equal(types, Of(key), key);
        Check.Equal("127 128 129 130 131", string.Join(" ", Bosses.Of("SkeletronPrime").NpcTypes.Order()), "SkeletronPrime");
        Check.Equal("439 440 454 455 456 457 458 459 521", string.Join(" ", Bosses.Of("LunaticCultist").NpcTypes.Order()), "LunaticCultist");
        Check.Equal("1 225 244 | 210 211 231 232 235 60 | 32 286 | 24 | 371 | 523 522 | 61 | 6 7 8 9 94 | 173 | 243 156 | 371 | 523 522", string.Join(" | ", BossTable.All.Where(group => group.Shared.Length > 0).Select(group => string.Join(" ", group.Shared))), "shared");
        Check.Equal("661", string.Join(" ", BossTable.All.SelectMany(group => group.Callers)), "callers");
        Check.Equal("275 276 386 452 454 455 456 464 593 872 961 962", string.Join(" ", BossTable.All.SelectMany(group => group.CalmedProjectiles).Order()), "projectiles");
        Check.Equal("Twins: 96 101 | Mechdusa: 96 101 | Plantera: 277 | LunaticCultist: 464 466 467 468 | MoonLord: 452 454 455 462", string.Join(" | ", BossTable.All.Where(group => group.HitProjectiles.Length > 0)
            .Select(group => $"{group.Key}: {string.Join(" ", group.HitProjectiles)}")), "projectiles that hit");
        Check.Equal("MoonLord: 454 456 462", string.Join(" | ", BossTable.All.Where(group => group.ProjectileTypes.Length > 0).Select(group => $"{group.Key}: {string.Join(" ", group.ProjectileTypes)}")), "projectiles with an AI of Infernum");
        Check.Equal("CeaselessVoid 0, StormWeaver 1, Signus 1", string.Join(", ", BossTable.All.Where(group => group.WaitsWhileZero != null).Select(group => $"{group.Key} {group.WaitsWhileZero}")), "who can wait in the world");
        Check.Equal("19 27", $"{BossTable.All.Count(group => !group.IsOfCalamity)} {BossTable.All.Count(group => group.IsOfCalamity)}", "bosses, as in description.txt");
        Check.Equal("Twins Destroyer SkeletronPrime", string.Join(" ", BossTable.All.Where(group => group.JoinsMechdusa).Select(group => group.Key)), "Mechdusa");
    }
}
