using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BossAIChoice.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoice.Adapters;

/// <summary>
/// What we need of Infernum and of Luminance, its library. Read in versions 2.0.1.35 and 1.0.14. And a little of Calamity 2.2.4,
/// where Infernum has put its own code in front.
/// </summary>
internal sealed class InfernumMembers
{
    public Func<bool> CanUseCustomAIs { get; private init; }

    /// <summary>Infernum's AIs, by NPC type. Null where it has none.</summary>
    public Func<Array> NpcOverrides { get; private init; }

    /// <summary>The same for projectiles.</summary>
    public Func<Array> ProjectileOverrides { get; private init; }

    public MethodInfo GetBalancedHP { get; private init; }

    // Of Infernum's GlobalNPC. The others in there look into the list of AIs first, or are about loot, progress and spawning.

    public MethodInfo CanHitPlayer { get; private init; }

    public MethodInfo ModifyIncomingHit { get; private init; }

    public MethodInfo PreKill { get; private init; }

    /// <summary>More or less damage of some projectiles against some bosses.</summary>
    public MethodInfo ApplyFromProjectile { get; private init; }

    /// <summary>
    /// Calamity's method. Infernum's detour of it hides Golem's free head, which its own AI draws. Null when
    /// <see cref="MissingForGolem"/> says what is missing.
    /// </summary>
    public MethodInfo DrawsFreeHead { get; private init; }

    public string MissingForGolem { get; private init; }

    // Ceaseless Void, Storm Weaver and Signus. Infernum lets them wait in the world, and its Rune of Kos wakes them.

    public MethodInfo SpawnsCeaselessVoid { get; private init; }

    public MethodInfo SpawnsSignus { get; private init; }

    /// <summary>Puts Signus and the Storm Weaver among the enemies of the world, and takes the Aquatic Scourge out of the sea.</summary>
    public MethodInfo EditSpawnPool { get; private init; }

    public MethodInfo CanUseRune { get; private init; }

    public MethodInfo UseRune { get; private init; }

    // What the rune does in the dungeon without Infernum's mode.

    public Func<SoundStyle> CeaselessVoidSound { get; private init; }

    public MethodInfo SpawnBoss { get; private init; }

    /// <summary>Tells <see cref="SpawnBoss"/> to take the place as it is.</summary>
    public Func<object> ExactPosition { get; private init; }

    public string MissingForCeaselessVoid { get; private init; }

    public string MissingForStormWeaver { get; private init; }

    public string MissingForSignus { get; private init; }

    // Infernum's own Providence, drawn over the real one.

    public MethodInfo DrawsProvidence { get; private init; }

    public MethodInfo ShowsProvidence { get; private init; }

    /// <summary>With the mode on, the Profaned Core does not work. The same method as <see cref="CanUseItem"/>.</summary>
    public MethodInfo CanUseCore { get; private init; }

    public string MissingForProvidence { get; private init; }

    // Of Infernum's GlobalProjectile. Some projectiles of the Moon Lord only hit when Infernum's AI has counted for them, and bounce.

    public MethodInfo ProjectileCanHit { get; private init; }

    public MethodInfo ProjectileHitsTile { get; private init; }

    public string MissingForMoonLord { get; private init; }

    /// <summary>Infernum's choice of two Exo Mechs in place of Calamity's choice of one.</summary>
    public MethodInfo DrawMechSelection { get; private init; }

    /// <summary>
    /// Notes which two mechs were defeated. It looks them up in what Infernum's AI has written down, and throws when there is
    /// nothing. The last mech would then never die.
    /// </summary>
    public MethodInfo NoteDefeatedMechs { get; private init; }

    public string MissingForExoMechs { get; private init; }

    // A choice can do without the rest. First only looks and names.

    public MethodInfo BossHeadSlot { get; private init; }

    public MethodInfo BossHeadSpriteEffects { get; private init; }

    public MethodInfo ModifyTypeName { get; private init; }

    public MethodInfo HitEffect { get; private init; }

    public MethodInfo PreDraw { get; private init; }

    /// <summary>Takes away the debuff that Calamity's Primordial Wyrm gives by touch.</summary>
    public MethodInfo OnHitByNPC { get; private init; }

    /// <summary>Turns off Calamity's abyss as long as the Primordial Wyrm is there.</summary>
    public MethodInfo AbyssEffects { get; private init; }

    /// <summary>Says whether water slows the player down. Not with these two bosses.</summary>
    public MethodInfo WaterSlowsDown { get; private init; }

    /// <summary>Calamity's method with the poison of the Sulphurous Sea. Infernum edits it for the Aquatic Scourge.</summary>
    public MethodInfo UpdateBadLifeRegen { get; private init; }

    // No teleporting as long as the Profaned Guardians or the Devourer of Gods are there. Null without DevourerPlace.

    /// <summary>For the Rod of Discord, and rules for other items.</summary>
    public MethodInfo CanUseItem { get; private init; }

    /// <summary>For Calamity's Normality Relocator, and nothing else.</summary>
    public MethodInfo UpdateInventory { get; private init; }

    /// <summary>Where Calamity keeps the place of the living Devourer of Gods in the list of NPCs, or -1.</summary>
    public Func<int> DevourerPlace { get; private init; }

    public Action<int> SetDevourerPlace { get; private init; }

    // Infernum's sky for the Devourer of Gods, and no effects on the screen besides. All or none.

    public MethodInfo DevourerSkyIsActive { get; private init; }

    public MethodInfo DevourerSkyEffects { get; private init; }

    /// <summary>Infernum's detour of <see cref="Terraria.Graphics.Effects.FilterManager.CanCapture"/>.</summary>
    public MethodInfo AllowsScreenEffects { get; private init; }

    // Calamity's Profaned Shard, which calls the Profaned Guardians. Infernum puts its own code in front. Both or none.

    public MethodInfo CanUseShard { get; private init; }

    public MethodInfo UseShard { get; private init; }

    /// <summary>The same as for Golem's head: Calamity's shield around the Lunatic Cultist, which Infernum edits away.</summary>
    public MethodInfo DrawsCultistShield { get; private init; }

    /// <summary>No shield for the Brain of Cthulhu, and one bar for Golem's body and one for its head.</summary>
    public MethodInfo BossBar { get; private init; }

    /// <summary>
    /// Calamity's skies that Infernum turns off with detours, by the key of the boss, and Infernum's sky in place of it. All
    /// methods of a boss or none: otherwise there are two skies.
    /// </summary>
    public (string Key, MethodInfo IsActive, MethodInfo Effects, MethodInfo[] Infernums)[] Skies { get; private init; }

    /// <summary>
    /// Infernum's music, by the key of the boss, and skies and filters that do not ask for its mode. That of the Empress of
    /// Light looks at nothing but npc.ai[2], where other AIs keep other things: it came with her first attack, and by day the
    /// screen was white. Astrum Deus always has his, and the Hive Mind hers with little life.
    /// </summary>
    public (string Key, MethodInfo IsActive)[] Scenes { get; private init; }

    /// <summary>Zooms in and shows another background as long as the Ceaseless Void fights.</summary>
    public MethodInfo CeaselessVoidView { get; private init; }

    /// <summary>No Trippy effect as long as the Ceaseless Void is there.</summary>
    public MethodInfo UpdateBuff { get; private init; }

    /// <summary>Writes down in the world that Infernum's Providence was defeated, by day or by night.</summary>
    public MethodInfo NoteDefeatedProvidence { get; private init; }

