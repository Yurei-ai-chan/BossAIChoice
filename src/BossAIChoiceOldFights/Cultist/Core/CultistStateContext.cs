// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/Core/CultistStateContext.cs at commit b1e67bdfad.

using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Cultist.Core;

internal enum CultistElement : int
{
    Fire = 0,
    Ice = 1,
    Thunder = 2,
}

internal static class CultistPalette
{
    internal static readonly Color FireDeep = new(150, 30, 20);
    internal static readonly Color FireMain = new(255, 110, 40);
    internal static readonly Color FireBright = new(255, 205, 110);
    internal static readonly Color IceDeep = new(30, 60, 140);
    internal static readonly Color IceMain = new(90, 180, 255);
    internal static readonly Color IceBright = new(210, 245, 255);
    internal static readonly Color ThunderDeep = new(80, 30, 150);
    internal static readonly Color ThunderMain = new(170, 110, 255);
    internal static readonly Color ThunderBright = new(235, 215, 255);

    internal static Color Deep(CultistElement e) => e switch {
        CultistElement.Fire => FireDeep,
        CultistElement.Ice => IceDeep,
        _ => ThunderDeep,
    };

    internal static Color Main(CultistElement e) => e switch {
        CultistElement.Fire => FireMain,
        CultistElement.Ice => IceMain,
        _ => ThunderMain,
    };

    internal static Color Bright(CultistElement e) => e switch {
        CultistElement.Fire => FireBright,
        CultistElement.Ice => IceBright,
        _ => ThunderBright,
    };

    /// <summary>Clones are paler. This is one of the two ways to tell him from them.</summary>
    internal static Color CloneMain(CultistElement e) {
        Color c = Main(e);
        float gray = (c.R + c.G + c.B) / 3f;
        return Color.Lerp(c, new Color(gray / 255f, gray / 255f, gray / 255f), 0.35f);
    }
}

/// <summary>What he does with his arms, and the frames of the game's picture for it.</summary>
internal static class CultistPose
{
    internal const int Float = 0;
    internal const int CastForward = 1;
    internal const int CastUp = 2;
    internal const int Scream = 3;
    internal const int Stand = 4;

    /// <summary>For so many updates a pose goes through its three frames.</summary>
    internal const int Length = 15;

    internal static Rectangle GetFrame(Texture2D texture, int npcType, int pose, int counter) {
        int cell = counter / 5;
        int row = pose switch {
            CastForward => 10 + cell,
            CastUp => 7 + cell,
            Scream => 13 + cell,
            Stand => 0,
            _ => 4 + cell,
        };
        int height = texture.Height / Main.npcFrameCount[npcType];
        return new Rectangle(0, row * height, texture.Width, height);
    }
}

/// <summary>What his states share. Marked with "server": a client does not know it.</summary>
internal class CultistStateContext : INpcStateContext
{
    public NPC Npc { get; set; }
    public Player Target { get; set; }
    public List<NPC> Clones { get; } = [];
    /// <summary>Death Mode or Boss Rush</summary>
    public bool IsDeathMode { get; set; }
    public bool IsPhase2 { get; set; }

    /// <summary>How long the server has been in the current state. Only for clients.</summary>
    public int StateClock { get; set; }
    /// <summary>Runs through the whole fight and is the same for everybody, unlike the clock of the game. It begins at a random place, so that nobody knows where in the ring he starts.</summary>
    public float FightClock { get; set; }

    // Server
    public bool PhaseTransitionDone { get; set; }
    public bool CataclysmUsed { get; set; }
    public bool DeathPerformanceFinished { get; set; }
    public int AttackCycleIndex { get; set; }

    public CultistElement Element { get; set; }
    /// <summary>His target is too far away: he cannot be hurt and hits harder.</summary>
    public bool Enraged { get; set; }

    /// <summary>What he has lost in this state. Server</summary>
    public int TrueBodyHurtAccum { get; set; }
    public int LifeSnapshot { get; set; }
    /// <summary>Updates in which he does nothing and has no defence</summary>
    public int StaggerTimer { get; set; }

    /// <summary>0 to 1</summary>
    public float RitualProgress { get; set; }
    /// <summary>The middle of the ritual, and of the grab</summary>
    public Vector2 RitualCenter { get; set; }
    /// <summary>How many clones were hit since the last update of the ritual. Server</summary>
    public int RitualPunishRequests { get; set; }

    public int GrabTargetIndex { get; set; } = -1;
    /// <summary>0: the seal still closes, 1: it has caught the player, 2: it missed</summary>
    public int GrabResult { get; set; }
    /// <summary>Server</summary>
    public int GrabCooldown { get; set; }
    /// <summary>For how long each player still has the brand. Server</summary>
    public int[] BrandTimers { get; } = new int[Main.maxPlayers];

    // How he looks and floats. Said again in each update.
    public int CastPose { get; set; }
    public float CastGlow { get; set; }
    public float ElementAura { get; set; }
    public Vector2 HoverAnchor { get; set; }
    public bool SkipDefaultHover { get; set; }

    // The large sigil that he stands on in some states
    public float StageSigilProgress { get; set; }
    public Vector2 StageSigilPos { get; set; }
    public float StageSigilRadius { get; set; } = 200f;
    public float StageSigilFlash { get; set; }
    public float StageSigilBreak { get; set; }
    public float StageSigilSpin { get; set; }
    public int FrameCounter { get; set; }

    public void RefreshClones() {
        Clones.Clear();
        foreach (var n in Main.ActiveNPCs) {
            if (n.type == NPCID.CultistBossClone && (int)n.ai[3] == Npc.whoAmI) {
                Clones.Add(n);
            }
        }
    }

    public int DesiredCloneCount => IsPhase2 ? 3 : 2;

    public void AdvanceElement() {
        Element = (CultistElement)(((int)Element + 1) % 3);
    }
}
