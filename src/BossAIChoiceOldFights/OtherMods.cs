using System;
using System.Reflection;
using BossAIChoiceOldFights.Prime;
using Terraria;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights;

/// <summary>What the old fight asks other mods. Without Calamity or Infernum every answer is no.</summary>
internal static class OtherMods
{
    static Mod _calamity;
    static Mod _infernum;
    static Func<bool> _brutalWorld;
    static Func<bool> _asuraWorld;
    static Func<bool> _earlyHardmodeRework;
    static Func<bool> _screenMayShake;

    /// <summary>What is missing in Calamity Overhaul, or null.</summary>
    public static string Missing => _brutalWorld == null ? "GameModeSystem.BrutalActive" : null;

    /// <summary>The mode of Calamity Overhaul. Its Skeletron Prime has less life than usual with it.</summary>
    public static bool BrutalWorld => _brutalWorld?.Invoke() == true;

    /// <summary>The next step after Brutal World, which stays on with it.</summary>
    public static bool AsuraWorld => _asuraWorld?.Invoke() == true;

    public static bool BossRush => Is("bossrush");

    public static bool DeathMode => Is("death");

    public static bool Revengeance => Is("revengeance");

    /// <summary>During a boss every hit kills, however small it is. Only other mods can still turn it on.</summary>
    public static bool Armageddon => Is("armageddon");

    public static bool InfernumMode => _infernum?.Call("GetInfernumActive") is true;

    /// <summary>A setting of Calamity: the first mechanical bosses are weaker.</summary>
    public static bool EarlyHardmodeRework => _earlyHardmodeRework?.Invoke() == true;

    /// <summary>A setting of Calamity Overhaul, for the player of this computer.</summary>
    public static bool ScreenMayShake => _screenMayShake?.Invoke() != false;

    /// <summary>For this update.</summary>
    public static void GiveInfiniteFlight(Player player) => _calamity?.Call("InfiniteFlight", player, true);

    /// <summary>Once, when all mods have their settings.</summary>
    public static void Find()
    {
        ModLoader.TryGetMod("CalamityMod", out _calamity);
        ModLoader.TryGetMod("InfernumMode", out _infernum);
        ModLoader.TryGetMod(OverhaulAssets.Overhaul, out var overhaul);
        _earlyHardmodeRework = Setting(_calamity, "CalamityMod.CalamityServerConfig", "EarlyHardmodeProgressionRework");
        _screenMayShake = Setting(overhaul, "CalamityOverhaul.Common.CWRClientConfig", "ScreenVibration");
        var modes = overhaul?.Code.GetType("CalamityOverhaul.Content.GameModes.GameModeSystem");
        _brutalWorld = Getter(modes, "BrutalActive", null);
        _asuraWorld = Getter(modes, "AsuraActive", null);
    }

    public static void Forget()
    {
        _calamity = _infernum = null;
        _brutalWorld = _asuraWorld = _earlyHardmodeRework = _screenMayShake = null;
    }

    static bool Is(string difficulty) => _calamity?.Call("DifficultyActive", difficulty) is true;

    /// <summary>A setting of a mod whose settings can be reached through a static "Instance". Null if there is no such setting.</summary>
    static Func<bool> Setting(Mod mod, string typeName, string name)
    {
        const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
        var type = mod?.Code.GetType(typeName);
        var settings = type?.GetField("Instance", Static)?.GetValue(null) ?? type?.GetProperty("Instance", Static)?.GetValue(null);
        return settings == null ? null : Getter(type, name, settings);
    }

    /// <param name="owner">Null for a static property.</param>
    static Func<bool> Getter(Type type, string name, object owner)
    {
        var getter = type?.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)?.GetGetMethod(true);
        return getter != null && getter.ReturnType == typeof(bool) && getter.IsStatic == (owner == null) ? getter.CreateDelegate<Func<bool>>(owner) : null;
    }
}
