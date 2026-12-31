using Newtonsoft.Json;
using Terraria.ModLoader.Config;

namespace BossAIChoice.Core;

/// <summary>Whose AI a boss uses. Also the option for all bosses in the settings, so new ones go to the end.</summary>
[JsonConverter(typeof(NameConverter))]
public enum AiOwner
{
    /// <summary>Nothing is touched. The mods sort it out among themselves.</summary>
    Auto,
    Vanilla,
    Calamity,
    Infernum,
    Overhaul,
}

/// <summary>The options of a vanilla boss, with the names of <see cref="AiOwner"/>. New ones go to the end.</summary>
[JsonConverter(typeof(NameConverter)), CustomModConfigItem(typeof(ChoiceElement))]
public enum BossChoice
{
    UseDefault,
    Auto,
    Vanilla,
    Calamity,
    Infernum,
    Overhaul,
}

/// <summary>The same for Mechdusa.</summary>
[JsonConverter(typeof(NameConverter)), CustomModConfigItem(typeof(ChoiceElement))]
public enum MechdusaChoice
{
    UseDefault,
    Auto,
    Vanilla,
    Calamity,
}

/// <summary>The same for a boss of Calamity, which only two mods have an AI for.</summary>
[JsonConverter(typeof(NameConverter)), CustomModConfigItem(typeof(ChoiceElement))]
public enum CalamityBossChoice
{
    UseDefault,
    Auto,
    Calamity,
    Infernum,
}
