using System;

namespace BossAIChoiceOldFights.Cultist;

/// <summary>Life, defence and the limits that decide what he does next, without anything of the game.</summary>
internal static class CultistNumbers
{
    /// <summary>With so little life left his death scene begins.</summary>
    public const int DeathSceneLife = 10;

    /// <summary>As in Calamity Overhaul today, so that he lasts as long as the bosses around him.</summary>
    /// <param name="life">What he has without us.</param>
    public static int Life(int life, bool brutalWorld) => brutalWorld ? (int)(life * 1.6f) : life;

    /// <summary>While he staggers he has none. Whoever found him among his clones or stopped the ritual gets this as the reward.</summary>
    public static int Defense(int defense, bool staggered, bool secondPhase) => staggered ? 0 : secondPhase ? (int)(defense * 0.8f) : defense;

    public static bool IsSecondPhase(int life, int lifeMax) => life < lifeMax * 0.5f;

    public static bool IsCataclysmDue(int life, int lifeMax) => life < lifeMax * 0.28f;

    /// <summary>Whether he took enough among his clones to be seen through.</summary>
    public static bool IsSeenThrough(int hurt, int lifeMax) => hurt >= lifeMax * 0.03f;

    /// <summary>Whether he took enough during the ritual to break it off.</summary>
    public static bool IsRitualStopped(int hurt, int lifeMax) => hurt >= lifeMax * 0.08f;

    /// <summary>He gets angry when his target is too far away. The way back is longer, so that this does not change all the time at the limit.</summary>
    public static bool IsAngry(bool angry, float distance) => angry ? distance >= 4600f : distance > 5600f;

    public static int ProjectileDamage(int damage, bool angry) => angry ? (int)(damage * 1.5f) : damage;

    /// <summary>What the three hits of his grab take: twice the shadow of the dragon, then the light. The same in every world and with any armour.</summary>
    public static readonly int[] GrabHits = [64, 64, 84];

    /// <summary>What a hit of the grab takes from a player with so much life. At least 1 is left.</summary>
    public static int GrabDamage(int hit, int life) => Math.Min(hit, Math.Max(life - 1, 0));
}
