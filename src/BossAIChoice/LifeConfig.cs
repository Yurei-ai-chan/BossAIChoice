using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using BossAIChoice.Core;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.Config.UI;

namespace BossAIChoice;

/// <summary>How much life the bosses get, by their AI and for each of them. Read live, so a change counts from the next spawn.</summary>
/// <remarks>
/// The first four fields have the names of <see cref="AiOwner"/>. After that each boss has one with the key of its
/// <see cref="BossGroup"/>, in the order of <see cref="ChoiceConfig"/>. 0 means that it follows. See <see cref="LifeSteps"/>.
/// </remarks>
public sealed class LifeConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [Header("HowItWorks")]
    [CustomModConfigItem(typeof(LifeElement))]
    public float Vanilla;

    [CustomModConfigItem(typeof(LifeElement))]
    public float
        Calamity,
        Infernum,
        Overhaul;

    [Header("VanillaBosses")]
    [CustomModConfigItem(typeof(LifeElement))]
    public float KingSlime;

    [CustomModConfigItem(typeof(LifeElement))]
    public float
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
        SkeletronPrime,
        Mechdusa,
        Plantera,
        Golem,
        DukeFishron,
        EmpressOfLight,
        LunaticCultist,
        MoonLord;

    [Header("CalamityBosses")]
    [CustomModConfigItem(typeof(LifeElement))]
    public float DesertScourge;

    [CustomModConfigItem(typeof(LifeElement))]
    public float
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

    static readonly Dictionary<string, Func<LifeConfig, float>> Fields = typeof(LifeConfig)
        .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
        .ToDictionary(field => field.Name, ReaderOf);

    /// <summary>All fields, in the order of the page.</summary>
    internal static IEnumerable<string> Keys => Fields.Keys;

    /// <summary>The number that is set for a boss or for an AI. Null when it follows, and for a name that has no field.</summary>
    internal float? NumberOf(string name) => Fields.TryGetValue(name, out var read) ? LifeSteps.Read(read(this)) : null;

    /// <summary>Quick enough for every tick.</summary>
    internal bool HasNoNumber
    {
        get
        {
            foreach (var (_, read) in Fields)
            {
                if (read(this) != 0)
                    return false;
            }
            return true;
        }
    }

    static Func<LifeConfig, float> ReaderOf(FieldInfo field)
    {
        var config = Expression.Parameter(typeof(LifeConfig));
        return Expression.Lambda<Func<LifeConfig, float>>(Expression.Field(config, field), config).Compile();
    }

    public override bool AcceptClientChanges(ModConfig pendingConfig, int whoAmI, ref NetworkText message) => ChoiceConfig.Accept(Mod, whoAmI, ref message);
}

/// <summary>A slider over <see cref="LifeSteps"/>. A number between two steps, typed into the file, stays until somebody moves it.</summary>
internal sealed class LifeElement : RangeElement
{
    static int Last => LifeSteps.All.Length - 1;

    public override int NumberTicks => LifeSteps.All.Length;

    public override float TickIncrement => 1f / Last;

    protected override float Proportion
    {
        get => LifeSteps.Nearest((float)GetObject()) / (float)Last;
        set => SetObject(LifeSteps.All[(int)Math.Round(Math.Clamp(value, 0, 1) * Last)]);
    }

    public override void OnBind()
    {
        base.OnBind();
        string follows = Enum.TryParse(MemberInfo.Name, out AiOwner _) ? "Life.SameAsCalamity" : "Life.SameAsAbove";
        TextDisplayFunction = () => $"{Label}: {(LifeSteps.Read((float)GetObject()) is { } factor ? Text("Life.Factor", LifeSteps.Text(factor)) : Text(follows))}";
    }

    static string Text(string key, params object[] args) => ModContent.GetInstance<BossAIChoiceMod>().GetLocalization(key).Format(args);
}
