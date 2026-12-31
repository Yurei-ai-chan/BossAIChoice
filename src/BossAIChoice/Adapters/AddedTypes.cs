using System;
using System.Collections.Generic;

namespace BossAIChoice.Adapters;

/// <summary>Adds types to a set of another mod. Takes out again only what it added: some types may have been in there before.</summary>
internal sealed class AddedTypes(Func<HashSet<int>> set)
{
    readonly HashSet<int> _added = [];

    public void Add(int[] types)
    {
        var target = set();
        foreach (int type in types)
        {
            if (target.Add(type))
                _added.Add(type);
        }
    }

    public void Remove(int[] types)
    {
        foreach (int type in types)
        {
            if (_added.Remove(type))
                set()?.Remove(type);
        }
    }
}
