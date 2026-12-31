using System;
using System.Collections.Generic;
using System.Linq;
using BossAIChoice;
using BossAIChoice.Core;

namespace BossChoiceTests;

static class PolicyTests
{
    static readonly ModFacts On = new(Present: true, Problem: null, ModeActive: true);
    static readonly ModFacts Off = On with { ModeActive = false };
    static readonly ModFacts Broken = new(Present: true, Problem: "gone", ModeActive: false);
    static readonly ModFacts Absent = default;
    static readonly WorldFacts AllOn = new(MechdusaPossible: false, On, On, On);

    static readonly AiOwner[] Choices = [AiOwner.Vanilla, AiOwner.Calamity, AiOwner.Infernum, AiOwner.Overhaul];

    static void Expect(AiOwner owner, ChoiceReason reason, AiOwner choice, WorldFacts world, BossGroup group = null)
    {
        var decision = ChoicePolicy.Decide(group ?? Bosses.Eye, choice, world);
        Check.Equal(owner, decision.Owner, $"owner for {choice}");
        Check.Equal(reason, decision.Reason, $"reason for {choice}");
        Check.Equal(reason == ChoiceReason.CannotControl ? "gone" : null, decision.Problem, $"problem for {choice}");
    }

    static WorldFacts With(WorldFacts world, AiOwner mod, ModFacts facts) => mod switch
    {
        AiOwner.Calamity => world with { Calamity = facts },
        AiOwner.Infernum => world with { Infernum = facts },
        _ => world with { Overhaul = facts },
    };

    public static void Every_choice_counts_when_all_modes_are_on()
    {
        foreach (var choice in Choices)
            Expect(choice, ChoiceReason.None, choice, AllOn);
    }

    public static void Auto_is_never_explained()
    {
        Expect(AiOwner.Auto, ChoiceReason.None, AiOwner.Auto, AllOn);
        Expect(AiOwner.Auto, ChoiceReason.None, AiOwner.Auto, new WorldFacts(true, Broken, Broken, Broken, MechdusaIsHere: true), Bosses.Of("SkeletronPrime"));
        Expect(AiOwner.Auto, ChoiceReason.None, AiOwner.Auto, AllOn, Bosses.Of("Mechdusa"));
    }

    public static void Mechdusa_only_concerns_her_parts_and_only_while_she_is_here()
    {
        var world = AllOn with { MechdusaPossible = true, MechdusaIsHere = true };
        foreach (var choice in Choices)
        {
            Expect(AiOwner.Auto, ChoiceReason.PartOfMechdusa, choice, world, Bosses.Of("SkeletronPrime"));
            Expect(choice, ChoiceReason.None, choice, world with { MechdusaIsHere = false }, Bosses.Of("SkeletronPrime"));
            Expect(choice, ChoiceReason.None, choice, world);
        }
    }

    public static void The_chosen_mod_must_be_there_with_its_mode_on()
    {
        foreach (var choice in Choices.Skip(1))
        {
            Expect(AiOwner.Auto, ChoiceReason.ModMissing, choice, With(AllOn, choice, Absent));
            Expect(AiOwner.Auto, ChoiceReason.ModeOff, choice, With(AllOn, choice, Off));
        }
    }

    public static void Other_mods_may_be_missing_or_have_their_mode_off()
    {
        foreach (var choice in Choices)
        {
            foreach (var other in Choices.Skip(1).Where(mod => mod != choice))
            {
                Expect(choice, ChoiceReason.None, choice, With(AllOn, other, Absent));
                Expect(choice, ChoiceReason.None, choice, With(AllOn, other, Off));
            }
        }
        Expect(AiOwner.Vanilla, ChoiceReason.None, AiOwner.Vanilla, default);
    }

    public static void One_mod_out_of_control_stops_every_choice_that_needs_it()
    {
        foreach (var choice in Choices)
        {
            foreach (var mod in Choices.Skip(1))
            {
                bool needed = mod == choice || ChoicePolicy.Blocks(choice, mod);
                Expect(needed ? AiOwner.Auto : choice, needed ? ChoiceReason.CannotControl : ChoiceReason.None, choice, With(AllOn, mod, Broken));
            }
        }
    }

    public static void A_boss_only_takes_what_it_offers()
    {
        var group = new BossGroup("Test", [1], [], [AiOwner.Vanilla]);
        Expect(AiOwner.Vanilla, ChoiceReason.None, AiOwner.Vanilla, AllOn, group);
        Expect(AiOwner.Auto, ChoiceReason.NotOffered, AiOwner.Infernum, AllOn, group);
    }

