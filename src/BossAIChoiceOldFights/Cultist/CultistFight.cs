using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist;

/// <summary>
/// What belongs to the whole fight on the computer of a player, and not to one NPC: the veil over the screen and the camera of the grab.
/// Outside of a fight nothing here does anything.
/// </summary>
internal sealed class CultistFight : ModSystem
{
    /// <summary>A cultist of ours is there. Never on a server, which has no use for it.</summary>
    public static bool IsOn { get; private set; }

    /// <summary>He says so in each update.</summary>
    public static void Continue() => IsOn = !Main.dedServ;

    public override void Load() => Reset();

    // Before a world is loaded
    public override void ClearWorld() => Reset();

    public override void OnWorldUnload() => Reset();

    public override void PostUpdateNPCs()
    {
        // The veil needs a moment to go away after the fight.
        if (IsOn || CultistScreenFX.HasAny)
            CultistScreenFX.Update();

        if (!IsOn)
            return;

        // He can go away without a word, so nobody else can end the fight.
        IsOn = false;
        CultistBossAI holder = null;
        foreach (var npc in Main.ActiveNPCs)
        {
            if (npc.type != NPCID.CultistBoss || !npc.TryGetOverride<CultistBossAI>(out var boss))
                continue;
            IsOn = true;
            if (boss.IsHolding(Main.LocalPlayer))
                holder = boss;
        }
        CultistSacrificeCutscene.Follow(holder);
    }

    /// <summary>The cultist who holds this player with his grab right now, or null.</summary>
    public static CultistBossAI FindHolder(Player player)
    {
        if (!IsOn)
            return null;

        foreach (var npc in Main.ActiveNPCs)
        {
            if (npc.type == NPCID.CultistBoss && npc.TryGetOverride<CultistBossAI>(out var boss) && boss.IsHolding(player))
                return boss;
        }
        return null;
    }

    static void Reset()
    {
        IsOn = false;
        CultistScreenFX.Reset();
        CultistSacrificeCutscene.Follow(null);
    }
}