    /// <summary>
    /// Leaves out the ring of fire in which a Holy Blast of Calamity's Providence and Guardians ends. Not only with the mode on, but
    /// with Calamity's AI the attack should be Calamity's.
    /// </summary>
    public MethodInfo ProjectilePreKill { get; private init; }

    /// <summary>
    /// Calamity Overhaul's question whether another mod wants to choose the Exo Mechs, and what it asks about Infernum for that.
    /// If not, Draedon asks in its own way. Null when <see cref="MissingInOverhaul"/> says what is missing, and without that mod.
    /// </summary>
    public MethodInfo LeavesMechsToOthers { get; private init; }

    public MethodInfo InfernumsModeForOverhaul { get; private init; }

    public string MissingInOverhaul { get; private init; }

    // The next kinds ask for the mode themselves, in the middle of the method.

    /// <summary>The aura that Providence comes with: how long it stays, and its color.</summary>
    public MethodInfo ProjectileDefaults { get; private init; }

    public MethodInfo ProjectilePreDraw { get; private init; }

    /// <summary>Another color for the Moon Lord.</summary>
    public MethodInfo GetAlpha { get; private init; }

    /// <summary>Looks of a single boss, by its key: title cards, skies and the like.</summary>
    public (string Key, MethodInfo Method)[] Looks { get; private init; }

    /// <summary>Infernum's detour that leaves out or replaces pieces of dead bosses.</summary>
    public MethodInfo AlterGores { get; private init; }

    /// <summary>No life bar for the Eater of Worlds' body, and a small one for the Lunatic Cultist.</summary>
    public MethodInfo DrawHealthBar { get; private init; }

    /// <summary>How to call a boss, and when it gets enraged.</summary>
    public MethodInfo ModifyTooltips { get; private init; }

    /// <summary>Where the phases end on Infernum's own boss bar, by NPC type.</summary>
    public Func<IDictionary> PhaseMarks { get; private init; }

    /// <summary>The game's own method. Infernum's detour of it changes the Calamitas Clone's name for the message that it is defeated.</summary>
    public MethodInfo DropsPotions { get; private init; }

    // Infernum's Storm Weaver, drawn over the real one. Both or none.

    public MethodInfo DrawsStormWeaver { get; private init; }

    public MethodInfo ShowsStormWeaver { get; private init; }

    public Func<bool> BossRush { get; private init; }

    /// <summary>Where Calamity keeps the place of the living Ceaseless Void in the list of NPCs, or -1.</summary>
    public Func<int> CeaselessVoidPlace { get; private init; }

    public Action<int> SetCeaselessVoidPlace { get; private init; }

    /// <summary>The same for Signus.</summary>
    public Func<int> SignusPlace { get; private init; }

    public Action<int> SetSignusPlace { get; private init; }

    public string MissingExtras { get; private init; }

