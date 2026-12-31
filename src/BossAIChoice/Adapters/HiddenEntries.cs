using System;
using System.Collections;
using System.Collections.Generic;

namespace BossAIChoice.Adapters;

/// <summary>Takes entries out of an array of another mod, keeps them, and puts the same objects back.</summary>
internal sealed class HiddenEntries(Func<Array> array)
{
    readonly Dictionary<int, object> _kept = [];

    public void Hide(int[] indexes)
    {
        if (indexes.Length == 0)
            return;
        var target = array();
        foreach (int index in indexes)
        {
            // Not every type has an entry, and an NPC of a mod can be beyond the end.
            if (index >= target.Length || target.GetValue(index) is not { } entry)
                continue;
            _kept[index] = entry;
            target.SetValue(null, index);
        }
    }

    public void PutBack(int[] indexes)
    {
        foreach (int index in indexes)
        {
            // Somebody else's new entry stays.
            if (_kept.Remove(index, out object entry) && array() is { } target && index < target.Length && target.GetValue(index) == null)
                target.SetValue(entry, index);
        }
    }
}

/// <summary>The same for a dictionary with numbers as keys. It can be one that a choice does without.</summary>
/// <param name="dictionary">Null when there is none.</param>
internal sealed class HiddenKeys(Func<IDictionary> dictionary)
{
    readonly Dictionary<int, object> _kept = [];

    public void Hide(int[] keys)
    {
        if (dictionary?.Invoke() is not { } target)
            return;
        foreach (int key in keys)
        {
            if (!target.Contains(key))
                continue;
            _kept[key] = target[key];
            target.Remove(key);
        }
    }

    public void PutBack(int[] keys)
    {
        foreach (int key in keys)
        {
            if (_kept.Remove(key, out object entry) && dictionary() is { } target && !target.Contains(key))
                target.Add(key, entry);
        }
    }
}
