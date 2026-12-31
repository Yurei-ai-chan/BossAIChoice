// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Core/IEmpressState.cs and States/EmpressConnectorState.cs at commit 0d48d1651f.

namespace BossAIChoiceOldFights.Empress.Core;

/// <summary>Her states, as they are in npc.ai[2]</summary>
internal enum EmpressStateIndex : int
{
    Intro = 0,
    Connector = 1,
    PrismRings = 2,
    LanceGrid = 3,
    SwordRain = 4,
    RadiantDance = 5,
    ConvergingCage = 6,
    InterferenceWeave = 7,
    CrescentDash = 8,
    EverlastingBloom = 9,
    PhaseTransition = 10,
    PrismOverdrive = 11,
    Despawn = 12,
    Death = 13,
    LightBindWaltz = 14,
}

/// <summary>In which order her attacks come. The other states come when her life, the cage or the players ask for them.</summary>
internal static class EmpressOrder
{
    internal static readonly EmpressStateIndex[] FirstPhase = [
        EmpressStateIndex.PrismRings,
        EmpressStateIndex.CrescentDash,
        EmpressStateIndex.SwordRain,
        EmpressStateIndex.LanceGrid,
        EmpressStateIndex.InterferenceWeave,
        EmpressStateIndex.CrescentDash,
        EmpressStateIndex.ConvergingCage,
        EmpressStateIndex.RadiantDance,
    ];

    internal static readonly EmpressStateIndex[] SecondPhase = [
        EmpressStateIndex.LanceGrid,
        EmpressStateIndex.PrismRings,
        EmpressStateIndex.CrescentDash,
        EmpressStateIndex.EverlastingBloom,
        EmpressStateIndex.SwordRain,
        EmpressStateIndex.InterferenceWeave,
        EmpressStateIndex.CrescentDash,
        EmpressStateIndex.ConvergingCage,
        EmpressStateIndex.RadiantDance,
        EmpressStateIndex.SwordRain,
    ];

    /// <param name="count">How many attacks there were in this phase.</param>
    public static EmpressStateIndex Attack(bool secondPhase, int count) {
        EmpressStateIndex[] order = secondPhase ? SecondPhase : FirstPhase;
        return order[count % order.Length];
    }
}
