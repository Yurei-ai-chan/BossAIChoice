using System;
using System.Linq;
using BossAIChoice;
using BossAIChoice.Core;

namespace BossChoiceTests;

static class ReportTests
{
    static GroupState State(string key, AiOwner applied, Decision wanted)
    {
        var state = new GroupState(Bosses.Resolved(key));
        state.Want(new Decision(applied));
        state.Update(_ => false);
        state.Want(wanted);
        return state;
    }

    // The game puts in the names of the bosses, so here they are {$...}.
    public static string Text(string key, object[] args) => key.StartsWith("Configs.ChoiceConfig.") ? key.Split('.')[2] : string.Format(TextTests.English[key], args);

    static string Report(bool all, Func<BossGroup, AiOwner> choiceOf, params GroupState[] states) => string.Join("\n", new StatusReport(states, choiceOf, Text).Lines(all));

    public static void Bosses_in_the_same_state_share_a_line()
    {
        GroupState[] states =
        [
            State("KingSlime", AiOwner.Infernum, new(AiOwner.Infernum)),
            State("EyeOfCthulhu", AiOwner.Vanilla, new(AiOwner.Vanilla)),
            State("QueenBee", AiOwner.Infernum, new(AiOwner.Infernum)),
            State("Plantera", AiOwner.Auto, new(AiOwner.Auto, ChoiceReason.ModeOff)),
            State("DukeFishron", AiOwner.Auto, new(AiOwner.Auto, ChoiceReason.ModeOff)),
            State("Deerclops", AiOwner.Infernum, new(AiOwner.Vanilla)),
            State("Yharon", AiOwner.Auto, new(AiOwner.Auto, ChoiceReason.DefaultNotOffered)),
            State("Cryogen", AiOwner.Auto, new(AiOwner.Auto)),
        ];
        Check.Equal("""
            Vanilla: EyeOfCthulhu.
            Infernum: KingSlime, QueenBee, Deerclops.
            From the next spawn, Vanilla: Deerclops.
            The choice does not count for Plantera, DukeFishron: Brutal World is off in this world.
            Bosses on Auto: 2. /bossai all names them.
            """.ReplaceLineEndings("\n"), Report(false, _ => AiOwner.Overhaul, states), "/bossai");
        string all = Report(true, _ => AiOwner.Overhaul, states);
        Check.True(all.EndsWith("Auto: Cryogen.\nThe choice does not count for Yharon: Calamity Overhaul is set for all bosses, but has no AI for these. They stay on Auto."), all);
    }

    public static void All_on_Auto_is_one_line()
    {
        GroupState[] states = [.. BossTable.All.Select(group => new GroupState(group))];
        Check.Equal($"Bosses on Auto: {BossTable.All.Length}. /bossai all names them.", Report(false, _ => AiOwner.Auto, states), "/bossai");
        Check.Equal($"Auto: {string.Join(", ", BossTable.All.Select(group => group.Key))}.", Report(true, _ => AiOwner.Auto, states), "/bossai all");
    }

    public static void Each_reason_names_what_it_is_about()
    {
        foreach (var reason in Enum.GetValues<ChoiceReason>().Except([ChoiceReason.None]))
        {
            var added = reason == ChoiceReason.PartOfFight ? new AddedTests.TestAI("OldPrime", "SkeletronPrime", helpers: ["EyeOfCthulhu"]).From() : null;
            string report = Report(true, _ => AiOwner.Infernum, State("EyeOfCthulhu", AiOwner.Auto, new(AiOwner.Auto, reason, reason is ChoiceReason.CannotControl or ChoiceReason.AddonMissing or ChoiceReason.AddonProblem ? "Some.Member" : null, added)));
            Check.True(report.Contains("EyeOfCthulhu") && report.Length > 60 && !report.Contains('{'), report);
        }
    }
}
