using System;
using System.IO;
using System.Linq;
using BossAIChoice;
using BossAIChoice.Core;
using Newtonsoft.Json;
using Terraria.ModLoader.Config;

namespace BossChoiceTests;

/// <summary>
/// What 0.4.0 wrote, letter by letter and byte by byte. As long as no add-on brings an AI, all of it has to stay like this. So nothing
/// in here may be changed together with the mod.
/// </summary>
static class UnchangedTests
{
    static JsonSerializerSettings Rules(string name) => (JsonSerializerSettings)typeof(ConfigManager).GetField(name, InstalledModTests.Any).GetValue(null);

    static ChoiceConfig Settings => new()
    {
        Default = AiOwner.Overhaul,
        KingSlime = BossChoice.Auto,
        EyeOfCthulhu = BossChoice.Vanilla,
        EaterOfWorlds = BossChoice.Calamity,
        BrainOfCthulhu = BossChoice.Infernum,
        QueenBee = BossChoice.Overhaul,
        Skeletron = BossChoice.UseDefault,
        Mechdusa = MechdusaChoice.Vanilla,
        Plantera = BossChoice.Infernum,
        DesertScourge = CalamityBossChoice.Calamity,
        Crabulon = CalamityBossChoice.Auto,
        PrimordialWyrm = CalamityBossChoice.Infernum,
    };

    public static void The_file_of_the_settings()
    {
        Check.Equal("""
            {
              "Default": "Overhaul",
              "KingSlime": "Auto",
              "EyeOfCthulhu": "Vanilla",
              "EaterOfWorlds": "Calamity",
              "BrainOfCthulhu": "Infernum",
              "QueenBee": "Overhaul",
              "Mechdusa": "Vanilla",
              "Plantera": "Infernum",
              "DesertScourge": "Calamity",
              "Crabulon": "Auto",
              "PrimordialWyrm": "Infernum"
            }
            """.ReplaceLineEndings("\n"), JsonConvert.SerializeObject(Settings, Rules("serializerSettings")).ReplaceLineEndings("\n"), "with every kind of value");
        Check.Equal("{}", JsonConvert.SerializeObject(new ChoiceConfig(), Rules("serializerSettings")), "with nothing set");
    }

    public static void The_settings_on_their_way_to_the_server() => Check.Equal(
        """{"Default":"Overhaul","KingSlime":"Auto","EyeOfCthulhu":"Vanilla","EaterOfWorlds":"Calamity","BrainOfCthulhu":"Infernum","QueenBee":"Overhaul","Mechdusa":"Vanilla","Plantera":"Infernum","DesertScourge":"Calamity","Crabulon":"Auto","PrimordialWyrm":"Infernum"}""",
        JsonConvert.SerializeObject(Settings, Rules("serializerSettingsCompact")), "with every kind of value");

    public static void The_rows_of_the_page() => Check.Equal(
        "Default KingSlime EyeOfCthulhu EaterOfWorlds BrainOfCthulhu QueenBee Skeletron Deerclops WallOfFlesh QueenSlime Twins Destroyer SkeletronPrime Mechdusa Plantera Golem DukeFishron EmpressOfLight "
        + "LunaticCultist MoonLord DesertScourge Crabulon HiveMind Perforators SlimeGod Cryogen AquaticScourge BrimstoneElemental CalamitasClone Leviathan AstrumAureus PlaguebringerGoliath Ravager AstrumDeus "
        + "ProfanedGuardians Dragonfolly Providence CeaselessVoid StormWeaver Signus Polterghast OldDuke DevourerOfGods Yharon ExoMechs SupremeCalamitas PrimordialWyrm",
        string.Join(" ", ConfigManager.GetFieldsAndProperties(typeof(ChoiceConfig)).Where(member => !Attribute.IsDefined(member.MemberInfo, typeof(JsonIgnoreAttribute))).Select(member => member.Name)), "what the game shows");

    static void Expect(string bytes, string what, bool isMechdusaHere, params (string Key, AiOwner Applied, bool HasShared, LifeDecision Life)[] bosses)
    {
        GroupState[] states = [.. BossTable.All.Select(group => new GroupState(group))];
        foreach (var (key, applied, hasShared, life) in bosses)
        {
            var state = states.Single(state => state.Group.Key == key);
            state.Force(applied, life);
            state.HasShared = hasShared;
        }
        var snapshot = ChoiceSnapshot.Of(states, isMechdusaHere);
        var stream = new MemoryStream();
        snapshot.Write(new BinaryWriter(stream));
        Check.Equal(bytes.Replace(" ", ""), Convert.ToHexString(stream.ToArray()), what);
        stream.Position = 0;
        Check.Equal(snapshot, ChoiceSnapshot.Read(new BinaryReader(stream), states.Length, text => throw new Exception(text)), what + ", read again");
    }

    public static void The_bytes_for_the_clients()
    {
        Expect("00 00", "nothing is touched", false);
        Expect("01 00", "Mechdusa on Auto", true);
        Expect("00 01  0B 04 00", "only an AI", false, ("SkeletronPrime", AiOwner.Overhaul, false, default));
        Expect("00 01  09 02 03 00002040 01 00", "with life and what is shared", false, ("Twins", AiOwner.Calamity, true, new(2.5f, LifeSource.Boss)));
        Expect("01 03  0C 01 03 0000E040 02 01  12 03 02 CDCCCC3D 03 00  2D 00 02 00004842 01 00", "several", true,
            ("PrimordialWyrm", AiOwner.Auto, false, new(50, LifeSource.Boss)),
            ("Mechdusa", AiOwner.Vanilla, true, new(7, LifeSource.Ai, AiOwner.Vanilla)),
            ("MoonLord", AiOwner.Infernum, false, new(0.1f, LifeSource.CalamitysSetting)));
        Expect("00 02  00 03 01  13 02 00", "the first one, and the first one of Calamity", false, ("DesertScourge", AiOwner.Calamity, false, default), ("KingSlime", AiOwner.Infernum, true, default));
    }
}