    /// <param name="overhaul">Can be null, when that mod is not loaded.</param>
    public static InfernumMembers Find(Assembly infernum, Assembly luminance, Assembly calamity, Assembly overhaul, out string missing)
    {
        if (luminance == null || calamity == null)
        {
            missing = luminance == null ? "Luminance" : "CalamityMod";
            return null;
        }
        const string Edits = "InfernumMode.Core.ILEditingStuff.", SkyFolder = "InfernumMode.Content.Skies.", Systems = "InfernumMode.Core.GlobalInstances.Systems.", Bosses = "InfernumMode.Content.BehaviorOverrides.BossAIs.",
            Items = "InfernumMode.Core.GlobalInstances.GlobalItems.", Projectiles = "InfernumMode.Core.GlobalInstances.GlobalProjectileOverrides";
        var find = new MemberFinder(infernum);
        var findLibrary = new MemberFinder(luminance);
        var extras = new MemberFinder(infernum);
        var npcs = find.Type("InfernumMode.Core.GlobalInstances.GlobalNPCOverrides");
        var hitModifiers = typeof(NPC.HitModifiers).MakeByRefType();
        var golem = new MemberFinder(calamity);
        Type[] drawing = [typeof(NPC), typeof(SpriteBatch), typeof(Vector2), typeof(Color)];
        // A lambda, and the compiler gives those their names. It is the only one that returns a bool and takes nothing.
        var water = extras.OnlyMethod(extras.Type(Edits + "DisableWaterEffectsInFightsHook+<>c"), "bool()",
            method => !method.IsStatic && method.ReturnType == typeof(bool) && method.GetParameters().Length == 0);

        var (archives, garden, pool, rune) = (new MemberFinder(infernum), new MemberFinder(infernum), new MemberFinder(infernum), new MemberFinder(infernum));
        // Two more lambdas, each the only one that takes a player and says yes or no.
        MethodInfo RuneEdit(string name) => rune.OnlyMethod(rune.Type(Edits + name + "+<>c"), "bool(Player)",
            method => !method.IsStatic && method.ReturnType == typeof(bool) && method.GetParameters() is [var only] && only.ParameterType == typeof(Player));
        var summon = new MemberFinder(calamity);
        var position = summon.Type("CalamityMod.DataStructures.ExactPositionBossSpawnContext");
        var ofCalamity = new MemberFinder(calamity);
        var places = ofCalamity.Type("CalamityMod.NPCs.CalamityGlobalNPC");
        var (voidPlace, setVoidPlace) = (ofCalamity.StaticField<int>(places, "voidBoss"), ofCalamity.StaticFieldSetter<int>(places, "voidBoss"));
        var devourerPlace = ofCalamity.StaticField<int>(places, "DoGHead");
        var restrictions = extras.Type(Items + "UseRestrictionGlobalItem");
        var shard = ofCalamity.Type("CalamityMod.Items.SummonItems.ProfanedShard");
        var weaverDrawer = extras.Type("InfernumMode.Common.Graphics.Drawers.NPCDrawers.StormWeaverDrawSystem");
        var isModeOn = find.StaticProperty<bool>(find.Type("InfernumMode.InfernumMode"), "CanUseCustomAIs");
        MethodInfo AsksForMode(MethodInfo method, MemberFinder finder = null) => (finder ?? extras).ThatReads(isModeOn?.Method, method);
        // A lambda, and the only one in its class that asks for the mode.
        MethodInfo LambdaWithMode(Type owner, Type returns, params Type[] parameters) => isModeOn == null ? null : extras.OnlyMethod(owner, returns.Name + " with the mode", method =>
            !method.IsStatic && method.ReturnType == returns && method.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(parameters) && MemberFinder.Reads(isModeOn.Method, method));
        MethodInfo Draw(string sky) => AsksForMode(extras.Method(extras.Type(SkyFolder + sky), "Draw", false, typeof(void), typeof(SpriteBatch), typeof(float), typeof(float)));
        MethodInfo Card(string name) => AsksForMode(extras.Method(extras.Type($"InfernumMode.Content.BossIntroScreens.InfernumScreens.{name}IntroScreen"), "ShouldBeActive", false, typeof(bool)));
        var (providence, moonLord, mechs) = (new MemberFinder(infernum), new MemberFinder(infernum), new MemberFinder(infernum));
        var (providenceDrawer, projectiles, projectilesForMoonLord) = (providence.Type("InfernumMode.Common.Graphics.Drawers.NPCDrawers.ProvidenceDrawSystem"), extras.Type(Projectiles), moonLord.Type(Projectiles));
        var devourerSky = extras.Type(SkyFolder + "DoGSkyScene");
        var ofOverhaul = overhaul == null ? null : new MemberFinder(overhaul);
        var modeForOverhaul = ofOverhaul?.StaticProperty<bool>(ofOverhaul.Type("CalamityOverhaul.OtherMods.InfernumMode.InfernumRef"), "InfernumModeOpenState")?.Method;
        MethodInfo SkyIsActive(string name) => extras.Method(extras.Type(SkyFolder + name), "IsActive", false, typeof(bool));
        var game = new MemberFinder(typeof(NPC).Assembly);
        static MethodInfo IsActive(MemberFinder finder, Type scene) => finder.Method(scene, "IsSceneEffectActive", false, typeof(bool), typeof(Player));
        MethodInfo Scene(string name) => IsActive(extras, extras.Type(Bosses + name));
        (string, MethodInfo, MethodInfo, MethodInfo[]) Sky(string key, string calamitys, params string[] infernums)
        {
            var scene = ofCalamity.Type("CalamityMod.Systems." + calamitys);
            return (key, IsActive(ofCalamity, scene), ofCalamity.Method(scene, "SpecialVisuals", false, typeof(void), typeof(Player), typeof(bool)),
                Array.ConvertAll(infernums, name => IsActive(extras, extras.Type(SkyFolder + name))));
        }

        var members = new InfernumMembers
        {
            CanUseCustomAIs = isModeOn,
            NpcOverrides = find.StaticField<object[]>(find.Type("InfernumMode.Core.OverridingSystem.NPCBehaviorOverride"), "BehaviorOverrideSet"),
            ProjectileOverrides = find.StaticField<object[]>(find.Type("InfernumMode.Core.OverridingSystem.ProjectileBehaviorOverride"), "BehaviorOverrideSet"),
            GetBalancedHP = findLibrary.Method(findLibrary.Type("Luminance.Core.Balancing.InternalBalancingManager"), "GetBalancedHP", true, typeof(int), typeof(NPC)),
            CanHitPlayer = find.Method(npcs, "CanHitPlayer", false, typeof(bool), typeof(NPC), typeof(Player), typeof(int).MakeByRefType()),
            ModifyIncomingHit = find.Method(npcs, "ModifyIncomingHit", false, typeof(void), typeof(NPC), hitModifiers),
            PreKill = find.Method(npcs, "PreKill", false, typeof(bool), typeof(NPC)),
            ApplyFromProjectile = find.Method(find.Type("InfernumMode.Core.Balancing.BalancingChangesManager"), "ApplyFromProjectile", true, typeof(void), typeof(NPC), hitModifiers, typeof(Projectile)),
            DrawsFreeHead = golem.Method(golem.Type("CalamityMod.NPCs.CalamityGlobalNPC"), "PreDraw", false, typeof(bool), drawing),
            MissingForGolem = golem.Missing,
            SpawnsCeaselessVoid = archives.Method(archives.Type(Systems + "CeaselessVoidArchivesSpawnSystem"), "PreUpdateWorld", false, typeof(void)),
            SpawnsSignus = garden.Method(garden.Type(Systems + "SignusGardenSpawnSystem"), "PreUpdateWorld", false, typeof(void)),
            EditSpawnPool = pool.Method(npcs, "EditSpawnPool", false, typeof(void), typeof(IDictionary<int, float>), typeof(NPCSpawnInfo)),
            CanUseRune = RuneEdit("ChangeRuneOfKosCanUseHook"),
            UseRune = RuneEdit("ChangeRuneOfKosUseItemHook"),
            CeaselessVoidSound = summon.StaticField<SoundStyle>(summon.Type("CalamityMod.Items.SummonItems.MarkofProvidence"), "CVSound"),
            SpawnBoss = position == null ? null : summon.OnlyMethod(summon.Type("CalamityMod.CalamityUtils"), "SpawnBossBetter", method =>
                method.Name == "SpawnBossBetter" && method.IsStatic && method.GetParameters() is { Length: 7 } all && all[2].ParameterType.IsAssignableFrom(position)
                && all.Where((_, i) => i != 2).Select(parameter => parameter.ParameterType)
                    .SequenceEqual([typeof(Vector2), typeof(int), typeof(float), typeof(float), typeof(float), typeof(float)])),
            ExactPosition = summon.New(position),
            MissingForCeaselessVoid = Together(archives, rune, summon),
            MissingForStormWeaver = Together(pool, rune),
            MissingForSignus = Together(garden, pool, rune),
            DrawsProvidence = providence.Method(providenceDrawer, "DrawToMainTarget", false, typeof(void), typeof(SpriteBatch)),
            ShowsProvidence = providence.Method(providenceDrawer, "DrawMainTargetContents", false, typeof(void), typeof(SpriteBatch)),
            CanUseCore = AsksForMode(providence.Method(providence.Type(Items + "UseRestrictionGlobalItem"), "CanUseItem", false, typeof(bool), typeof(Item), typeof(Player)), providence),
            MissingForProvidence = providence.Missing,
            ProjectileCanHit = AsksForMode(moonLord.Method(projectilesForMoonLord, "CanHitPlayer", false, typeof(bool), typeof(Projectile), typeof(Player)), moonLord),
            ProjectileHitsTile = AsksForMode(moonLord.Method(projectilesForMoonLord, "OnTileCollide", false, typeof(bool), typeof(Projectile), typeof(Vector2)), moonLord),
            MissingForMoonLord = moonLord.Missing,
            DrawMechSelection = AsksForMode(mechs.Method(mechs.Type(Systems + "CustomExoMechSelectionSystem"), "DrawWrapper", true, typeof(void)), mechs),
            NoteDefeatedMechs = mechs.Method(mechs.Type("InfernumMode.Content.Achievements.InfernumAchievements.ExoPathAchievement"), "ExtraUpdate", false, typeof(void), typeof(Player), typeof(int)),
            MissingForExoMechs = mechs.Missing,
            BossHeadSlot = extras.Method(npcs, "BossHeadSlot", false, typeof(void), typeof(NPC), typeof(int).MakeByRefType()),
            BossHeadSpriteEffects = extras.Method(npcs, "BossHeadSpriteEffects", false, typeof(void), typeof(NPC), typeof(SpriteEffects).MakeByRefType()),
            ModifyTypeName = extras.Method(npcs, "ModifyTypeName", false, typeof(void), typeof(NPC), typeof(string).MakeByRefType()),
            HitEffect = extras.Method(npcs, "HitEffect", false, typeof(void), typeof(NPC), typeof(NPC.HitInfo)),
            PreDraw = extras.Method(npcs, "PreDraw", false, typeof(bool), typeof(NPC), typeof(SpriteBatch), typeof(Vector2), typeof(Color)),
            OnHitByNPC = extras.Method(extras.Type("InfernumMode.Core.GlobalInstances.Players.InfernumPlayer"), "OnHitByNPC", false, typeof(void), typeof(NPC), typeof(Player.HurtInfo)),
            AbyssEffects = extras.Detour(extras.Type(Edits + "DisableAbyssEffectsDuringWyrm"), "AbyssEffects_Detour", false, typeof(void)),
            WaterSlowsDown = water,
            UpdateBadLifeRegen = ofCalamity.Method(ofCalamity.Type("CalamityMod.CalPlayer.CalamityPlayer"), "UpdateBadLifeRegen", false, typeof(void)),
            CanUseItem = devourerPlace == null ? null : extras.Method(restrictions, "CanUseItem", false, typeof(bool), typeof(Item), typeof(Player)),
            UpdateInventory = devourerPlace == null ? null : extras.Method(restrictions, "UpdateInventory", false, typeof(void), typeof(Item), typeof(Player)),
            DevourerPlace = devourerPlace,
            SetDevourerPlace = ofCalamity.StaticFieldSetter<int>(places, "DoGHead"),
            DevourerSkyIsActive = IsActive(extras, devourerSky),
            DevourerSkyEffects = extras.Method(devourerSky, "SpecialVisuals", false, typeof(void), typeof(Player), typeof(bool)),
            AllowsScreenEffects = extras.Detour(extras.Type(Edits + "DeleteStupidScreenShadersHook"), "NoScreenShader", false, typeof(bool)),
            CanUseShard = ofCalamity.Method(shard, "CanUseItem", false, typeof(bool), typeof(Player)),
            UseShard = ofCalamity.Method(shard, "UseItem", false, typeof(bool?), typeof(Player)),
            DrawsCultistShield = ofCalamity.Method(ofCalamity.Type("CalamityMod.NPCs.CalamityVanillaAIOverrideNPC"), "GlobalPostDraw", true, typeof(void), drawing),
            BossBar = extras.Method(extras.Type("InfernumMode.Core.GlobalInstances.InfernumGlobalBossBar"), "PreDraw", false, typeof(bool),
                typeof(SpriteBatch), typeof(NPC), typeof(BossBarDrawParams).MakeByRefType()),
            // Infernum's darkness behind the Calamitas Clone is also there without its mode. Calamity's own sky is just as black, so nothing is seen of it.
            Skies = [Sky("SupremeCalamitas", "SCalBackgroundScene", "SCalSkyScene"), Sky("CalamitasClone", "CalamitasCloneBackgroundScene"), Sky("Yharon", "YharonBackgroundScene", "YharonSkyScene")],
            Scenes = [("CeaselessVoid", Scene("CeaselessVoid.CeaselessVoidMusicSceneInfernum")), ("Signus", Scene("Signus.SignusMusicSceneInfernum")), ("StormWeaver", Scene("StormWeaver.StormWeaverSceneInfernum")),
                ("DevourerOfGods", Scene("DoG.DoGMusicSceneInfernum")), ("Providence", Scene("Providence.ProvidenceMusicSceneInfernum")),
                .. new[] { "EmpressOfLight", "AstrumDeus", "HiveMind" }.Select(key => (key, IsActive(extras, extras.Type($"{SkyFolder}{key.Replace("Astrum", "")}SkyScene"))))],
            NoteDefeatedProvidence = extras.Method(extras.Type(Bosses + "Providence.ProvidenceBehaviorOverride"), "DetermineNightDefeatStatus", false, typeof(void), typeof(NPC)),
            ProjectilePreKill = extras.Method(projectiles, "PreKill", false, typeof(bool), typeof(Projectile), typeof(int)),
            ProjectileDefaults = AsksForMode(extras.Method(projectiles, "SetDefaults", false, typeof(void), typeof(Projectile))),
            ProjectilePreDraw = AsksForMode(extras.Method(projectiles, "PreDraw", false, typeof(bool), typeof(Projectile), typeof(Color).MakeByRefType())),
            GetAlpha = AsksForMode(extras.Method(npcs, "GetAlpha", false, typeof(Color?), typeof(NPC), typeof(Color))),
            LeavesMechsToOthers = ofOverhaul?.ThatReads(modeForOverhaul, ofOverhaul.StaticProperty<bool>(ofOverhaul.Type("CalamityOverhaul.Content.Scenarios.Draedon.ExoMechdusaSums.ExoMechdusaSum"), "CompatibleMode")?.Method),
            InfernumsModeForOverhaul = modeForOverhaul,
            MissingInOverhaul = ofOverhaul?.Missing,
            CeaselessVoidView = voidPlace == null || setVoidPlace == null ? null
                : extras.Method(extras.Type("InfernumMode.Common.Graphics.ScreenEffects.CeaselessDimensionDrawSystem"), "PostUpdateEverything", false, typeof(void)),
            UpdateBuff = extras.Method(extras.Type("InfernumMode.Core.GlobalInstances.InfernumGlobalBuff"), "Update", false, typeof(void), typeof(int), typeof(Player), typeof(int).MakeByRefType()),
            Looks =
            [
                .. BossTable.All.SelectMany(group => CardsOf(group.Key).Select(name => (group.Key, Card(name)))),
                ("ProfanedGuardians", Draw("ProfanedGuardiansSky")),
                ("EmpressOfLight", Draw("EmpressOfLightSky")),
                // The big sun of the Empress by day. The rest of this method is not about her.
                ("EmpressOfLight", AsksForMode(extras.Detour(extras.Type(Edits + "ManipulateSunPositionHook"), "DrawStrongerSunInColosseum", false, typeof(void), typeof(Main.SceneArea), typeof(Color), typeof(Color), typeof(float)))),
                // The dark screen of Deerclops.
                ("Deerclops", LambdaWithMode(extras.Type(Systems + "ScreenOverlaysSystem+<>c"), typeof(void))),
                // The sky of the Moon Lord, black behind the ground too, and no building.
                ("MoonLord", AsksForMode(IsActive(extras, extras.Type(SkyFolder + "MLSkyScene")))),
                ("MoonLord", AsksForMode(SkyIsActive("MLSky"))),
                ("MoonLord", AsksForMode(extras.Detour(extras.Type(Edits + "DrawVoidBackgroundDuringMLFightHook"), "PrepareShaderForBG", true, typeof(void)))),
                ("MoonLord", LambdaWithMode(extras.Type(Edits + "DisableMoonLordBuildingHook+<>c"), typeof(void))),
                // Providence at night. In the Boss Rush it counts as night.
                ("Providence", AsksForMode(IsActive(extras, extras.Type(SkyFolder + "NightProvidenceScene")))),
                ("Providence", AsksForMode(SkyIsActive("NightProvidenceSky"))),
                // The icon of the Devourer of Gods on the map.
                ("DevourerOfGods", AsksForMode(extras.Detour(extras.Type(Edits + "ChangeDoGHoveringHeadIconHook"), "DoGHeadBossHeadSlot_Detour", false, typeof(void), typeof(int).MakeByRefType()))),
                // The color of the ground under the sky of the Exo Mechs.
                ("ExoMechs", LambdaWithMode(extras.Type(Edits + "ChangeExoMechBackgroundColorHook+<>c"), typeof(Color), typeof(Color))),
            ],
            AlterGores = AsksForMode(extras.Detour(extras.Type(Edits + "ReplaceGoresHook"), "AlterGores", true, typeof(int), typeof(Vector2), typeof(Vector2), typeof(int), typeof(float))),
            DrawHealthBar = AsksForMode(extras.Method(npcs, "DrawHealthBar", false, typeof(bool?), typeof(NPC), typeof(byte), typeof(float).MakeByRefType(), typeof(Vector2).MakeByRefType())),
            ModifyTooltips = AsksForMode(extras.Method(extras.Type(Items + "TooltipChangeGlobalItem"), "ModifyTooltips", false, typeof(void), typeof(Item), typeof(List<TooltipLine>))),
            PhaseMarks = extras.StaticField<IDictionary>(extras.Type("InfernumMode.Content.BossBars.BossBarManager"), "PhaseInfos"),
            DropsPotions = game.Method(typeof(NPC), "DoDeathEvents_DropBossPotionsAndHearts", false, typeof(void), typeof(string).MakeByRefType()),
            DrawsStormWeaver = extras.Method(weaverDrawer, "DrawToMainTarget", false, typeof(void), typeof(SpriteBatch)),
            ShowsStormWeaver = extras.Method(weaverDrawer, "DrawMainTargetContents", false, typeof(void), typeof(SpriteBatch)),
            BossRush = ofCalamity.StaticField<bool>(ofCalamity.Type("CalamityMod.Events.BossRushEvent"), "BossRushActive"),
            CeaselessVoidPlace = voidPlace,
            SetCeaselessVoidPlace = setVoidPlace,
            SignusPlace = ofCalamity.StaticField<int>(places, "signus"),
            SetSignusPlace = ofCalamity.StaticFieldSetter<int>(places, "signus"),
            // The Aquatic Scourge can do without the spawn pool.
            MissingExtras = Together(extras, pool, ofCalamity, game),
        };
        missing = Together(find, findLibrary);
        return missing == null ? members : null;
    }

