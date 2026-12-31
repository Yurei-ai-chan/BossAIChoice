using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BossAIChoiceOldFights.Cultist;
using BossAIChoiceOldFights.Empress;
using BossAIChoiceOldFights.Empress.Core;
using BossAIChoiceOldFights.Prime;
using GuardTests;
using Hjson;

namespace BossChoiceTests;

/// <summary>The add-on with the old fights: its numbers, its texts, and what it takes from the installed Calamity Overhaul.</summary>
static class OldFightsTests
{
    static string Read(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "OldFights", file));

    public static void Prime_has_the_life_of_today_only_in_a_brutal_world()
    {
        Check.Equal(29400, PrimeNumbers.HeadLife(42000, brutalWorld: true), "with Brutal World");
        Check.Equal(42000, PrimeNumbers.HeadLife(42000, brutalWorld: false), "without Brutal World");
        Check.Equal(20, PrimeNumbers.HeadDefenseInBrutalWorld, "defence");
        Check.Equal(18400, PrimeNumbers.EyeLife(23000), "Spazmatism");
    }

    public static void Projectiles_do_less_in_harder_worlds_because_the_game_multiplies_them()
    {
        Check.Equal(23, PrimeNumbers.ProjectileDamage(47, expert: false, master: false), "normal");
        Check.Equal(17, PrimeNumbers.ProjectileDamage(47, expert: true, master: false), "expert");
        Check.Equal(12, PrimeNumbers.ProjectileDamage(47, expert: true, master: true), "master");
    }

    public static void The_cultist_has_the_life_of_today_only_in_a_brutal_world()
    {
        Check.Equal(51200, CultistNumbers.Life(32000, brutalWorld: true), "with Brutal World");
        Check.Equal(32000, CultistNumbers.Life(32000, brutalWorld: false), "without Brutal World");
    }

    public static void The_cultist_has_no_defence_while_he_staggers()
    {
        Check.Equal(42, CultistNumbers.Defense(42, staggered: false, secondPhase: false), "first phase");
        Check.Equal(33, CultistNumbers.Defense(42, staggered: false, secondPhase: true), "second phase");
        Check.Equal(0, CultistNumbers.Defense(42, staggered: true, secondPhase: false), "staggering in the first phase");
        Check.Equal(0, CultistNumbers.Defense(42, staggered: true, secondPhase: true), "staggering in the second phase");
    }

    public static void The_life_of_the_cultist_decides_what_he_does_next()
    {
        Check.True(!CultistNumbers.IsSecondPhase(500, 1000) && CultistNumbers.IsSecondPhase(499, 1000), "second phase below half");
        Check.True(!CultistNumbers.IsCataclysmDue(281, 1000) && CultistNumbers.IsCataclysmDue(279, 1000), "cataclysm below 28 %");
        Check.True(!CultistNumbers.IsSeenThrough(29, 1000) && CultistNumbers.IsSeenThrough(31, 1000), "seen through at 3 %");
        Check.True(!CultistNumbers.IsRitualStopped(79, 1000) && CultistNumbers.IsRitualStopped(81, 1000), "ritual stopped at 8 %");
    }

    public static void The_cultist_is_angry_until_his_target_is_well_inside_again()
    {
        Check.True(!CultistNumbers.IsAngry(false, 5600f) && CultistNumbers.IsAngry(false, 5601f), "gets angry");
        Check.True(CultistNumbers.IsAngry(true, 4600f) && !CultistNumbers.IsAngry(true, 4599f), "calms down");
        Check.Equal(40, CultistNumbers.ProjectileDamage(40, angry: false), "damage");
        Check.Equal(60, CultistNumbers.ProjectileDamage(40, angry: true), "damage while he is angry");
    }

    public static void The_grab_of_the_cultist_hits_three_times_with_fixed_numbers()
    {
        Check.Equal("64 64 84", Hits(life: 500), "with enough life");
        Check.Equal("64 64 84", Hits(life: 213), "with just enough life");
    }

    public static void The_grab_of_the_cultist_never_kills()
    {
        Check.Equal("64 64 83", Hits(life: 212), "one life too few");
        Check.Equal("50 0 0", Hits(life: 51), "with little life");
        foreach (int hit in CultistNumbers.GrabHits)
            for (int life = 0; life <= 300; life++)
            {
                int damage = CultistNumbers.GrabDamage(hit, life);
                Check.True(life <= 1 ? damage == 0 : damage >= 1 && damage < life, $"{damage} of {life} life, hit {hit}");
            }
    }

    /// <summary>The three hits one after the other.</summary>
    static string Hits(int life)
        => string.Join(" ", CultistNumbers.GrabHits.Select(hit =>
        {
            int damage = CultistNumbers.GrabDamage(hit, life);
            life -= damage;
            return damage;
        }));

    // The factors are those of the game: expert * 2 * 0.7, master * 3 * 0.7 * 0.85, for the worthy one step more.
    public static void The_empress_has_the_life_of_a_master_world_in_every_brutal_world()
    {
        float classic = EmpressNumbers.LifeFactor(1f, 1f, false, false);
        float expert = EmpressNumbers.LifeFactor(2f, 1f, true, false);
        float master = EmpressNumbers.LifeFactor(3f, 1f, true, true);
        foreach (var (name, factor) in new[] { ("classic", classic), ("expert", expert), ("master", master) })
        {
            Near(187425, EmpressNumbers.LifeInBrutalWorld(70000, factor, master, asura: false, forTheWorthy: false) * factor, name);
            Near(249900, EmpressNumbers.LifeInBrutalWorld(70000, factor, master, asura: true, forTheWorthy: false) * factor, name + " with Asura");
        }
        float worthyClassic = EmpressNumbers.LifeFactor(2f, 1f, true, false);
        float worthyMaster = EmpressNumbers.LifeFactor(4f, 1f, true, true);
        Near(249900, EmpressNumbers.LifeInBrutalWorld(70000, worthyClassic, worthyMaster, asura: false, forTheWorthy: true) * worthyClassic, "for the worthy");
        Near(499800, EmpressNumbers.LifeInBrutalWorld(70000, worthyClassic, worthyMaster, asura: true, forTheWorthy: true) * worthyClassic, "for the worthy with Asura");
        // A journey world that is harder than master is not made easier.
        Check.Equal(105000, EmpressNumbers.LifeInBrutalWorld(70000, master * 2f, master, asura: false, forTheWorthy: false), "above master");

        static void Near(double expected, double life, string world) => Check.True(Math.Abs(life - expected) < 3, $"{life} instead of {expected}: {world}");
    }

    public static void The_life_of_the_empress_decides_what_she_does_next()
    {
        Check.True(!EmpressNumbers.IsTransitionDue(501, 1000) && EmpressNumbers.IsTransitionDue(500, 1000), "second phase at half");
        Check.True(!EmpressNumbers.IsOverdriveDue(251, 1000, false) && EmpressNumbers.IsOverdriveDue(250, 1000, false), "overdrive at 25 %");
        Check.True(!EmpressNumbers.IsOverdriveDue(301, 1000, true) && EmpressNumbers.IsOverdriveDue(300, 1000, true), "overdrive at 30 % in Death Mode");
        Check.Equal(50, EmpressNumbers.Defense(50, secondPhase: false), "defence");
        Check.Equal(60, EmpressNumbers.Defense(50, secondPhase: true), "defence in the second phase");
    }

    public static void The_empress_is_faster_by_day_and_in_death_mode()
    {
        Check.Equal("100 88 80 70", string.Join(" ", new[] { (false, false), (false, true), (true, false), (true, true) }
            .Select(world => EmpressNumbers.Scaled(100, EmpressNumbers.Tempo(world.Item1, world.Item2)))), "100 updates");
        Check.Equal(8, EmpressNumbers.Scaled(3, 1f), "never less than 8");
    }

    public static void The_terraprisma_needs_the_sun_from_the_first_hit_to_the_last()
    {
        Check.Equal(2, EmpressNumbers.Form(0, day: true, unhurt: true), "called by day");
        Check.Equal(0, EmpressNumbers.Form(0, day: true, unhurt: false), "hurt at night, then day");
        Check.Equal(3, EmpressNumbers.Form(3, day: true, unhurt: false), "still day in the second phase");
        Check.Equal(1, EmpressNumbers.Form(3, day: false, unhurt: false), "night in the second phase");
        Check.Equal(0, EmpressNumbers.Form(2, day: false, unhurt: true), "night before the first hit");
    }

    public static void Every_attack_of_the_empress_has_its_turn()
    {
        var attacks = Enum.GetValues<EmpressStateIndex>().Where(state => state is >= EmpressStateIndex.PrismRings and <= EmpressStateIndex.EverlastingBloom).ToArray();
        Check.Equal(string.Join(" ", attacks.Where(attack => attack != EmpressStateIndex.EverlastingBloom)), Turns(false, 8), "first phase");
        Check.Equal(string.Join(" ", attacks), Turns(true, 10), "second phase");
        foreach (bool second in new[] { false, true })
            for (int i = 0; i < 40; i++)
                Check.True(EmpressOrder.Attack(second, i) != EmpressOrder.Attack(second, i + 1), $"the same twice at {i}");

        static string Turns(bool second, int count) => string.Join(" ", Enumerable.Range(0, count).Select(i => EmpressOrder.Attack(second, i)).Distinct().Order());
    }

    // She only looks for somebody to catch while she is still in the state of the cage. The numbers are those of EmpressConvergingCageState.
    public static void The_cage_of_the_empress_has_closed_before_she_goes_on()
    {
        foreach (bool day in new[] { false, true })
            foreach (bool death in new[] { false, true })
                foreach (int cages in day ? new[] { 1, 2 } : new[] { 2 })
                {
                    float tempo = EmpressNumbers.Tempo(day, death);
                    int closure = EmpressNumbers.ClosureDelay(590f, 130f, death ? 5.2f : 4.6f, EmpressNumbers.Scaled(50, tempo));
                    int caught = EmpressNumbers.Scaled(40, tempo) + 17 + closure;
                    int end = EmpressNumbers.Scaled(40, tempo) + cages * EmpressNumbers.Scaled(52, tempo) + EmpressNumbers.Scaled(190, tempo);
                    Check.True(caught < end, $"{caught} of {end}, day {day}, Death Mode {death}, {cages} cages");
                    Check.True(closure is > 100 and < 170, $"closes after {closure}");
                }
    }

    public static void The_grab_of_the_empress_takes_a_part_of_the_life_and_never_kills()
    {
        Check.Equal("66 66 66 102", Grab(600, 600, day: false), "at night");
        Check.Equal("78 78 78 132", Grab(600, 600, day: true), "by day");
        Check.Equal("60 60 60 60", Grab(300, 300, day: false), "at least 60");
        Check.Equal("60 39 0 0", Grab(400, 100, day: false), "with little life");
        for (int life = 0; life <= 300; life++)
            foreach (bool burst in new[] { false, true })
                Check.True(EmpressNumbers.GrabDamage(500, life, burst, day: true) is var damage && damage >= 0 && (damage == 0 || damage < life), $"{damage} of {life}");

        static string Grab(int lifeMax, int life, bool day) => string.Join(" ", new[] { false, false, false, true }.Select(burst =>
        {
            int damage = EmpressNumbers.GrabDamage(lifeMax, life, burst, day);
            life -= damage;
            return damage;
        }));
    }

    // The installed Overhaul does not have them any more or has changed them, so without these files the fights have nothing to draw with.
    public static void The_shaders_that_Overhaul_has_lost_are_in_our_own_mod()
    {
        var names = Regex.Matches(Read("CultistAssets.cs.txt") + Read("EmpressAssets.cs.txt"), """= OurShader\("([^"]+)"\)""").Select(match => match.Groups[1].Value + ".fxc").Order().ToArray();
        Check.Equal("CultistCrystal.fxc CultistElementOrb.fxc CultistSigil.fxc CultistVeil.fxc EmpressScreenPrism.fxc", string.Join(" ", names), "shaders in the code");
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "OldFights"), "*.fxc").Select(Path.GetFileName).Order();
        Check.Equal(string.Join(" ", names), string.Join(" ", files), "files");
    }

    public static void Every_picture_shader_and_sound_is_in_the_installed_Overhaul()
    {
        var files = (InstalledMods.Find("CalamityOverhaul") ?? throw new NotInstalledException("CalamityOverhaul"))
            .Files.Select(file => Path.ChangeExtension(file, null)).ToHashSet();
        foreach (var (list, atLeast) in new[] { ("OverhaulAssets.cs.txt", 41), ("CultistAssets.cs.txt", 18), ("EmpressAssets.cs.txt", 12) })
        {
            var paths = Regex.Matches(Read(list), """(?:Picture|Listed)\("([^"]+)"\)""").Select(match => "Assets/" + match.Groups[1].Value).ToArray();
            Check.True(paths.Length >= atLeast, $"only {paths.Length} paths found in {list}");
            Check.Equal("", string.Join(", ", paths.Where(path => !files.Contains(path))), "missing for " + list);
        }
    }

    // What the add-on finds by name when the game runs
    public static void The_names_in_other_mods_are_right()
    {
        const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
        var overhaul = InstalledModTests.CodeOf("CalamityOverhaul");
        Check.True(overhaul.GetType("CalamityOverhaul.Content.Buffs.HellburnBuff") != null, "HellburnBuff");
        Check.Equal(typeof(bool), overhaul.GetType("CalamityOverhaul.Content.GameModes.GameModeSystem")?.GetProperty("BrutalActive", InstalledModTests.Any)?.PropertyType, "BrutalActive");
        Check.Equal(typeof(bool), overhaul.GetType("CalamityOverhaul.Content.GameModes.GameModeSystem")?.GetProperty("AsuraActive", InstalledModTests.Any)?.PropertyType, "AsuraActive");
        // Not needed for the fight, but without them today's burn would come on top of it.
        foreach (string hurt in new[] { "ModifyHurt", "OnHurt" })
            Check.Equal(true, overhaul.GetType("CalamityOverhaul.Content.NPCs.BrutalNPCs.BrutalEmpressOfLight.Core.EmpressScorchPlayer")?.GetMethod(hurt, InstalledModTests.Any) != null, hurt);
        var client = overhaul.GetType("CalamityOverhaul.Common.CWRClientConfig");
        Check.True(client?.GetProperty("Instance", Static) != null, "settings of Overhaul");
        Check.Equal(typeof(bool), client.GetProperty("ScreenVibration")?.PropertyType, "ScreenVibration");

        var settings = InstalledModTests.CodeOf("CalamityMod").GetType("CalamityMod.CalamityServerConfig");
        Check.True(settings?.GetField("Instance", Static) != null, "settings of Calamity");
        Check.Equal(typeof(bool), settings.GetProperty("EarlyHardmodeProgressionRework")?.PropertyType, "EarlyHardmodeProgressionRework");
    }

    public static void Both_languages_have_every_text()
    {
        var english = Texts("en-US");
        var chinese = Texts("zh-Hans");
        Check.Equal(string.Join(" ", english.Keys), string.Join(" ", chinese.Keys), "names of the texts");
        foreach (var (key, text) in english.Concat(chinese))
            Check.True(text.Length > 0, "no text for " + key);
        // Why it cannot be used, with the name of what is missing
        foreach (string key in new[] { "OverhaulPrime", "OverhaulCultist", "OverhaulEmpress" }.SelectMany(fight => new[] { $"AddedAI.{fight}.MissingInOverhaul", $"AddedAI.{fight}.UnknownToInnoVault" }))
            Check.True(english[key].Contains("{0}") && chinese[key].Contains("{0}"), key);

        var said = Regex.Matches(Read("PrimeTexts.cs.txt"), @"\w+ = nameof\((\w+)\)").Select(match => "OldPrime." + match.Groups[1].Value).ToArray();
        Check.Equal(8, said.Length, "sentences");
        Check.Equal(string.Join(" ", said.Order()), string.Join(" ", english.Keys.Where(key => key.StartsWith("OldPrime.")).Order()), "sentences with a text");
    }

    static SortedDictionary<string, string> Texts(string language)
    {
        var texts = new SortedDictionary<string, string>(StringComparer.Ordinal);
        Add("", HjsonValue.Parse(Read(language + "_Mods.BossAIChoiceOldFights.hjson")));
        return texts;

        void Add(string path, JsonValue value)
        {
            if (value is not JsonObject members)
            {
                texts.Add(path[1..], value.Qs());
                return;
            }
            foreach (var (key, member) in members)
                Add($"{path}.{key}", member);
        }
    }
}
