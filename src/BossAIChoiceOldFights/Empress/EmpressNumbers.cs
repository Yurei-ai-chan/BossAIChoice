using System;

namespace BossAIChoiceOldFights.Empress;

/// <summary>Life, limits, speed and the grab, without anything of the game.</summary>
internal static class EmpressNumbers
{
    /// <summary>With so little life left her death scene begins.</summary>
    public const int DeathSceneLife = 10;

    /// <summary>She leaves when everybody is farther away than this, as in the game.</summary>
    public const float LeavesAt = 6400f;

    /// <summary>By what the game multiplies the life of the Empress in a world.</summary>
    /// <param name="mode">What the world does to the life of every enemy: 1 in classic, 2 in expert, 3 in master, 1 more for the worthy.</param>
    /// <param name="strength">The slider of a journey world, otherwise 1.</param>
    public static float LifeFactor(float mode, float strength, bool expert, bool master)
        => mode * strength * (expert ? 0.7f : 1f) * (master ? 0.85f : 1f);

    /// <summary>
    /// The rule of Brutal World for the bosses on its list, which she is not on: the life of a master world everywhere, times 1.5, with
    /// Asura times 2, and that for the worthy times 3. Without it she would be the only boss of her time that stays as weak as before.
    /// </summary>
    /// <param name="life">What she has before the game multiplies it.</param>
    /// <param name="factor">What the game does with it in this world, <see cref="LifeFactor"/>.</param>
    /// <param name="masterFactor">The same in a master world.</param>
    public static int LifeInBrutalWorld(int life, float factor, float masterFactor, bool asura, bool forTheWorthy)
    {
        float brutal = !asura ? 1.5f : forTheWorthy ? 3f : 2f;
        return (int)MathF.Round(life * Math.Max(1f, masterFactor / factor) * brutal);
    }

    public static int Defense(int defense, bool secondPhase) => secondPhase ? (int)(defense * 1.2f) : defense;

    public static bool IsTransitionDue(int life, int lifeMax) => life <= lifeMax * 0.5f;

    public static bool IsOverdriveDue(int life, int lifeMax, bool deathMode) => life <= lifeMax * (deathMode ? 0.3f : 0.25f);

    /// <summary>
    /// What the game asks about the Terraprisma, in npc.ai[3]: 2 if the sun shone before anybody had hurt her. There she leaves when it goes
    /// down. Here she stays, so the 2 goes away instead, and the rule is the same: all of it by day.
    /// </summary>
    /// <param name="form">With 1 for the second phase, which stays.</param>
    public static int Form(int form, bool day, bool unhurt) => !day ? form & ~2 : unhurt ? form | 2 : form;

    /// <summary>How long everything takes. She is faster by day and in Death Mode.</summary>
    public static float Tempo(bool day, bool deathMode) => (day ? 0.8f : 1f) * (deathMode ? 0.88f : 1f);

    public static int Scaled(int frames, float tempo) => Math.Max(8, (int)(frames * tempo));

    /// <summary>For how long the bolts of a cage wait and fly until they are at the ring in its middle.</summary>
    /// <param name="hold">How long they wait. They already creep then, and need ten more updates to be at full speed.</param>
    public static int ClosureDelay(float radius, float captureRadius, float speed, int hold)
    {
        float way = radius - captureRadius - hold * speed * 0.05f;
        for (int i = 1; i <= 10; i++)
            way -= Math.Clamp(i / 10f, 0.05f, 1f) * speed;
        return hold + 10 + (int)Math.Ceiling(Math.Max(way, 0f) / speed);
    }

    /// <summary>What a hit of the grab takes: a part of the whole life, whatever the armour is. It never kills.</summary>
    /// <param name="burst">The last hit, with which she throws the player away.</param>
    public static int GrabDamage(int lifeMax, int life, bool burst, bool day)
    {
        float part = burst ? day ? 0.22f : 0.17f : day ? 0.13f : 0.11f;
        return Math.Min(Math.Max((int)(lifeMax * part), 60), Math.Max(life - 1, 0));
    }
}