    /// <summary>Infernum's names for the title cards of a boss.</summary>
    static string[] CardsOf(string key) => key switch
    {
        "WallOfFlesh" => ["WoF"],
        "LunaticCultist" => ["Cultist"],
        "Perforators" => ["PerforatorHive"],
        "CalamitasClone" => ["CalamitasShadow"],
        "Leviathan" => ["Leviathan", "Anahita"],
        "PlaguebringerGoliath" => ["PBG"],
        "SupremeCalamitas" => ["SCal"],
        "PrimordialWyrm" => ["AEW"],
        "Mechdusa" => [], // Infernum's mode is never on when she comes
        "DevourerOfGods" => ["DoG"],
        "ExoMechs" => ["Draedon", "Thanatos", "Ares", "ArtemisAndApollo"],
        _ => [key],
    };

    static string Together(params MemberFinder[] finders) =>
        string.Join("; ", finders.Select(finder => finder.Missing).Where(missing => missing != null)) is { Length: > 0 } all ? all : null;
}

internal sealed class InfernumAdapter : ModAdapter
{
    delegate void Change<T>(object self, NPC npc, ref T value);

    delegate void ChangeHook<T>(Change<T> original, object self, NPC npc, ref T value);

    delegate bool CanHit(object self, NPC npc, Player target, ref int cooldownSlot);

