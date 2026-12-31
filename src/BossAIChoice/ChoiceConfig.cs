using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using BossAIChoice.Core;
using Newtonsoft.Json;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace BossAIChoice;

/// <summary>Whose AI each boss should use. Read live, so a change counts from the next spawn.</summary>
/// <remarks>Each boss has a field with the key of its <see cref="BossGroup"/>, in the order of <see cref="BossTable"/>. The first option of each enum is its default.</remarks>
public sealed class ChoiceConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [Header("HowItWorks")]
    [DrawTicks]
    public AiOwner Default;

    [Header("VanillaBosses")]
    [DrawTicks]
    public BossChoice KingSlime;

    [DrawTicks]
    public BossChoice
        EyeOfCthulhu,
        EaterOfWorlds,
        BrainOfCthulhu,
        QueenBee,
        Skeletron,
        Deerclops,
        WallOfFlesh,
        QueenSlime,
        Twins,
        Destroyer,
        SkeletronPrime;

    [DrawTicks]
    public MechdusaChoice Mechdusa;

    [DrawTicks]
    public BossChoice
        Plantera,
        Golem,
        DukeFishron,
        EmpressOfLight,
        LunaticCultist,
        MoonLord;

    [Header("CalamityBosses")]
    [DrawTicks]
    public CalamityBossChoice DesertScourge;

    [DrawTicks]
    public CalamityBossChoice
        Crabulon,
        HiveMind,
        Perforators,
        SlimeGod,
        Cryogen,
        AquaticScourge,
        BrimstoneElemental,
        CalamitasClone,
        Leviathan,
        AstrumAureus,
        PlaguebringerGoliath,
        Ravager,
        AstrumDeus,
        ProfanedGuardians,
        Dragonfolly,
        Providence,
        CeaselessVoid,
        StormWeaver,
        Signus,
        Polterghast,
        OldDuke,
        DevourerOfGods,
        Yharon,
        ExoMechs,
        SupremeCalamitas,
        PrimordialWyrm;

    Dictionary<string, string> _fromAddons;

    /// <summary>
    /// By the key of the boss, the id of an AI from an add-on. It counts before the field, which stays as it was. Null when there is
    /// none, so that the file is the same as without add-ons. Never changed, only replaced: the copies of the game share it.
    /// </summary>
    [JsonProperty(nameof(FromAddons)), JsonConverter(typeof(AddedConverter))]
    Dictionary<string, string> FromAddons
    {
        get => _fromAddons;
        set => _fromAddons = value is { Count: > 0 } ? value : null;
    }

    static readonly Dictionary<string, Func<ChoiceConfig, AiOwner?>> Fields = typeof(ChoiceConfig)
        .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
        .Where(field => field.Name != nameof(Default))
        .ToDictionary(field => field.Name, ReaderOf);

    /// <summary>The bosses with a field, in the order of the page.</summary>
    internal static IEnumerable<string> Keys => Fields.Keys;

    /// <summary>The boss's own choice, or the default when it has none.</summary>
    internal (AiOwner Owner, bool ByDefault) ChoiceFor(BossGroup group) => Fields[group.Key](this) is { } own ? (own, false) : (Default, true);

    /// <summary>The id of the AI from an add-on that was chosen for the boss, or null. Its add-on may be gone.</summary>
    internal string AddedFor(string boss) => FromAddons?.GetValueOrDefault(boss);

    /// <param name="id">Null when the field counts again.</param>
    internal void SetAdded(string boss, string id)
    {
        var changed = new Dictionary<string, string>(FromAddons ?? []);
        changed.Remove(boss);
        if (id != null)
            changed.Add(boss, id);
        FromAddons = changed;
    }

    /// <summary>Quick enough for every tick. So it does not matter who changes a field, and how.</summary>
    internal bool IsAllAuto
    {
        get
        {
            // Also when the add-on is gone. That is rare, and then the decision finds out.
            if (FromAddons != null)
                return false;
            foreach (var (_, choiceOf) in Fields)
            {
                if ((choiceOf(this) ?? Default) != AiOwner.Auto)
                    return false;
            }
            return true;
        }
    }

    // An option means the owner of the same name. The one without is UseDefault.
    static Func<ChoiceConfig, AiOwner?> ReaderOf(FieldInfo field)
    {
        var owners = Enum.GetValues(field.FieldType).Cast<object>().ToDictionary(Convert.ToInt32, option => Enum.TryParse(option.ToString(), out AiOwner owner) ? owner : (AiOwner?)null);
        var config = Expression.Parameter(typeof(ChoiceConfig));
        var read = Expression.Lambda<Func<ChoiceConfig, int>>(Expression.Convert(Expression.Field(config, field), typeof(int)), config).Compile();
        return config => owners.GetValueOrDefault(read(config));
    }

    public override bool AcceptClientChanges(ModConfig pendingConfig, int whoAmI, ref NetworkText message) => Accept(Mod, whoAmI, ref message);

    /// <summary>For both pages: on a server they count for everybody. So the same player may change them as with Calamity's setting, and the host.</summary>
    internal static bool Accept(Mod mod, int whoAmI, ref NetworkText message)
    {
        if (Main.netMode == NetmodeID.SinglePlayer || whoAmI == 0 || NetMessage.DoesPlayerSlotCountAsAHost(whoAmI))
            return true;
        message = NetworkText.FromKey(mod.GetLocalizationKey("Status.OnlyHost"));
        return false;
    }
}
