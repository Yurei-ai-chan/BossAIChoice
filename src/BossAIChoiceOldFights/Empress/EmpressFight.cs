using Terraria;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Empress;

/// <summary>
/// What belongs to the whole fight on the computer of a player, and not to one NPC: the colours over the screen and the camera of the grab
/// and of the death scene. Outside of a fight nothing here does anything.
/// </summary>
internal sealed class EmpressFight : ModSystem
{
    // Longer than any of her projectiles lives
    const int Afterglow = 660;

    static int _glow;

    /// <summary>An Empress of ours is there. Never on a server, which has no use for it.</summary>
    public static bool IsOn { get; private set; }

    /// <summary>She is there, or something of hers may still be in the air.</summary>
    public static bool HasTraces => _glow > 0;

    /// <summary>She says so in each update.</summary>
    public static void Continue() => IsOn = !Main.dedServ;

    public override void Load() => Reset();

    // Before a world is loaded
    public override void ClearWorld() => Reset();

    public override void OnWorldUnload() => Reset();

    public override void PostUpdateNPCs()
    {
        // The colours need a moment to go away after the fight.
        if (IsOn || EmpressScreenFX.HasAny)
            EmpressScreenFX.Update();

        if (!IsOn)
        {
            if (_glow > 0)
                _glow--;
            return;
        }

        // She can go away without a word, so nobody else can end the fight.
        IsOn = false;
        _glow = Afterglow;
        EmpressOfLightAI holder = null, dying = null;
        foreach (var boss in EmpressOfLightAI.All())
        {
            IsOn = true;
            if (boss.IsHolding(Main.LocalPlayer))
                holder = boss;
            if (boss.InDeathScene)
                dying = boss;
        }
        EmpressGrabCutscene.Follow(holder);
        EmpressDeathCutscene.Follow(dying);
    }

    static void Reset()
    {
        IsOn = false;
        _glow = 0;
        EmpressScreenFX.Clear();
        EmpressGrabCutscene.Follow(null);
        EmpressDeathCutscene.Follow(null);
    }
}