    delegate bool CanHitHook(CanHit original, object self, NPC npc, Player target, ref int cooldownSlot);

    delegate void ProjectileHit(NPC npc, ref NPC.HitModifiers modifiers, Projectile projectile);

    delegate void ProjectileHitHook(ProjectileHit original, NPC npc, ref NPC.HitModifiers modifiers, Projectile projectile);

    delegate bool Drawing(object self, NPC npc, SpriteBatch spriteBatch, Vector2 screenPosition, Color drawColor);

    delegate bool DrawBar(object self, SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams bar);

    delegate bool DrawBarHook(DrawBar original, object self, SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams bar);

    delegate void UpdateBuffs(object self, int type, Player player, ref int place);

    delegate void UpdateBuffsHook(UpdateBuffs original, object self, int type, Player player, ref int place);

    delegate void DropPotions(NPC npc, ref string name);

    delegate void DropPotionsHook(DropPotions original, NPC npc, ref string name);

    const string CalamitasClone = "CalamitasClone", CeaselessVoid = "CeaselessVoid", Guardians = "ProfanedGuardians", Signus = "Signus", StormWeaver = "StormWeaver",
        Devourer = "DevourerOfGods", Providence = "Providence", MoonLord = "MoonLord", ExoMechs = "ExoMechs";

    InfernumMembers _members;
    HiddenEntries _npcs, _projectiles;
    HiddenKeys _phaseMarks;

    /// <param name="infernum">The code of the mod, or null when it is not loaded.</param>
    public InfernumAdapter(Assembly infernum, Assembly luminance, Assembly calamity, Assembly overhaul = null) : base(AiOwner.Infernum, infernum != null) => Look(() =>
    {
        _members = InfernumMembers.Find(infernum, luminance, calamity, overhaul, out string missing);
        _npcs = new HiddenEntries(_members?.NpcOverrides);
        _projectiles = new HiddenEntries(_members?.ProjectileOverrides);
        _phaseMarks = new HiddenKeys(_members?.PhaseMarks);
        SetProblemWith("Golem", _members?.MissingForGolem);
        SetProblemWith(CeaselessVoid, _members?.MissingForCeaselessVoid);
        SetProblemWith(StormWeaver, _members?.MissingForStormWeaver);
        SetProblemWith(Signus, _members?.MissingForSignus);
        SetProblemWith(Providence, _members?.MissingForProvidence);
        SetProblemWith(MoonLord, _members?.MissingForMoonLord);
        SetProblemWith(ExoMechs, _members?.MissingForExoMechs);
        Note(_members?.MissingExtras);
        Note(_members?.MissingInOverhaul);
        return missing;
    });

    protected override bool IsModeActive() => _members.CanUseCustomAIs();

    public override bool HasAI(int npcType) => _members?.NpcOverrides() is { } all && npcType < all.Length && all.GetValue(npcType) != null;

    public override bool LetsWaitingLeave => Facts.ModeActive && _members.BossRush is { } isBossRush && !isBossRush();

    // Calamity notices with the next living NPC. Until then, the Rune of Kos would wake one that is gone.
    public override void HasLeft(NPC npc)
    {
        if (_members.CeaselessVoidPlace?.Invoke() == npc.whoAmI)
            _members.SetCeaselessVoidPlace?.Invoke(-1);
        if (_members.SignusPlace?.Invoke() == npc.whoAmI)
            _members.SetSignusPlace?.Invoke(-1);
    }

