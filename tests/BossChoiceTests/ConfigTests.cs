using System;
using System.Linq;
using System.Reflection;
using BossAIChoice;
using BossAIChoice.Core;
using Newtonsoft.Json;
using Terraria.ModLoader.Config;

namespace BossChoiceTests;

/// <summary>Saves and loads the settings with the game's own rules for its files, but without a file.</summary>
static class ConfigTests
{
    static readonly JsonSerializerSettings Rules = (JsonSerializerSettings)typeof(ConfigManager)
        .GetField("serializerSettings", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);

    // As ConfigManager.Load does it, also when a file does not exist yet.
    static ChoiceConfig Load(string file)
    {
        var config = new ChoiceConfig();
        JsonConvert.PopulateObject(file, config, Rules);
        return config;
    }

    public static void Every_option_survives_saving_by_its_name()
    {
        foreach (var field in typeof(ChoiceConfig).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            foreach (object option in Enum.GetValues(field.FieldType))
            {
                var config = new ChoiceConfig();
                field.SetValue(config, option);
                string file = JsonConvert.SerializeObject(config, Rules);
                Check.Equal(option, field.GetValue(Load(file)), $"{field.Name} from {file}");
                if ((int)option != 0)
                    Check.True(file.Contains($"\"{field.Name}\": \"{option}\""), $"the name is in {file}");
                Check.True(!file.Any(char.IsDigit), "no numbers in " + file);
            }
        }
    }

    public static void A_new_file_is_all_Auto()
    {
        Check.True(Load("{}").IsAllAuto, "all Auto");
        Check.Equal("{}", JsonConvert.SerializeObject(new ChoiceConfig(), Rules), "nothing to save");
    }

    public static void What_we_do_not_know_is_no_choice_and_no_error()
    {
        // 0.1.0 saved numbers: 3 was Infernum, and would now be Calamity.
        var config = Load("""{ "EyeOfCthulhu": 3, "SkeletronPrime": "Nobody", "KingSlime": "4", "Goozma": "Vanilla", "Plantera": ["Vanilla"], "Yharon": "Infernum" }""");
        Check.Equal((BossChoice.UseDefault, BossChoice.UseDefault, BossChoice.UseDefault, BossChoice.UseDefault), (config.EyeOfCthulhu, config.SkeletronPrime, config.KingSlime, config.Plantera), "unknown ones");
        Check.Equal(CalamityBossChoice.Infernum, config.Yharon, "the rest of the file");
    }
}
