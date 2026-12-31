using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace BossAIChoice.Core;

/// <summary>What a loaded mod has registered, by the folder it is in. A folder is a namespace.</summary>
/// <param name="npcs">All NPCs of the mod.</param>
/// <param name="folders">Every folder that has any class in it.</param>
/// <param name="findProjectile">Returns the type for a name, or null.</param>
internal sealed class ModContents(IEnumerable<ModContents.Npc> npcs, IEnumerable<string> folders, Func<string, int?> findProjectile)
{
    /// <param name="Name">The name it is registered with, which can differ from that of its class.</param>
    public readonly record struct Npc(string Folder, string Name, int Type);

    readonly Npc[] _npcs = [.. npcs];
    readonly HashSet<string> _folders = [.. folders];

    public Func<string, int?> FindProjectile { get; } = findProjectile;

    public bool HasFolder(string folder) => _folders.Any(found => IsIn(found, folder, orBelow: true));

    public Dictionary<string, int> NpcsIn(string folder, bool orBelow = false) =>
        _npcs.Where(npc => IsIn(npc.Folder, folder, orBelow)).ToDictionary(npc => npc.Name, npc => npc.Type);

    public int? FindNpc(string name)
    {
        foreach (var npc in _npcs)
        {
            if (npc.Name == name)
                return npc.Type;
        }
        return null;
    }

    public static IEnumerable<string> FoldersOf(Assembly code)
    {
        Type[] types;
        try
        {
            types = code.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            // Classes for yet another mod that is not loaded.
            types = e.Types;
        }
        return types.Select(type => type?.Namespace).Where(name => name != null);
    }

    static bool IsIn(string found, string folder, bool orBelow) =>
        found == folder || orBelow && found != null && found.StartsWith(folder + ".", StringComparison.Ordinal);
}