    protected override IEnumerable<IDisposable> Install()
    {
        yield return new Hook(_members.GetBalancedHP, (Func<Func<NPC, int>, NPC, int>)GetBalancedHP);
        yield return new Hook(_members.CanHitPlayer, (CanHitHook)CanHitPlayer);
        yield return new Hook(_members.ModifyIncomingHit, (ChangeHook<NPC.HitModifiers>)UnlessBlocked);
        yield return new Hook(_members.PreKill, (Func<Func<object, NPC, bool>, object, NPC, bool>)PreKill);
        yield return new Hook(_members.ApplyFromProjectile, (ProjectileHitHook)ApplyFromProjectile);
        yield return IfFound(_members.SpawnsCeaselessVoid, UnlessBlocked(CeaselessVoid));
        yield return IfFound(_members.SpawnsSignus, UnlessBlocked(Signus));
        yield return IfFound(_members.EditSpawnPool, (Action<Action<object, IDictionary<int, float>, NPCSpawnInfo>, object, IDictionary<int, float>, NPCSpawnInfo>)EditSpawnPool);
        yield return IfFound(_members.CanUseRune, (Func<Func<object, Player, bool>, object, Player, bool>)CanUseRune);
        yield return IfFound(_members.UseRune, (Func<Func<object, Player, bool>, object, Player, bool>)UseRune);
        if (_members.CanUseCore != null)
            yield return WithoutMode<Item>(_members.CanUseCore, 1, item => CalledWith(item) == Providence && IsBlocked(Providence, out _));
        foreach (var method in new[] { _members.ProjectileCanHit, _members.ProjectileHitsTile })
        {
            if (method != null)
                yield return WithoutMode<Projectile>(method, 1, projectile => IsBlocked(MoonLord, out _));
        }
        yield return IfFound(_members.NoteDefeatedMechs, (Action<Action<object, Player, int>, object, Player, int>)NoteDefeatedMechs);

        yield return Optional(_members.ModifyTypeName, (ChangeHook<string>)UnlessBlocked);
        yield return Optional(_members.HitEffect, (Action<Action<object, NPC, NPC.HitInfo>, object, NPC, NPC.HitInfo>)HitEffect);
        yield return Optional(_members.OnHitByNPC, (Action<Action<object, NPC, Player.HurtInfo>, object, NPC, Player.HurtInfo>)OnHitByNPC);
        yield return Optional(_members.UpdateBuff, (UpdateBuffsHook)UpdateBuff);
        yield return Optional(_members.NoteDefeatedProvidence, (Action<Action<object, NPC>, object, NPC>)NoteDefeatedProvidence);
        yield return Optional(_members.ProjectilePreKill, (Func<Func<object, Projectile, int, bool>, object, Projectile, int, bool>)ProjectilePreKill);
        yield return Attempt(_members.LeavesMechsToOthers, () => WithoutMode(_members.LeavesMechsToOthers, _members.InfernumsModeForOverhaul, () => IsBlocked(ExoMechs, out _)));
        yield return Attempt(_members.ProjectileDefaults, () => WithoutMode<Projectile>(_members.ProjectileDefaults, 1, projectile => IsOfCalamity(projectile, "HolyAura") && IsBlocked(Providence, out _)));
        yield return Optional(_members.DropsPotions, (DropPotionsHook)KeepName);

        yield return Optional(_members.AbyssEffects, (Action<Action<object, object, object>, object, object, object>)AbyssEffects);
        yield return Optional(_members.WaterSlowsDown, (Func<Func<object, bool>, object, bool>)WaterSlowsDown);
        yield return Attempt(_members.UpdateBadLifeRegen, () => UseCalamitysPoison(OwnCode<Action<object>>(_members.UpdateBadLifeRegen)));
        yield return Optional(_members.CanUseItem, (Func<Func<object, Item, Player, bool>, object, Item, Player, bool>)CanUseItem);
        yield return Optional(_members.UpdateInventory, (Action<Action<object, Item, Player>, object, Item, Player>)UpdateInventory);
        foreach (var hook in OptionalTogether(
            (_members.CanUseShard, () => new Hook(_members.CanUseShard, UseCalamitysShard(OwnCode<Func<object, Player, bool>>(_members.CanUseShard)))),
            (_members.UseShard, () => new Hook(_members.UseShard, UseCalamitysShard(OwnCode<Func<object, Player, bool?>>(_members.UseShard))))))
            yield return hook;
    }

    protected override IEnumerable<IDisposable> InstallLooks()
    {
        yield return Attempt(_members.DrawsFreeHead, () => new Hook(_members.DrawsFreeHead, DrawFreeHead(OwnCode<Drawing>(_members.DrawsFreeHead))));
        yield return IfFound(_members.DrawsProvidence, DrawingUnlessBlocked(Providence));
        yield return IfFound(_members.ShowsProvidence, DrawingUnlessBlocked(Providence));
        if (_members.DrawMechSelection != null)
            yield return WithoutMode(_members.DrawMechSelection, _members.CanUseCustomAIs.Method, () => IsBlocked(ExoMechs, out _));
        yield return Optional(_members.BossHeadSlot, (ChangeHook<int>)UnlessBlocked);
        yield return Optional(_members.BossHeadSpriteEffects, (ChangeHook<SpriteEffects>)UnlessBlocked);
        yield return Optional(_members.PreDraw, (Func<Func<object, NPC, SpriteBatch, Vector2, Color, bool>, object, NPC, SpriteBatch, Vector2, Color, bool>)PreDraw);
        yield return Attempt(_members.DrawsCultistShield, () => new Hook(_members.DrawsCultistShield, DrawCultistShield(OwnCode<Action<NPC, SpriteBatch, Vector2, Color>>(_members.DrawsCultistShield))));
        yield return Optional(_members.BossBar, (DrawBarHook)BossBar);
        foreach (var (key, isActive, effects, infernums) in _members.Skies)
            foreach (var hook in OptionalTogether([
                (isActive, () => new Hook(isActive, ShowCalamitysSky(key, OwnCode<Func<object, Player, bool>>(isActive)))),
                (effects, () => new Hook(effects, ShowCalamitysSkyEffects(key, OwnCode<Action<object, Player, bool>>(effects)))),
                .. infernums.Select<MethodInfo, (MethodInfo, Func<IDisposable>)>(scene => (scene, () => new Hook(scene, SceneUnlessBlocked(key))))]))
                yield return hook;

        foreach (var (key, isActive) in _members.Scenes)
            yield return Optional(isActive, SceneUnlessBlocked(key));
        yield return Optional(_members.CeaselessVoidView, (Action<Action<object>, object>)CeaselessVoidView);
        if (_members.DevourerPlace != null && _members.SetDevourerPlace != null)
        {
            foreach (var hook in OptionalTogether(
                (_members.DevourerSkyIsActive, () => new Hook(_members.DevourerSkyIsActive, (Func<Func<object, Player, bool>, object, Player, bool>)DevourerSkyIsActive)),
                (_members.DevourerSkyEffects, () => new Hook(_members.DevourerSkyEffects, (Action<Action<object, Player, bool>, object, Player, bool>)DevourerSkyEffects)),
                (_members.AllowsScreenEffects, () => new Hook(_members.AllowsScreenEffects, (Func<Func<object, object, FilterManager, bool>, object, object, FilterManager, bool>)AllowsScreenEffects))))
                yield return hook;
        }
        foreach (var hook in OptionalTogether(
            (_members.DrawsStormWeaver, () => new Hook(_members.DrawsStormWeaver, DrawingUnlessBlocked(StormWeaver))),
            (_members.ShowsStormWeaver, () => new Hook(_members.ShowsStormWeaver, DrawingUnlessBlocked(StormWeaver)))))
            yield return hook;

        foreach (var (key, method) in _members.Looks)
            yield return Attempt(method, () => WithoutMode<object>(method, 0, first => IsBlocked(key, out _)));
        yield return Attempt(_members.AlterGores, () => WithoutMode<IEntitySource>(_members.AlterGores, 1, source => source is EntitySource_Parent { Entity: NPC npc } && IsBlocked(npc.type)));
        yield return Attempt(_members.DrawHealthBar, () => WithoutMode<NPC>(_members.DrawHealthBar, 1, npc => IsBlocked(npc.type)));
        yield return Attempt(_members.ModifyTooltips, () => WithoutMode<Item>(_members.ModifyTooltips, 1, item => CalledWith(item) is { } key && IsBlocked(key, out _)));
        yield return Attempt(_members.ProjectilePreDraw, () => WithoutMode<Projectile>(_members.ProjectilePreDraw, 1, projectile => IsOfCalamity(projectile, "HolyAura") && IsBlocked(Providence, out _)));
        yield return Attempt(_members.GetAlpha, () => WithoutMode<NPC>(_members.GetAlpha, 1, npc => IsBlocked(npc.type)));
    }

