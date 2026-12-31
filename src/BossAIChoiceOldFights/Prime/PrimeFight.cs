using Terraria;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime;

/// <summary>
/// What belongs to the whole fight and not to one NPC, on the server and on every client. Outside of a fight all of it is empty,
/// and none of our hooks does anything.
/// </summary>
internal sealed class PrimeFight : ModSystem
{
    /// <summary>A head of ours is there.</summary>
    public static bool IsOn { get; private set; }

    // Places of the arms in Main.npc, or -1
    public static int Cannon { get; set; }
    public static int Vice { get; set; }
    public static int Saw { get; set; }
    public static int Laser { get; set; }

    /// <summary>How many storm centers are there. Counted by the head in each update.</summary>
    public static int StormCount { get; set; }

    /// <summary>The head says so in each update.</summary>
    public static void Continue() => IsOn = true;

    public override void Load() => Reset();

    // Before a world is loaded
    public override void ClearWorld() => Reset();

    public override void OnWorldUnload() => Reset();

    // A head can go away without a word, so nobody else can end the fight.
    public override void PostUpdateNPCs()
    {
        if (!IsOn)
            return;

        var head = FindHead();
        if (head == null)
            Reset();
        else
            PrimeDeathCutscene.Follow(head);
    }

    /// <summary>The first head of ours, or null.</summary>
    public static HeadPrimeAI FindHead()
    {
        foreach (var npc in Main.ActiveNPCs)
        {
            if (npc.type == Terraria.ID.NPCID.SkeletronPrime && npc.TryGetOverride<HeadPrimeAI>(out var head))
                return head;
        }
        return null;
    }

    static void Reset()
    {
        IsOn = false;
        Cannon = Vice = Saw = Laser = -1;
        StormCount = 0;
        MechBossVisualState.Clear();
        PrimeDeathCutscene.Follow(null);
    }
}
