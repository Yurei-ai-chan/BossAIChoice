using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BossAIChoice.Core;

/// <summary>
/// What is in force on a server, for its clients. They follow it and decide nothing themselves. It has no version number: the game
/// only lets a player in who has the same version of the mod.
/// </summary>
internal sealed class ChoiceSnapshot : IEquatable<ChoiceSnapshot>
{
    /// <param name="HasShared">The mods leave <see cref="BossGroup.SharedPart"/> alone too.</param>
    /// <param name="Added">The AI from an add-on, or null.</param>
    internal readonly record struct Boss(AiOwner Applied, bool HasShared, LifeDecision Life, AddedAI Added = null);

    const byte SharedFlag = 1, FactorFlag = 2, AddedFlag = 4;

    readonly Boss[] _bosses;

    ChoiceSnapshot(Boss[] bosses, bool isMechdusaHere) => (_bosses, IsMechdusaHere) = (bosses, isMechdusaHere);

    public bool IsMechdusaHere { get; }

    /// <summary>By the place of the boss in the table. All that the server has not touched are the same as default.</summary>
    public Boss this[int place] => _bosses[place];

    public static ChoiceSnapshot Of(IReadOnlyCollection<GroupState> groups, bool isMechdusaHere) =>
        new([.. groups.Select(state => new Boss(state.Applied, state.HasShared && !state.IsSharedRefused, state.Life, state.Added))], isMechdusaHere);

    /// <summary>Nothing is touched.</summary>
    public static ChoiceSnapshot Empty(int count) => new(new Boss[count], false);

    /// <summary>Only the bosses that the server has touched. Without any of them it is two bytes.</summary>
    public void Write(BinaryWriter writer)
    {
        writer.Write(IsMechdusaHere);
        writer.Write((byte)_bosses.Count(boss => boss != default));
        for (int place = 0; place < _bosses.Length; place++)
        {
            if (_bosses[place] == default)
                continue;
            var (applied, hasShared, life, added) = _bosses[place];
            writer.Write((byte)place);
            writer.Write((byte)applied);
            writer.Write((byte)((hasShared ? SharedFlag : 0) | (life.Factor != null ? FactorFlag : 0) | (added != null ? AddedFlag : 0)));
            if (added != null)
                writer.Write(added.Number);
            if (life.Factor is not { } factor)
                continue;
            writer.Write(factor);
            writer.Write((byte)life.Source);
            writer.Write((byte)life.Owner);
        }
    }

    /// <summary>Always reads exactly what was written, also when there is something in it that we do not know.</summary>
    /// <param name="count">How many bosses there are.</param>
    /// <param name="ignored">Called for each boss that is left out, with a text for the log.</param>
    /// <param name="added">The AIs from add-ons, each at the place of its number. Null when there are none.</param>
    public static ChoiceSnapshot Read(BinaryReader reader, int count, Action<string> ignored, AddedAI[] added = null)
    {
        bool isMechdusaHere = reader.ReadBoolean();
        var bosses = new Boss[count];
        for (int left = reader.ReadByte(); left > 0; left--)
        {
            int place = reader.ReadByte();
            var applied = (AiOwner)reader.ReadByte();
            byte flags = reader.ReadByte();
            int? number = (flags & AddedFlag) == 0 ? null : reader.ReadByte();
            var life = (flags & FactorFlag) == 0 ? default : new LifeDecision(reader.ReadSingle(), (LifeSource)reader.ReadByte(), (AiOwner)reader.ReadByte());
            if (place < count && Enum.IsDefined(applied) && Enum.IsDefined(life.Source) && Enum.IsDefined(life.Owner) && !(number >= (added?.Length ?? 0)))
                bosses[place] = new Boss(applied, (flags & SharedFlag) != 0, life, number is { } known ? added[known] : null);
            else
                ignored($"boss {place} with the AI {applied}{(number != null ? $", the AI {number} from an add-on" : "")} and the life {life}");
        }
        return new ChoiceSnapshot(bosses, isMechdusaHere);
    }

    public bool Equals(ChoiceSnapshot other) => other != null && IsMechdusaHere == other.IsMechdusaHere && _bosses.AsSpan().SequenceEqual(other._bosses);

    public override bool Equals(object other) => Equals(other as ChoiceSnapshot);

    public override int GetHashCode() => HashCode.Combine(IsMechdusaHere, _bosses.Count(boss => boss != default));
}