    // Infernum looks here before it does anything with a boss, also before it turns off Calamity's AI. So that one comes back.
    protected override void Block(BossGroup group)
    {
        _npcs.Hide([.. group.FollowingTypes]);
        _projectiles.Hide(group.ProjectileTypes);
        _phaseMarks.Hide([.. group.FollowingTypes]);
    }

    protected override void Unblock(BossGroup group)
    {
        _npcs?.PutBack(group.NpcTypes);
        _projectiles?.PutBack(group.ProjectileTypes);
        _phaseMarks?.PutBack(group.NpcTypes);
    }

    // For looks and texts that ask for the mode in the middle of a method that also does other things. In a world without the
    // mode they do the same as here.
    ILHook WithoutMode<T>(MethodInfo method, int argument, Func<T, bool> isBlocked) => WithoutMode(method, _members.CanUseCustomAIs.Method, argument, isBlocked);

    /// <summary>The boss whose summoning item this is, when Infernum's mode changes the text of it. Otherwise null.</summary>
    static string CalledWith(Item item) => item.type switch
    {
        ItemID.WormFood => "EaterOfWorlds",
        ItemID.BloodySpine => "BrainOfCthulhu",
        ItemID.ClothierVoodooDoll => "Skeletron",
        ItemID.MechanicalEye => "Twins",
        ItemID.MechanicalWorm => "Destroyer",
        ItemID.MechanicalSkull => "SkeletronPrime",
        ItemID.LihzahrdPowerCell => "Golem",
        _ => item.ModItem is not { Mod.Name: "CalamityMod", Name: var name } ? null : name switch
        {
            "DecapoditaSprout" => "Crabulon",
            "Teratoma" => "HiveMind",
            "BloodyWormFood" => "Perforators",
            "Seafood" => "AquaticScourge",
            "EyeofDesolation" => CalamitasClone,
            "Abombination" => "PlaguebringerGoliath",
            "ProfanedShard" => Guardians,
            "ProfanedCore" => Providence,
            "ExoticPheromones" => "Dragonfolly",
            "MarkofProvidence" => CeaselessVoid, // the Rune of Kos
            "NecroplasmicBeacon" => "Polterghast",
            _ => null,
        },
    };

    static bool IsOfCalamity(Projectile projectile, string name) => projectile.ModProjectile is { Mod.Name: "CalamityMod" } own && own.Name == name;

    // Nobody else changes the name of the Clone here.
    void KeepName(DropPotions original, NPC npc, ref string name)
    {
        string own = name;
        original(npc, ref name);
        if (IsBlocked(CalamitasClone, out int head) && npc.type == head)
            name = own;
    }

    // Infernum has Luminance set the life of its bosses, and that only asks whether the mode is on.
    int GetBalancedHP(Func<NPC, int> original, NPC npc) => IsBlocked(npc.type) ? npc.lifeMax : original(npc);

    // These only ask for the mode too. A blocked boss gets what the game itself would do, as in a world without the mode.

    void UnlessBlocked<T>(Change<T> original, object self, NPC npc, ref T value)
    {
        if (!IsBlocked(npc.type))
            original(self, npc, ref value);
    }

    bool CanHitPlayer(CanHit original, object self, NPC npc, Player target, ref int cooldownSlot) =>
        IsBlocked(npc.type) || original(self, npc, target, ref cooldownSlot);

    bool PreKill(Func<object, NPC, bool> original, object self, NPC npc) => IsBlocked(npc.type) || original(self, npc);

    void ApplyFromProjectile(ProjectileHit original, NPC npc, ref NPC.HitModifiers modifiers, Projectile projectile)
    {
        if (!IsBlocked(npc.type))
            original(npc, ref modifiers, projectile);
    }

    void HitEffect(Action<object, NPC, NPC.HitInfo> original, object self, NPC npc, NPC.HitInfo hit)
    {
        if (!IsBlocked(npc.type))
            original(self, npc, hit);
    }

    bool PreDraw(Func<object, NPC, SpriteBatch, Vector2, Color, bool> original, object self, NPC npc, SpriteBatch spriteBatch, Vector2 screenPosition, Color drawColor) =>
        IsBlocked(npc.type) || original(self, npc, spriteBatch, screenPosition, drawColor);

    // Infernum's things for single enemies hang on this. Of our bosses that is only the Primordial Wyrm.
    void OnHitByNPC(Action<object, NPC, Player.HurtInfo> original, object self, NPC npc, Player.HurtInfo hurtInfo)
    {
        if (!IsBlocked(npc.type))
            original(self, npc, hurtInfo);
    }

    // Infernum detours or edits these methods of Calamity, and with its mode on they do nothing. For a blocked boss, Calamity's
    // own code runs. It looks itself whether the boss is there.

    Func<Drawing, object, NPC, SpriteBatch, Vector2, Color, bool> DrawFreeHead(Drawing own) => (original, self, npc, spriteBatch, screenPosition, drawColor) =>
        (npc.type == NPCID.GolemHeadFree && IsBlocked(npc.type) ? own : original)(self, npc, spriteBatch, screenPosition, drawColor);

    Action<Action<NPC, SpriteBatch, Vector2, Color>, NPC, SpriteBatch, Vector2, Color> DrawCultistShield(Action<NPC, SpriteBatch, Vector2, Color> own) => (original, npc, spriteBatch, screenPosition, drawColor) =>
        (npc.type is NPCID.CultistBoss or NPCID.CultistBossClone && IsBlocked(npc.type) ? own : original)(npc, spriteBatch, screenPosition, drawColor);

    Func<Func<object, Player, bool>, object, Player, bool> ShowCalamitysSky(string key, Func<object, Player, bool> own) => (original, scene, player) =>
        (IsBlocked(key, out _) ? own : original)(scene, player);

    Action<Action<object, Player, bool>, object, Player, bool> ShowCalamitysSkyEffects(string key, Action<object, Player, bool> own) => (original, scene, player, isActive) =>
        (IsBlocked(key, out _) ? own : original)(scene, player, isActive);

    bool BossBar(DrawBar original, object self, SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams bar) =>
        IsBlocked(npc.type) || original(self, spriteBatch, npc, ref bar);

    // Three kinds of methods that Infernum only has for one boss.

    Action<Action<object>, object> UnlessBlocked(string key) => (original, self) =>
    {
        if (!IsBlocked(key, out _))
            original(self);
    };

    Func<Func<object, Player, bool>, object, Player, bool> SceneUnlessBlocked(string key) => (original, self, player) => !IsBlocked(key, out _) && original(self, player);

    Action<Action<object, SpriteBatch>, object, SpriteBatch> DrawingUnlessBlocked(string key) => (original, self, spriteBatch) =>
    {
        if (!IsBlocked(key, out _))
            original(self, spriteBatch);
    };

