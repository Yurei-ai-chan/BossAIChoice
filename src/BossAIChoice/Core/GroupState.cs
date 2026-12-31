using System;

namespace BossAIChoice.Core;

/// <summary>What a boss should use and how much life it should get, and what it does have. The second never changes while a part of the boss is alive.</summary>
internal sealed class GroupState(BossGroup group)
{
    public BossGroup Group { get; } = group;

    public Decision Wanted { get; private set; }

    public AiOwner Applied { get; private set; }

    /// <summary>The AI from an add-on that the boss has now, or null. Then <see cref="Applied"/> is what it is based on.</summary>
    public AddedAI Added { get; private set; }

    /// <summary>For the log and for other mods.</summary>
    public string Name => Added?.Id ?? Applied.ToString();

    /// <summary>The mods leave <see cref="BossGroup.SharedPart"/> alone too. Only during the fight.</summary>
    public bool HasShared { get; set; }

    /// <summary>A mod did not let go of them, so all mods have them back until the next fight.</summary>
    public bool IsSharedRefused { get; set; }

    /// <summary>The next spawn will use something else than now.</summary>
    public bool IsPending => (Applied, Added) != (Wanted.Owner, Wanted.Added);

    /// <summary>What the next one gets as its life.</summary>
    public LifeDecision WantedLife { get; private set; }

    /// <summary>What the boss gets now. Everything that belongs to one fight has the same factor.</summary>
    public LifeDecision Life { get; private set; }

    /// <summary>What the life is multiplied with, in place of Calamity's setting. Null when we do not touch it.</summary>
    public float? LifeFactor => Life.Factor;

    public bool IsLifePending => Life != WantedLife;

    /// <summary>Everything is as it was without us, and nothing else is wanted.</summary>
    public bool IsUntouched => Applied == AiOwner.Auto && !IsPending && Life == default && !IsLifePending;

    public void Want(Decision decision) => Wanted = decision;

    public void WantLife(LifeDecision life) => WantedLife = life;

    /// <summary>Only when nothing of the boss is alive, or when it has got the new life already.</summary>
    public void TakeLife() => Life = WantedLife;

    /// <summary>Says whether <see cref="Applied"/> or <see cref="Added"/> has changed.</summary>
    /// <param name="isAlive">Only asked when there is something to change.</param>
    public bool Update(Func<BossGroup, bool> isAlive)
    {
        if (!IsPending || isAlive(Group))
            return false;
        (Applied, Added) = (Wanted.Owner, Wanted.Added);
        return true;
    }

    /// <summary>For Mechdusa, who comes when her parts may have other choices. What she needs cannot wait.</summary>
    public void Force(AiOwner owner, LifeDecision life, AddedAI added = null) => (Applied, Life, Added) = (owner, life, added);

    /// <summary>Everything is as it was without us.</summary>
    public void Reset()
    {
        Wanted = default;
        (Applied, Added) = (AiOwner.Auto, null);
        HasShared = IsSharedRefused = false;
        Life = WantedLife = default;
    }
}