    public static void Helpers_of_loaded_mods_join_their_group()
    {
        var eye = Bosses.Eye.WithServant(700);
        Check.Equal("4 5 700", string.Join(" ", eye.NpcTypes), "NPC types");
        Check.Equal(0, eye.Gaps.Length, "missing");
        Check.Equal("4 5", string.Join(" ", Bosses.Eye.NpcTypes), "the list itself");
        foreach (var choice in Choices)
            Expect(choice, ChoiceReason.None, choice, AllOn, eye);
    }

    public static void Helpers_of_a_mod_that_is_not_there_are_not_looked_for()
    {
        var eye = Bosses.Eye.Resolve(_ => null);
        Check.Equal("4 5", string.Join(" ", eye.NpcTypes), "NPC types");
        Check.Equal(0, eye.Gaps.Length, "missing");
    }

    public static void A_helper_that_is_gone_only_stops_the_choice_of_its_mod()
    {
        var eye = Bosses.Eye.WithServant(null);
        Check.Equal("4 5", string.Join(" ", eye.NpcTypes), "NPC types");
        foreach (var choice in Choices.Where(choice => choice != AiOwner.Infernum))
            Expect(choice, ChoiceReason.None, choice, AllOn, eye);
        var decision = ChoicePolicy.Decide(eye, AiOwner.Infernum, AllOn);
        Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.CannotControl, Bosses.ServantFolder), decision, "Infernum");
    }

    public static void Blocked_mods_are_those_of_the_table()
    {
        string Blocked(AiOwner owner) => string.Join(" ", Choices.Skip(1).Where(mod => ChoicePolicy.Blocks(owner, mod)));
        Check.Equal("", Blocked(AiOwner.Auto), "Auto");
        Check.Equal("Calamity Infernum Overhaul", Blocked(AiOwner.Vanilla), "Vanilla");
        Check.Equal("Infernum Overhaul", Blocked(AiOwner.Calamity), "Calamity");
        Check.Equal("Overhaul", Blocked(AiOwner.Infernum), "Infernum");
        Check.Equal("Infernum", Blocked(AiOwner.Overhaul), "Overhaul");
    }

    public static void Groups_share_nothing_and_each_has_a_setting()
    {
        var types = Bosses.Single.SelectMany(group => group.NpcTypes).ToArray();
        Check.Equal(types.Length, types.Distinct().Count(), "different NPC types");
        Check.Equal("4 5 | 127 128 129 130 131", string.Join(" ", Bosses.Eye.NpcTypes) + " | " + string.Join(" ", Bosses.Of("SkeletronPrime").NpcTypes.Order()), "NPC types");
        foreach (var group in BossTable.All)
            Check.True(typeof(ChoiceConfig).GetField(group.Key) != null, "a setting for " + group.Key);
        Check.Equal(BossTable.All.Length + 1, typeof(ChoiceConfig).GetFields().Count(field => field.FieldType.IsEnum), "settings, with the one for all bosses");
    }

    public static void Calamity_needs_no_mode_for_its_own_bosses()
    {
        var scourge = Bosses.Resolved("DesertScourge");
        Expect(AiOwner.Calamity, ChoiceReason.None, AiOwner.Calamity, new WorldFacts(false, Off, Off, Off), scourge);
        Expect(AiOwner.Auto, ChoiceReason.ModeOff, AiOwner.Infernum, new WorldFacts(false, On, Off, On), scourge);
        Expect(AiOwner.Infernum, ChoiceReason.None, AiOwner.Infernum, AllOn, scourge);
        foreach (var choice in new[] { AiOwner.Vanilla, AiOwner.Overhaul })
            Expect(AiOwner.Auto, ChoiceReason.NotOffered, choice, AllOn, scourge);
    }

    public static void Without_Calamity_its_bosses_have_no_AI_at_all()
    {
        var scourge = Bosses.Of("DesertScourge").Resolve(_ => null);
        Check.Equal(0, scourge.NpcTypes.Length + scourge.Gaps.Length, "types and gaps");
        foreach (var choice in new[] { AiOwner.Calamity, AiOwner.Infernum })
            Expect(AiOwner.Auto, ChoiceReason.ModMissing, choice, AllOn with { Calamity = Absent }, scourge);
    }

    public static void A_default_that_a_boss_does_not_have_is_no_problem()
    {
        foreach (var (key, choice) in new[] { ("DesertScourge", AiOwner.Vanilla), ("DesertScourge", AiOwner.Overhaul), ("EmpressOfLight", AiOwner.Overhaul) })
        {
            var group = Bosses.Resolved(key);
            Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.DefaultNotOffered), ChoicePolicy.Decide(group, choice, AllOn, byDefault: true), $"{key} by default");
            Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.NotOffered), ChoicePolicy.Decide(group, choice, AllOn), $"{key} by itself");
        }
        Check.Equal(new Decision(AiOwner.Vanilla), ChoicePolicy.Decide(Bosses.Eye, AiOwner.Vanilla, AllOn, byDefault: true), "a boss that has it");
    }

    public static void A_problem_with_one_boss_stops_only_that_one()
    {
        var world = AllOn with { Overhaul = On with { ProblemWith = new Dictionary<string, string> { ["SkeletronPrime"] = "gone" } } };
        foreach (var choice in Choices)
        {
            Expect(choice, ChoiceReason.None, choice, world);
            // It is only about having the mod leave the boss alone.
            bool blocks = choice != AiOwner.Overhaul;
            Expect(blocks ? AiOwner.Auto : choice, blocks ? ChoiceReason.CannotControl : ChoiceReason.None, choice, world, Bosses.Of("SkeletronPrime"));
        }
    }

    public static void What_is_missing_of_Calamity_stops_whom_it_concerns()
    {
        Check.Equal("DesertScourge: every CalamityMod/DesertScourgeHead", GapsOf("DesertScourge", "DesertScourgeHead"), "the boss itself");
        Check.Equal("HiveMind: every CalamityMod/HiveTumor", GapsOf("HiveMind", "HiveTumor"), "what must stay out");
        Check.Equal("ProfanedGuardians: every CalamityMod/ProfanedRocks", GapsOf("ProfanedGuardians", "ProfanedRocks"), "shared");
        Check.Equal("AstrumDeus: every CalamityMod/DeusRitualDrama", GapsOf("AstrumDeus", "DeusRitualDrama"), "projectile");
        Check.Equal("KingSlime: Calamity CalamityMod/KingSlimeJewelRuby", GapsOf("KingSlime", "KingSlimeJewelRuby"), "helper of a vanilla boss");
        Check.Equal("QueenBee: Calamity CalamityMod/PlagueCharger", GapsOf("QueenBee", "PlagueCharger"), "shared of a vanilla boss");

        var decision = ChoicePolicy.Decide(Bosses.Of("HiveMind").Resolve(Bosses.Both(Bosses.Calamity("HiveTumor"), Bosses.Infernum())), AiOwner.Infernum, AllOn);
        Check.Equal(new Decision(AiOwner.Auto, ChoiceReason.CannotControl, "CalamityMod/HiveTumor"), decision, "decision");

        static string GapsOf(string key, string without) => $"{key}: " + string.Join(", ", Bosses.Of(key).Resolve(Bosses.Both(Bosses.Calamity(without), Bosses.Infernum()))
            .Gaps.Select(gap => $"{gap.OnlyFor?.ToString() ?? "every"} {gap.What}"));
    }
}

