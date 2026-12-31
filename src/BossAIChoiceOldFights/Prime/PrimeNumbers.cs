namespace BossAIChoiceOldFights.Prime;

/// <summary>Life and damage, without anything of the game.</summary>
internal static class PrimeNumbers
{
    public const int HeadDefenseInBrutalWorld = 20;

    /// <summary>As in Calamity Overhaul today. By then Brutal World has already given him more life than usual.</summary>
    /// <param name="life">What he has without us.</param>
    public static int HeadLife(int life, bool brutalWorld) => brutalWorld ? (int)(life * 0.7f) : life;

    /// <summary>As helpers of Skeletron Prime, the Twins have less life.</summary>
    public static int EyeLife(int life) => (int)(life * 0.8f);

    /// <param name="damage">The contact damage of whoever shoots. The game multiplies the damage of hostile projectiles again.</param>
    public static int ProjectileDamage(int damage, bool expert, bool master)
    {
        damage /= 2;
        if (expert)
            damage = (int)(damage * 0.75f);
        if (master)
            damage = (int)(damage * 0.75f);
        return damage;
    }
}
