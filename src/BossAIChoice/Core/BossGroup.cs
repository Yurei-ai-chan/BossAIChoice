using System;
using System.Collections.Generic;
using System.Linq;

namespace BossAIChoice.Core;

/// <summary>Something that a mod no longer has under this name. Without it, a choice cannot be carried out completely.</summary>
/// <param name="OnlyFor">The choice that needs it, or null when every choice does.</param>
internal sealed record Gap(AiOwner? OnlyFor, string What);

/// <summary>A boss with everything that has to follow the same AI.</summary>
/// <param name="Key">The name in the settings and for Mod.Call.</param>
/// <param name="NpcTypes">Only what exists for this boss alone: while one of them lives, the choice does not change. The boss itself comes first.</param>
/// <param name="ProjectileTypes">Projectiles whose AI Infernum replaces for this boss.</param>
/// <param name="Offered">Who has an AI for it. Auto is always possible.</param>
/// <param name="JoinsMechdusa">It can be one part of Mechdusa. While she is here, her choice counts for it and not its own.</param>
internal sealed record BossGroup(string Key, int[] NpcTypes, int[] ProjectileTypes, AiOwner[] Offered, bool JoinsMechdusa = false)
{
    const string CalamityNpcs = "CalamityMod.NPCs.", InfernumBosses = "InfernumMode.Content.BehaviorOverrides.BossAIs.";

    /// <summary>Only for Mechdusa: the keys of the bosses that are joined into her. All of her NPCs are theirs.</summary>
    public string[] JoinedFrom { get; init; } = [];

    public bool IsMechdusa => JoinedFrom.Length > 0;

    /// <summary>What a mod can have a problem with when it should leave this boss alone.</summary>
    public IEnumerable<string> Keys => JoinedFrom.Prepend(Key);

    // Other mods get the numbers of their NPCs anew each time the game loads. So the table has names, and Resolve looks them up.

    /// <summary>For a boss of Calamity: the name of the boss itself. It is in <see cref="CalamityFolder"/> with the rest of the fight.</summary>
    public string CalamityHead { get; init; }

    public string CalamityFolder { get; init; }

    /// <summary>Its fight is also in the folders below <see cref="CalamityFolder"/>.</summary>
    public bool HasFoldersBelow { get; init; }

    /// <summary>
    /// It only becomes a boss when somebody hits it. So Calamity's setting for the life of bosses never counts for it, whoever's AI it
    /// has. We leave that as it is, but our own numbers do count, for all of its body.
    /// </summary>
    public bool SleepsAtFirst { get; init; }

    /// <summary>In the same folder, but it lies around in the world and calls the boss.</summary>
    public string[] NotInTheFight { get; init; } = [];

    /// <summary>
    /// Overhaul's AI takes the place of Calamity's, but Calamity's stays on the NPC and still hears of its hits and its death. For this boss that
    /// ends the fight with errors. Infernum takes Calamity's AI off the NPC, but not where Infernum has to leave the boss alone.
    /// </summary>
    public bool ClearsCalamityForOverhaul { get; init; }

    /// <summary>For a vanilla boss: NPCs that only Calamity's AI for it brings into the fight.</summary>
    public string[] CalamityHelpers { get; init; } = [];

    /// <summary>With everything that only Infernum's AI brings into the fight. Many have only projectiles in there, and no NPC.</summary>
    public string InfernumFolder { get; init; }

    /// <summary>Calamity's projectiles that belong into <see cref="ProjectileTypes"/>.</summary>
    public string[] CalamityProjectiles { get; init; } = [];

    /// <summary>
    /// NPCs that also live in the world without the boss, or that another boss uses. They follow the choice only while the
    /// boss is alive, and never hold it back.
    /// </summary>
    public int[] Shared { get; init; } = [];

    /// <summary>The same for NPCs of Calamity.</summary>
    public string[] SharedOfCalamity { get; init; } = [];

    /// <summary>NPCs that bring the boss when they die. They follow the choice all the time, but never hold it back.</summary>
    public int[] Callers { get; init; } = [];