    // With Infernum's mode, the Aquatic Scourge only comes when it is called, and Signus and the Storm Weaver come by
    // themselves. With Calamity's AI it is the other way round, as in a world without the mode. In some places Infernum
    // empties the whole list in every world. The game's own enemies, which have the number 0, show whether it did.
    void EditSpawnPool(Action<object, IDictionary<int, float>, NPCSpawnInfo> original, object self, IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
    {
        (int Type, float? Chance) Before(string key) => !IsBlocked(key, out int head) ? default : (head, pool.TryGetValue(head, out float chance) ? chance : null);
        var (scourge, signus, weaver) = (Before("AquaticScourge"), Before(Signus), Before(StormWeaver));
        bool hadOthers = pool.ContainsKey(0);
        original(self, pool, spawnInfo);
        bool isEmptied = hadOthers && !pool.ContainsKey(0);
        PutBack(scourge);
        PutBack(signus);
        PutBack(weaver);

        void PutBack((int Type, float? Chance) boss)
        {
            if (boss.Type == 0)
                return;
            if (boss.Chance is { } chance && !isEmptied)
                pool[boss.Type] = chance;
            else
                pool.Remove(boss.Type);
        }
    }

    // The Rune of Kos. Infernum's code stands in front of Calamity's in every world. With its mode on, the rune also works while
    // one of the three is there, to wake one that waits. With Calamity's AI none waits, so then only one of them at a time.

    /// <summary>The boss that the rune calls here, or null. In the order in which Infernum asks.</summary>
    static string CalledBy(Player player) => player.ZoneDungeon ? CeaselessVoid : player.ZoneUnderworldHeight ? Signus : player.ZoneSkyHeight ? StormWeaver : null;

    // One with Infernum's AI somewhere else does not count. It may only be waiting.
    bool CanUseRune(Func<object, Player, bool> original, object self, Player player) => original(self, player)
        && !(CalledBy(player) is { } key && IsBlocked(key, out _) && (IsInBlockedFight(CeaselessVoid) || IsInBlockedFight(Signus) || IsInBlockedFight(StormWeaver)));

    // In the dungeon Infernum's rune only wakes the Ceaseless Void that waits there. For a blocked one, this does what Infernum
    // does without its mode. The other two are called in the same way with and without it.
    bool UseRune(Func<object, Player, bool> original, object self, Player player)
    {
        if (CalledBy(player) != CeaselessVoid || !IsBlocked(CeaselessVoid, out int head))
            return original(self, player);
        SoundEngine.PlaySound(_members.CeaselessVoidSound(), player.Center);
        // On a client nothing can spawn, so it asks the server.
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: head);
        else
            _members.SpawnBoss.Invoke(null, [player.Center, head, _members.ExactPosition(), 1f, 0f, 0f, 1f]);
        return false;
    }

    // Infernum looks for the boss at this place. When there is none, the effect also fades out.
    void CeaselessVoidView(Action<object> original, object self)
    {
        int place = _members.CeaselessVoidPlace();
        if (place < 0 || !IsBlocked(CeaselessVoid, out _))
        {
            original(self);
            return;
        }
        _members.SetCeaselessVoidPlace(-1);
        try
        {
            original(self);
        }
        finally
        {
            _members.SetCeaselessVoidPlace(place);
        }
    }

    // The same for the sky of the Devourer of Gods. Without one Infernum still shows it when the player has turned it on with a
    // monolith.
    T WithoutDevourer<T>(Func<T> original)
    {
        int place = _members.DevourerPlace();
        if (place < 0 || !IsInBlockedFight(Devourer))
            return original();
        _members.SetDevourerPlace(-1);
        try
        {
            return original();
        }
        finally
        {
            _members.SetDevourerPlace(place);
        }
    }

    bool DevourerSkyIsActive(Func<object, Player, bool> original, object self, Player player) => WithoutDevourer(() => original(self, player));

    void DevourerSkyEffects(Action<object, Player, bool> original, object self, Player player, bool isActive) => WithoutDevourer(() =>
    {
        original(self, player, isActive);
        return true;
    });

    bool AllowsScreenEffects(Func<object, object, FilterManager, bool> original, object self, object gamesOwn, FilterManager filters) => WithoutDevourer(() => original(self, gamesOwn, filters));

    void NoteDefeatedProvidence(Action<object, NPC> original, object self, NPC npc)
    {
        if (!IsBlocked(npc.type))
            original(self, npc);
    }

    // For a Holy Blast, true is all that is left of this method without Infernum's own end for it.
    bool ProjectilePreKill(Func<object, Projectile, int, bool> original, object self, Projectile projectile, int timeLeft) =>
        IsOfCalamity(projectile, "HolyBlast") && (IsBlocked(Providence, out _) || IsBlocked(Guardians, out _)) || original(self, projectile, timeLeft);

    void NoteDefeatedMechs(Action<object, Player, int> original, object self, Player player, int place)
    {
        if (!IsBlocked(Main.npc[place].type))
            original(self, player, place);
    }

    void UpdateBuff(UpdateBuffs original, object self, int type, Player player, ref int place)
    {
        if (!IsInBlockedFight(CeaselessVoid))
            original(self, type, player, ref place);
    }

    // With Infernum's mode on, the Profaned Shard only works at the cliff in the Profaned Garden, and first shows a ritual.
    Func<Func<object, Player, T>, object, Player, T> UseCalamitysShard<T>(Func<object, Player, T> own) => (original, self, player) =>
        (IsBlocked(Guardians, out _) ? own : original)(self, player);

    // What Infernum changes around the player during three other fights.

    // It gets Calamity's method and leaves it out during the fight.
    void AbyssEffects(Action<object, object, object> original, object self, object calamitysOwn, object player)
    {
        if (IsInBlockedFight("PrimordialWyrm"))
            ((Delegate)calamitysOwn).DynamicInvoke(player);
        else
            original(self, calamitysOwn, player);
    }

    bool WaterSlowsDown(Func<object, bool> original, object self) =>
        IsInBlockedFight("PrimordialWyrm") || IsInBlockedFight("AquaticScourge") || original(self);

    // With the scourge there, Infernum's edit changes how fast the poison comes and goes, and switches off the Effigy of Decay.
    // An edit of our own at the start, before Infernum's, and not a hook: so all detours of the method still count. One of them
    // is Infernum's too, and keeps the poison out of the first layer of the Abyss in every world.
    ILHook UseCalamitysPoison(Action<object> own) => new(_members.UpdateBadLifeRegen, il =>
    {
        var start = new ILCursor(il);
        var theirs = start.Next;
        start.Emit(OpCodes.Ldarg_0);
        start.EmitDelegate((object player) =>
        {
            if (!IsInBlockedFight("AquaticScourge"))
                return false;
            own(player);
            return true;
        });
        start.Emit(OpCodes.Brfalse, theirs);
        start.Emit(OpCodes.Ret);
    });

    // Everything else that this method forbids is about other items.
    bool CanUseItem(Func<object, Item, Player, bool> original, object self, Item item, Player player) =>
        item.type == ItemID.RodofDiscord && MayTeleport() || original(self, item, player);

    void UpdateInventory(Action<object, Item, Player> original, object self, Item item, Player player)
    {
        if (!MayTeleport())
            original(self, item, player);
    }

    /// <summary>One of the two bosses that forbid it is here, and none that Infernum has.</summary>
    bool MayTeleport()
    {
        // Asked for every item of the player's, so first what is quick.
        bool isDevourerBlocked = IsBlocked(Devourer, out _), areGuardiansBlocked = IsBlocked(Guardians, out int commander);
        if (!isDevourerBlocked && !areGuardiansBlocked)
            return false;
        bool isDevourerHere = _members.DevourerPlace() is >= 0 and var place && Main.npc[place].active;
        if (isDevourerHere && !isDevourerBlocked)
            return false;
        if (!areGuardiansBlocked)
            commander = ModContent.TryFind("CalamityMod", "ProfanedGuardianCommander", out ModNPC found) ? found.Type : NPCID.None;
        bool areGuardiansHere = commander != NPCID.None && NPC.AnyNPCs(commander);
        return areGuardiansHere ? areGuardiansBlocked : isDevourerHere;
    }
}
