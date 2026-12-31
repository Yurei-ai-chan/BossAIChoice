using System;
using System.Collections.Generic;
using System.Linq;
using BossAIChoice.Core;

namespace BossAIChoice;

/// <summary>What /bossai says. So many bosses are too many for a line each, so bosses in the same state share one.</summary>
/// <param name="groups">With an up-to-date decision.</param>
/// <param name="choiceOf">The boss's own choice, or the default. With an AI from an add-on, what it is based on.</param>
/// <param name="text">Returns a text of ours by its key, with the values put in.</param>
internal sealed class StatusReport(IReadOnlyCollection<GroupState> groups, Func<BossGroup, AiOwner> choiceOf, Func<string, object[], string> text)
{
    /// <param name="all">Also name the bosses on Auto.</param>
    public IEnumerable<string> Lines(bool all)
    {
        foreach (var inUse in groups.Where(state => state.Applied != AiOwner.Auto).GroupBy(state => (Owner: state.Applied, state.Added)).OrderBy(found => found.Key.Owner).ThenBy(found => found.Key.Added?.Number))
            yield return Text("Status.InUse", NameOf(inUse.Key.Owner, inUse.Key.Added), Names(inUse));

        foreach (var pending in groups.Where(state => state.IsPending).GroupBy(state => (state.Wanted.Owner, state.Wanted.Added)).OrderBy(found => found.Key.Owner).ThenBy(found => found.Key.Added?.Number))
            yield return Text("Status.Pending", NameOf(pending.Key.Owner, pending.Key.Added), Names(pending));

        foreach (var given in groups.Where(state => state.LifeFactor != null).GroupBy(state => state.Life).OrderBy(found => found.Key.Source).ThenBy(found => found.Key.Factor))
            yield return Text("Status.Life", LifeSteps.Text(given.Key.Factor.Value), SourceOf(given.Key), NamesOrNumber(given));
        foreach (var pending in groups.Where(state => state.LifeFactor != state.WantedLife.Factor).GroupBy(state => state.WantedLife).OrderBy(found => found.Key.Source).ThenBy(found => found.Key.Factor))
        {
            yield return pending.Key.Factor is { } factor
                ? Text("Status.LifePending", LifeSteps.Text(factor), SourceOf(pending.Key), NamesOrNumber(pending))
                : Text("Status.LifeUntouched", NamesOrNumber(pending));
        }

        // The reason of a boss that is still in use counts from its next spawn, but it is why that will change.
        foreach (var refused in groups.Where(HasProblem).GroupBy(Reason))
            yield return Text("Status.Refused", Names(refused), refused.Key);

        // Calamity's setting mostly counts for all of them.
        string NamesOrNumber(IEnumerable<GroupState> states) => !all && states.Count() is > 10 and var number ? Text("Status.Many", number) : Names(states);

        var onAuto = groups.Where(state => state.Applied == AiOwner.Auto && !state.IsPending && !HasProblem(state)).ToArray();
        if (!all || onAuto.Length == 0)
        {
            yield return Text("Status.OnAuto", onAuto.Length);
            yield break;
        }
        var notOffered = onAuto.Where(state => state.Wanted.Reason == ChoiceReason.DefaultNotOffered).ToArray();
        if (onAuto.Length > notOffered.Length)
            yield return Text("Status.InUse", NameOf(AiOwner.Auto), Names(onAuto.Except(notOffered)));
        if (notOffered.Length > 0)
            yield return Text("Status.Refused", Names(notOffered), Reason(notOffered[0]));
    }

    string SourceOf(LifeDecision life) => Text("Status.LifeSource." + life.Source, NameOf(life.Owner));

    static bool HasProblem(GroupState state) => state.Wanted.Reason is not (ChoiceReason.None or ChoiceReason.DefaultNotOffered);

    string Reason(GroupState state)
    {
        var choice = choiceOf(state.Group);
        return state.Wanted.Reason switch
        {
            ChoiceReason.ModeOff => Text("Reasons.ModeOff." + choice),
            ChoiceReason.CannotControl or ChoiceReason.AddonMissing or ChoiceReason.AddonProblem => Text("Reasons." + state.Wanted.Reason, state.Wanted.Problem).Replace("\n", ""), // the line break is for the settings page
            ChoiceReason.PartOfFight => Text("Reasons.PartOfFight", NameOf(state.Wanted.Added.Boss)),
            var reason => Text("Reasons." + reason, NameOf(choice)),
        };
    }

    string Names(IEnumerable<GroupState> states) => string.Join(Text("Status.Separator"), states.Select(state => NameOf(state.Group.Key)));

    string NameOf(string boss) => Text($"Configs.ChoiceConfig.{boss}.Label");

    string NameOf(AiOwner owner, AddedAI added) => added == null ? NameOf(owner) : Text("Status.AddedName", added.DisplayName, added.Mod.DisplayNameClean);

    public string NameOf(AiOwner owner) => Text($"Configs.AiOwner.{owner}.Label");

    string Text(string key, params object[] args) => text(key, args);
}
