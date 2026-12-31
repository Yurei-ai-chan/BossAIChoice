using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BossAIChoice;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;

namespace InfernumMode.Content.BehaviorOverrides.BossAIs.EyeOfCthulhu
{
    /// <summary>Where it is counts, not the name.</summary>
    sealed class Servant : ModNPC;
}

namespace BossChoiceTests
{
/// <summary>Our mod is loaded before the ones it controls, and unloaded after them.</summary>
static class LoadOrderTests
{
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    const int ServantType = 700;

    public static void The_package_asks_for_no_place_in_the_load_order()
    {
        // Any of these moves other mods too, and with them the order of their hooks. Then "Auto" would change something.
        string[] forbidden = ["sortAfter", "sortBefore", "modReferences", "weakReferences"];
        var keys = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "build.txt")).Select(line => line.Split('=')[0].Trim()).ToArray();
        Check.True(keys.Contains("displayName"), "the right file");
        Check.Equal("", string.Join(", ", keys.Intersect(forbidden, StringComparer.OrdinalIgnoreCase)), "in build.txt");
    }

    sealed class LoadedMod(string name) : Mod
    {
        public override string Name => name;
    }


    public static void Loaded_first_and_unloaded_last_it_works_on_the_installed_mods()
    {
        var calamity = InstalledModTests.CodeOf("CalamityMod");
        var infernum = InstalledModTests.CodeOf("InfernumMode");
        var luminance = InstalledModTests.CodeOf("Luminance");
        var overhaul = InstalledModTests.CodeOf("CalamityOverhaul");
        var lists = new[] { "NPCBehaviorOverride", "ProjectileBehaviorOverride" }.Select(name => infernum.GetType("InfernumMode.Core.OverridingSystem." + name, true).GetField("BehaviorOverrideSet", Any)).ToArray();
        var overrides = calamity.GetType("CalamityMod.NPCs.CalamityVanillaAIOverrideNPC", true);
        var disabled = (HashSet<int>)InstalledModTests.Read(overhaul, "CalamityOverhaul.Content.NPCs.BrutalNPCOverride", "DisabledReworkTypes");
        string disabledBefore = string.Join(" ", disabled);
        var hooked = new[]
        {
            calamity.GetType("CalamityMod.NPCs.CalamityGlobalNPC", true).GetMethod("RevDeathStatChanges", Any),
            luminance.GetType("Luminance.Core.Balancing.InternalBalancingManager", true).GetMethod("GetBalancedHP", Any),
            overhaul.GetType("CalamityOverhaul.Content.GameModes.GameModeNPC", true).GetMethod("SetDefaults", Any),
        };

        // All mods and their NPCs are registered, but no other mod has had its PostSetupContent.
        foreach (var list in lists)
            list.SetValue(null, null);
        var loaded = (IDictionary<string, Mod>)typeof(ModLoader).GetField("modsByName", Any).GetValue(null);
        foreach (var (name, code) in new[] { ("CalamityMod", calamity), ("InfernumMode", infernum), ("Luminance", luminance), ("CalamityOverhaul", overhaul) })
            typeof(Mod).GetProperty("Code").SetValue(loaded[name] = new LoadedMod(name), code);
        var servant = new InfernumMode.Content.BehaviorOverrides.BossAIs.EyeOfCthulhu.Servant();
        typeof(ModType).GetProperty("Mod").SetValue(servant, loaded["InfernumMode"]);
        typeof(ModType<NPC, ModNPC>).GetProperty("Entity").SetValue(servant, new NPC { type = ServantType });
        ModTypeLookup<ModNPC>.Register(servant);
        // Mod.AddContent only works while the game loads.
        object content = typeof(Mod).GetProperty("Content", Any).GetValue(loaded["InfernumMode"]);
        content.GetType().GetMethod("Add", Any).Invoke(content, [servant]);

        var (mod, system, config) = (new BossAIChoiceMod(), new ChoiceSystem(), new ChoiceConfig());
        SystemTests.Register(mod, system, config);
        InstalledModTests.ClearNpcs();
        Check.Equal(null, mod.Call("Applied", "EyeOfCthulhu"), "another mod that asks before we are ready");
        system.PostSetupContent();
        Check.Equal("4 5 700", string.Join(" ", system.Groups.Single(state => state.Group.Key == "EyeOfCthulhu").Group.NpcTypes), "the servant is found");
        var adapters = (ModAdapter[])typeof(ChoiceSystem).GetField("_adapters", Any).GetValue(system);
        Check.True(adapters.Length == 3 && adapters.All(adapter => adapter is { Present: true, Problem: null }), string.Join("; ", adapters.Select(adapter => adapter.Problem)));

        // Now the others get theirs, and later a world is entered.
        var npcs = InstalledModTests.FillInfernum(infernum)[0];
        config.EyeOfCthulhu = BossChoice.Vanilla;
        system.PreUpdateEntities();
        Check.Equal("Vanilla", mod.Call("Applied", "EyeOfCthulhu"), "applied");
        Check.True(npcs.GetValue(4) == null && npcs.GetValue(127) != null, "Infernum's list");
        Check.True(disabled.IsSupersetOf([4, 5, ServantType]), "Overhaul's set with ours");
        Check.True(new[] { 4, 5, ServantType }.All(type => !InstalledModTests.KeepsCalamitysAI(calamity, type)), "no AI of Calamity");

        Check.Equal(1, InstalledModTests.HooksOn(LifeTests.Defaults), "the hook for the life of bosses");

        // The game is closed without leaving the world: the others first, then our hooks, then we.
        overrides.GetMethod("Unload", Any).Invoke(System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(overrides), null);
        foreach (var list in lists)
            list.SetValue(null, null);
        foreach (var method in hooked)
            DetourManager.GetDetourInfo(method).Detours.Single().Undo();
        system.Unload();
        Check.Equal(0, InstalledModTests.HooksOn(LifeTests.Defaults) + InstalledModTests.HooksOn(calamity.GetType("CalamityMod.NPCs.CeaselessVoid.CeaselessVoid", true).GetMethod("AI", Any)), "hooks left for the life of bosses");
        foreach (var method in hooked)
            Check.Equal(0, DetourManager.GetDetourInfo(method).Detours.Count(), "hooks left on " + method.Name);
        Check.Equal(null, InstalledModTests.Read(calamity, overrides.FullName, "ModifyAIOverride"), "Calamity's event");
        Check.Equal(disabledBefore, string.Join(" ", disabled), "Overhaul's set");
        loaded.Clear();
    }
}
}