    /// <summary>
    /// The boss's projectiles that get another AI in Calamity's Revengeance, whoever has made them. Like the shared NPCs they
    /// follow the choice only during the fight: some have other uses too.
    /// </summary>
    public int[] CalmedProjectiles { get; init; } = [];

    /// <summary>
    /// The boss's projectiles that do something else to the player in Calamity's Revengeance. Also only during the fight. Not in
    /// <see cref="CalmedProjectiles"/> for that alone: Calamity gives some of them another AI in every world.
    /// </summary>
    public int[] HitProjectiles { get; init; } = [];

    /// <summary>
    /// With Infernum's AI, this boss can wait in the world without a fight. It does so as long as this place in the boss's
    /// <see cref="Terraria.NPC.ai"/> is 0. Null for all others.
    /// </summary>
    public int? WaitsWhileZero { get; init; }

    /// <summary>What <see cref="Resolve"/> did not find.</summary>
    public Gap[] Gaps { get; private init; } = [];

    /// <summary>What follows the choice only during the fight, or null. The mods get it like any other.</summary>
    public BossGroup SharedPart { get; private init; }

    public bool IsOfCalamity => CalamityHead != null;

    /// <summary>What the mods have to leave alone as long as the choice applies.</summary>
    public IEnumerable<int> FollowingTypes => NpcTypes.Concat(Callers);

    /// <summary>The same group with the NPCs of the loaded mods.</summary>
    /// <param name="contentsOf">Returns null for a mod that is not loaded.</param>
    public BossGroup Resolve(Func<AiOwner, ModContents> contentsOf)
    {
        var types = new List<int>(NpcTypes);
        var shared = new List<int>(Shared);
        var projectiles = new List<int>(ProjectileTypes);
        var gaps = new List<Gap>();

        if (contentsOf(AiOwner.Calamity) is { } calamity)
        {
            // What is missing of Calamity's own boss is missing for everybody.
            AiOwner? whoNeedsIt = IsOfCalamity ? null : AiOwner.Calamity;
            if (IsOfCalamity)
            {
                var folder = calamity.NpcsIn(CalamityNpcs + CalamityFolder, HasFoldersBelow);
                foreach (string name in NotInTheFight.Prepend(CalamityHead).Where(name => !folder.ContainsKey(name)))
                    gaps.Add(new(null, "CalamityMod/" + name));
                if (folder.TryGetValue(CalamityHead, out int head))
                    types.Add(head);
                types.AddRange(folder.Where(npc => npc.Key != CalamityHead && !NotInTheFight.Contains(npc.Key) && !SharedOfCalamity.Contains(npc.Key)).Select(npc => npc.Value));
            }
            Add(CalamityHelpers, calamity.FindNpc, types);
            Add(SharedOfCalamity, calamity.FindNpc, shared);
            Add(CalamityProjectiles, calamity.FindProjectile, projectiles);

            void Add(string[] names, Func<string, int?> find, List<int> found)
            {
                foreach (string name in names)
                {
                    if (find(name) is { } type)
                        found.Add(type);
                    else
                        gaps.Add(new(whoNeedsIt, "CalamityMod/" + name));
                }
            }
        }

        if (InfernumFolder != null && contentsOf(AiOwner.Infernum) is { } infernum)
        {
            string folder = InfernumBosses + InfernumFolder;
            if (infernum.HasFolder(folder))
                types.AddRange(infernum.NpcsIn(folder, orBelow: true).Values);
            else
                gaps.Add(new(AiOwner.Infernum, folder));
        }

        return this with
        {
            NpcTypes = [.. types],
            ProjectileTypes = [.. projectiles],
            Shared = [.. shared],
            CalmedProjectiles = [],
            HitProjectiles = [],
            SharedPart = shared.Count + CalmedProjectiles.Length + HitProjectiles.Length == 0 ? null : new BossGroup(Key + " (shared)", [.. shared], [], Offered)
            {
                CalmedProjectiles = CalmedProjectiles,
                HitProjectiles = HitProjectiles,
            },
            Gaps = [.. gaps],
        };
    }
}
