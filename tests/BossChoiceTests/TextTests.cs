using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BossAIChoice.Core;
using Hjson;

namespace BossChoiceTests;

static class TextTests
{
    public static readonly Dictionary<string, string> English = Read("en-US"), Chinese = Read("zh-Hans");

    static Dictionary<string, string> Read(string language)
    {
        var texts = new Dictionary<string, string>();
        Add("", HjsonValue.Load(Path.Combine(AppContext.BaseDirectory, "Localization", language + "_Mods.BossAIChoice.hjson")));
        return texts;

        void Add(string path, JsonValue value)
        {
            if (value is not JsonObject members)
            {
                texts.Add(path[1..], value.Qs());
                return;
            }
            foreach (var (key, member) in members)
                Add($"{path}.{key}", member);
        }
    }

    public static void Both_languages_have_the_same_texts()
    {
        Check.Equal("", string.Join(", ", English.Keys.Except(Chinese.Keys)), "missing in Chinese");
        Check.Equal("", string.Join(", ", Chinese.Keys.Except(English.Keys)), "missing in English");
        foreach (var (key, text) in English)
        {
            for (int i = 0; i < 4; i++)
                Check.Equal(text.Contains($"{{{i}}}"), Chinese[key].Contains($"{{{i}}}"), $"{key} uses {{{i}}}");
        }
    }

    public static void Every_option_and_every_reason_has_a_text()
    {
        var keys = new[] { typeof(AiOwner), typeof(BossChoice), typeof(MechdusaChoice), typeof(CalamityBossChoice) }.SelectMany(type => Enum.GetNames(type).Select(option => $"Configs.{type.Name}.{option}.Label").Append($"Configs.{type.Name}.Tooltip"))
            .Concat(BossTable.All.Select(group => $"Configs.ChoiceConfig.{group.Key}.Label"))
            .Concat(Enum.GetValues<ChoiceReason>().Where(reason => reason is not (ChoiceReason.None or ChoiceReason.ModeOff)).Select(reason => $"Reasons.{reason}"))
            .Concat(new[] { AiOwner.Calamity, AiOwner.Infernum, AiOwner.Overhaul }.Select(owner => $"Reasons.ModeOff.{owner}"))
            .Concat(["Configs.ChoiceConfig.DisplayName", "Configs.ChoiceConfig.Default.Label", "Configs.ChoiceConfig.Default.Tooltip",
                "Configs.ChoiceConfig.Headers.HowItWorks", "Configs.ChoiceConfig.Headers.VanillaBosses", "Configs.ChoiceConfig.Headers.CalamityBosses",
                "Status.Description", "Status.Title", "Status.InUse", "Status.Pending", "Status.Refused", "Status.OnAuto", "Status.Separator", "Status.OnlyHost", "Status.DifferentHere"]);
        foreach (string key in keys)
            Check.True(English.TryGetValue(key, out string text) && text.Length > 0, "no text for " + key);
    }

    public static void Nothing_is_left_of_a_boss_that_is_not_on_the_list()
    {
        foreach (string page in new[] { "Configs.ChoiceConfig.", "Configs.LifeConfig." })
        {
            var named = English.Keys.Where(key => key.StartsWith(page)).Select(key => key[page.Length..].Split('.')[0]).Distinct().Except(["DisplayName", "Headers", "Default", .. Enum.GetNames<AiOwner>()]);
            Check.Equal(string.Join(" ", BossTable.All.Select(group => group.Key)), string.Join(" ", named), "bosses with texts on " + page);
            // Without a text of its own, a boss shows that of its options. For that, the game wants an empty one.
            foreach (var group in BossTable.All)
                Check.True(English.ContainsKey($"{page}{group.Key}.Tooltip"), "tooltip of " + group.Key);
        }
    }

    public static void The_page_for_life_has_all_its_texts_and_the_same_names()
    {
        const string Page = "Configs.LifeConfig.";
        foreach (var texts in new[] { English, Chinese })
        {
            foreach (var group in BossTable.All)
                Check.Equal(texts[$"Configs.ChoiceConfig.{group.Key}.Label"], texts[$"{Page}{group.Key}.Label"], "name of " + group.Key);
            foreach (string owner in Enum.GetNames<AiOwner>().Skip(1))
            {
                Check.Equal(texts[$"Configs.AiOwner.{owner}.Label"], texts[$"{Page}{owner}.Label"], "name of " + owner);
                Check.True(texts[$"{Page}{owner}.Tooltip"].Length > 0, "tooltip of " + owner);
            }
            foreach (string key in (string[])[Page + "DisplayName", Page + "Headers.HowItWorks", Page + "Headers.VanillaBosses", Page + "Headers.CalamityBosses", "Life.Factor", "Life.SameAsCalamity", "Life.SameAsAbove",
                "Status.Life", "Status.LifePending", "Status.LifeUntouched", "Status.Many", .. Enum.GetNames<LifeSource>().Skip(1).Select(source => "Status.LifeSource." + source)])
                Check.True(texts.TryGetValue(key, out string text) && text.Length > 0, "no text for " + key);
        }
    }
}
