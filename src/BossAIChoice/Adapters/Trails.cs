using System.Collections.Generic;
using Terraria.ID;

namespace BossAIChoice.Adapters;

/// <summary>
/// How much of its path the game remembers for each type of NPC. Infernum and Calamity Overhaul change that for the whole game
/// when their AI is used, and leave it so. The next boss of the type then has the wrong length. For the Twins that is too short
/// for the game's own drawing, and the game removes an NPC that it cannot draw.
/// </summary>
internal sealed class Trails
{
    int[] _lengths, _modes;

    /// <summary>To be called before the first fight. Only the first time counts.</summary>
    public void Remember()
    {
        _lengths ??= (int[])NPCID.Sets.TrailCacheLength.Clone();
        _modes ??= (int[])NPCID.Sets.TrailingMode.Clone();
    }

    /// <summary>As it was before the first fight. A mod that uses its AI again changes it again. Not while one of them is alive.</summary>
    public void PutBack(IEnumerable<int> npcTypes)
    {
        if (_lengths == null)
            return;
        foreach (int type in npcTypes)
        {
            if (type >= _lengths.Length)
                continue;
            NPCID.Sets.TrailCacheLength[type] = _lengths[type];
            NPCID.Sets.TrailingMode[type] = _modes[type];
        }
    }
}