static class StateTests
{
    static readonly Func<BossGroup, bool> Alive = _ => true, Gone = _ => false, NotAsked = _ => throw new Exception("asked without need");

    public static void Nothing_changes_while_the_boss_is_alive()
    {
        var state = new GroupState(Bosses.Eye);
        state.Want(new Decision(AiOwner.Infernum));
        Check.True(!state.Update(Alive) && state.IsPending, "waits");
        Check.Equal(AiOwner.Auto, state.Applied, "during the fight");
        Check.True(state.Update(Gone) && !state.IsPending, "applied");
        Check.Equal(AiOwner.Infernum, state.Applied, "after the fight");
        Check.True(!state.Update(NotAsked), "nothing more to do");
    }

    public static void Back_to_Auto_also_waits()
    {
        var state = new GroupState(Bosses.Eye);
        state.Want(new Decision(AiOwner.Vanilla));
        state.Update(Gone);
        state.Want(new Decision(AiOwner.Auto, ChoiceReason.ModeOff));
        Check.True(!state.Update(Alive), "waits");
        Check.Equal(AiOwner.Vanilla, state.Applied, "during the fight");
        Check.True(state.Update(Gone), "applied");
        Check.Equal(AiOwner.Auto, state.Applied, "after the fight");
    }

    public static void A_choice_taken_back_in_the_fight_changes_nothing()
    {
        var state = new GroupState(Bosses.Eye);
        state.Want(new Decision(AiOwner.Vanilla));
        state.Update(Alive);
        state.Want(new Decision(AiOwner.Auto));
        Check.True(!state.IsPending && !state.Update(NotAsked), "nothing to do");
    }

    public static void Reset_forgets_everything()
    {
        var state = new GroupState(Bosses.Eye);
        state.Want(new Decision(AiOwner.Vanilla));
        state.Update(Gone);
        state.Reset();
        Check.Equal(AiOwner.Auto, state.Applied, "applied");
        Check.Equal(default, state.Wanted, "wanted");
    }
}
