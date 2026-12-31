using System;
using System.Collections.Generic;
using System.Linq;
using BossAIChoice.Core;
using Terraria.Localization;
using Terraria.ModLoader;

namespace BossAIChoice;

/// <summary>One more AI for a boss, from an add-on. It appears among the options of that boss on our settings page.</summary>
public abstract class AddedAI : ModType, ILocalizedModType
{
    /// <summary>Every one that the game has loaded, also those that <see cref="ChoiceSystem.Start"/> refuses. All add-ons load after us.</summary>
    internal static readonly List<AddedAI> Registered = [];

    readonly Lazy<string> _problem;
    string _id;

    protected AddedAI() => _problem = new(AskForProblem);

    public string LocalizationCategory => "AddedAI";

    public virtual LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), PrettyPrintName);

    public virtual LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () => "");

    /// <summary>The key of the boss, as in our settings file: "SkeletronPrime".</summary>
    public abstract string Boss { get; }

    /// <summary>Bosses that this one calls into its fight, by their keys. While it is here with this AI, they belong to it, whatever was chosen for them.</summary>
    public virtual IReadOnlyList<string> Helpers => [];

    /// <summary>All other mods behave as with this choice, only that its own AI stays away. So the boss keeps the life and the damage of today's version.</summary>
    public virtual AiOwner Basis => AiOwner.Overhaul;

    /// <summary>What is missing for it, or null. Asked once, after all mods have loaded.</summary>
    public virtual string FindProblem() => null;

    /// <summary>Whether the boss with this key (<see cref="Boss"/> or one of <see cref="Helpers"/>) uses this AI. On a server and on every client it is already right when an NPC of that boss gets its defaults, and never changes while one of them is alive.</summary>
    public bool IsInForce(string boss) => ModContent.GetInstance<ChoiceSystem>()?.IsInForce(this, boss) == true;

    /// <summary>The name in the settings file, "Mod/Name". It is <see cref="ModType.FullName"/>, which makes a new text each time.</summary>
    internal string Id => _id ??= FullName;

    /// <summary>Its place among all that can be chosen. On a server and its clients the same, because they have the same mods.</summary>
    internal byte Number { get; set; }

    /// <summary>The answer of <see cref="FindProblem"/>. Only read for a boss that is about to use it: by then a world is there, and all mods have loaded.</summary>
    internal string Problem => _problem.Value;

    protected sealed override void Register()
    {
        ModTypeLookup<AddedAI>.Register(this);
        Registered.Add(this);
    }

    public sealed override void SetupContent()
    {
        // Asking for them once has the game write them into the files of the add-on.
        _ = (DisplayName, Tooltip);
        SetStaticDefaults();
    }

    string AskForProblem()
    {
        try
        {
            return FindProblem();
        }
        catch (Exception e)
        {
            return $"{Id}: {e.GetType().Name}: {e.Message}";
        }
    }

    /// <summary>Why it can never be chosen, or null. Only looks at what is the same on a server and its clients, because <see cref="Number"/> depends on it.</summary>
    internal string FindMistake()
    {
        try
        {
            if (Basis is not (AiOwner.Vanilla or AiOwner.Calamity or AiOwner.Overhaul))
                return $"{Basis} as its basis is not supported yet";
            foreach (string key in Helpers.Prepend(Boss))
            {
                if (Array.Find(BossTable.All, group => group.Key == key) is not { } group)
                    return $"there is no boss with the key {key}";
                if (group.IsMechdusa)
                    return "Mechdusa can neither have it nor help";
                if (group.IsOfCalamity && !group.Offered.Contains(Basis))
                    return $"{key} has no AI of {Basis} that it could be based on";
            }
            return Helpers.Contains(Boss) ? $"{Boss} cannot help itself" : null;
        }
        catch (Exception e)
        {
            return $"{e.GetType().Name}: {e.Message}";
        }
    }
}
