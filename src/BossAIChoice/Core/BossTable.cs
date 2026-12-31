using System.Linq;
using Terraria.ID;

namespace BossAIChoice.Core;

/// <summary>
/// Every boss with a choice, in the order in which one meets them. To take one out, delete its entry here and its field in
/// <see cref="ChoiceConfig"/>.
/// </summary>
internal static class BossTable
{
    static readonly AiOwner[] Everybody = [AiOwner.Vanilla, AiOwner.Calamity, AiOwner.Infernum, AiOwner.Overhaul];

    static readonly BossGroup Twins = Vanilla("Twins", "Twins", NPCID.Retinazer, NPCID.Spazmatism) with
    {
        JoinsMechdusa = true,
        HitProjectiles = [ProjectileID.CursedFlameHostile, ProjectileID.EyeFire],
    };

    static readonly BossGroup Destroyer = Vanilla("Destroyer", "Destroyer", NPCID.TheDestroyer, NPCID.TheDestroyerBody, NPCID.TheDestroyerTail, NPCID.Probe) with { JoinsMechdusa = true };

    static readonly BossGroup SkeletronPrime = Vanilla("SkeletronPrime", "Prime", NPCID.SkeletronPrime, NPCID.PrimeCannon, NPCID.PrimeSaw, NPCID.PrimeVice, NPCID.PrimeLaser) with { JoinsMechdusa = true };

    public static readonly BossGroup[] All =
    [
        Vanilla("KingSlime", "KingSlime", NPCID.KingSlime, NPCID.SlimeSpiked) with
        {
            CalamityHelpers = ["KingSlimeJewelRuby"],
            Shared = [NPCID.BlueSlime, NPCID.UmbrellaSlime, NPCID.RainbowSlime], // everywhere in the world, the last two in the rain
        },
        Vanilla("EyeOfCthulhu", "EyeOfCthulhu", NPCID.EyeofCthulhu, NPCID.ServantofCthulhu),
        Vanilla("EaterOfWorlds", "EoW", NPCID.EaterofWorldsHead, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail),
        Vanilla("BrainOfCthulhu", "BoC", NPCID.BrainofCthulhu, NPCID.Creeper) with
        {
            CalamityHelpers = ["BrainIllusion", "FalseBrain", "BloodBomb"],
            ClearsCalamityForOverhaul = true,
        },
        Vanilla("QueenBee", "QueenBee", NPCID.QueenBee) with
        {
            // From hives, and in the jungle. The bat only in worlds "Get fixed boi".
            Shared = [NPCID.Bee, NPCID.BeeSmall, NPCID.HornetFatty, NPCID.HornetHoney, NPCID.HornetStingy, NPCID.Hellbat],
            SharedOfCalamity = ["PlagueCharger", "PlagueChargerLarge"], // in the jungle
        },
        Vanilla("Skeletron", "Skeletron", NPCID.SkeletronHead, NPCID.SkeletronHand) with
        {
            Shared = [NPCID.DarkCaster, NPCID.DiabolistWhite], // only in worlds "For the worthy", the second in "Get fixed boi"
        },
        Vanilla("Deerclops", "Deerclops", NPCID.Deerclops) with { CalmedProjectiles = [ProjectileID.DeerclopsIceSpike, ProjectileID.DeerclopsRangedProjectile] },
        Vanilla("WallOfFlesh", "WallOfFlesh", NPCID.WallofFlesh, NPCID.WallofFleshEye, NPCID.TheHungry, NPCID.TheHungryII, NPCID.LeechHead, NPCID.LeechBody, NPCID.LeechTail) with
        {
            Shared = [NPCID.FireImp], // only in worlds "For the worthy"
        },
        Vanilla("QueenSlime", "QueenSlime", NPCID.QueenSlimeBoss, NPCID.QueenSlimeMinionBlue, NPCID.QueenSlimeMinionPink, NPCID.QueenSlimeMinionPurple),
        Twins,
        Destroyer,
        SkeletronPrime,
        Mechdusa(SkeletronPrime, Twins, Destroyer),
        Vanilla("Plantera", "Plantera", NPCID.Plantera, NPCID.PlanterasHook, NPCID.PlanterasTentacle, NPCID.Spore) with
        {
            CalamityHelpers = ["PlanterasFreeTentacle"],
            CalmedProjectiles = [ProjectileID.SeedPlantera, ProjectileID.PoisonSeedPlantera],
            HitProjectiles = [ProjectileID.ThornBall],
        },
        Vanilla("Golem", "Golem", NPCID.Golem, NPCID.GolemHead, NPCID.GolemFistLeft, NPCID.GolemFistRight, NPCID.GolemHeadFree),
        Vanilla("DukeFishron", "DukeFishron", NPCID.DukeFishron, NPCID.Sharkron, NPCID.Sharkron2) with
        {
            Shared = [NPCID.DetonatingBubble], // also from Calamity's Anahita and Aquatic Aberrations
            CalmedProjectiles = [ProjectileID.Cthulunado],
        },
        Vanilla("EmpressOfLight", "EmpressOfLight", NPCID.HallowBoss) with
        {
            Offered = [AiOwner.Vanilla, AiOwner.Calamity, AiOwner.Infernum],
            // Infernum keeps a dying Prismatic Lacewing alive until its own Empress takes it away.
            Callers = [NPCID.EmpressButterfly],
            CalmedProjectiles = [ProjectileID.HallowBossLastingRainbow],
        },
        Vanilla("LunaticCultist", "Cultist", NPCID.CultistBoss, NPCID.CultistBossClone, NPCID.CultistDragonHead, NPCID.CultistDragonBody1, NPCID.CultistDragonBody2,
            NPCID.CultistDragonBody3, NPCID.CultistDragonBody4, NPCID.CultistDragonTail, NPCID.AncientCultistSquidhead) with
        {
            Shared = [NPCID.AncientDoom, NPCID.AncientLight], // also from the Primordial Wyrm
            CalmedProjectiles = [ProjectileID.CultistBossIceMist, ProjectileID.AncientDoomProjectile],
            HitProjectiles = [ProjectileID.CultistBossIceMist, ProjectileID.CultistBossLightningOrbArc, ProjectileID.CultistBossFireBall, ProjectileID.CultistBossFireBallClone],
        },
        Vanilla("MoonLord", "MoonLord", NPCID.MoonLordCore, NPCID.MoonLordHead, NPCID.MoonLordHand, NPCID.MoonLordFreeEye, NPCID.MoonLordLeechBlob) with
        {
            ProjectileTypes = [ProjectileID.PhantasmalSphere, ProjectileID.MoonLeech, ProjectileID.PhantasmalBolt],
            CalmedProjectiles = [ProjectileID.PhantasmalEye, ProjectileID.PhantasmalSphere, ProjectileID.PhantasmalDeathray, ProjectileID.MoonLeech],
            HitProjectiles = [ProjectileID.PhantasmalEye, ProjectileID.PhantasmalSphere, ProjectileID.PhantasmalDeathray, ProjectileID.PhantasmalBolt],
        },

        Calamity("DesertScourge", "DesertScourgeHead", "DesertScourge", "DesertScourge") with { Shared = [NPCID.Vulture] },
        Calamity("Crabulon", "Crabulon", "Crabulon", "Crabulon"),
        Calamity("HiveMind", "HiveMind", "HiveMind", "HiveMind") with
        {
            NotInTheFight = ["HiveTumor"],
            Shared = [NPCID.EaterofSouls, NPCID.DevourerHead, NPCID.DevourerBody, NPCID.DevourerTail, NPCID.Corruptor],
        },
        Calamity("Perforators", "PerforatorHive", "Perforator", "Perforators") with
        {
            NotInTheFight = ["PerforatorCyst"],
            Shared = [NPCID.Crimera],
        },
        Calamity("SlimeGod", "SlimeGodCore", "SlimeGod", "SlimeGod"),
        Calamity("Cryogen", "Cryogen", "Cryogen", "Cryogen") with
        {
            Shared = [NPCID.IceGolem, NPCID.RedDevil], // only in worlds "For the worthy", the second in "Get fixed boi"
        },
        Calamity("AquaticScourge", "AquaticScourgeHead", "AquaticScourge", "AquaticScourge") with { SleepsAtFirst = true },
        Calamity("BrimstoneElemental", "BrimstoneElemental", "BrimstoneElemental", "BrimstoneElemental"),
        Calamity("CalamitasClone", "CalamitasClone", "CalClone", "CalamitasShadow"),
        Calamity("Leviathan", "Leviathan", "Leviathan", "Leviathan") with
        {
            NotInTheFight = ["LeviathanStart"],
            Shared = [NPCID.DetonatingBubble], // Duke Fishron's
        },
        Calamity("AstrumAureus", "AstrumAureus", "AstrumAureus", "AstrumAureus"),
        Calamity("PlaguebringerGoliath", "PlaguebringerGoliath", "PlaguebringerGoliath", "PlaguebringerGoliath"),
        Calamity("Ravager", "RavagerBody", "Ravager", "Ravager"),
        Calamity("AstrumDeus", "AstrumDeusHead", "AstrumDeus", "AstrumDeus") with { CalamityProjectiles = ["DeusRitualDrama"] },
        Calamity("ProfanedGuardians", "ProfanedGuardianCommander", "ProfanedGuardians", "ProfanedGuardians") with
        {
            SharedOfCalamity = ["ProfanedRocks"], // Infernum's Providence uses them too
        },
        Calamity("Dragonfolly", "Dragonfolly", "Bumblebirb", "Dragonfolly"),
        Calamity("Providence", "Providence", "Providence", "Providence"),
        Calamity("CeaselessVoid", "CeaselessVoid", "CeaselessVoid", "CeaselessVoid") with { WaitsWhileZero = 0 },
        Calamity("StormWeaver", "StormWeaverHead", "StormWeaver", "StormWeaver") with { WaitsWhileZero = 1 },
        Calamity("Signus", "Signus", "Signus", "Signus") with { WaitsWhileZero = 1 },
        Calamity("Polterghast", "Polterghast", "Polterghast", "Polterghast") with { SharedOfCalamity = ["PhantomSpiritL"] },
        Calamity("OldDuke", "OldDuke", "OldDuke", "OldDuke"),
        Calamity("DevourerOfGods", "DevourerofGodsHead", "DevourerofGods", "DoG"),
        Calamity("Yharon", "Yharon", "Yharon", "Yharon"),
        Calamity("ExoMechs", "Draedon", "ExoMechs", "Draedon") with { HasFoldersBelow = true }, // Draedon is there from the call to the end
        Calamity("SupremeCalamitas", "SupremeCalamitas", "SupremeCalamitas", "SupremeCalamitas"),
        Calamity("PrimordialWyrm", "PrimordialWyrmHead", "PrimordialWyrm", "AdultEidolonWyrm") with
        {
            Shared = [NPCID.AncientDoom, NPCID.AncientLight], // the Lunatic Cultist's
            SharedOfCalamity = ["Eidolist", "EidolonWyrmHead", "EidolonWyrmBody", "EidolonWyrmBodyAlt", "EidolonWyrmTail"], // in the Abyss
        },
    ];

    static BossGroup Vanilla(string key, string infernumFolder, params int[] types) => new(key, types, [], Everybody) { InfernumFolder = infernumFolder };

    // Infernum turns its mode off in the only worlds that have her, and its AI does not know her. In Overhaul, the Destroyer does not
    // join the others.
    static BossGroup Mechdusa(params BossGroup[] parts) => new("Mechdusa", [.. parts.SelectMany(part => part.NpcTypes)], [.. parts.SelectMany(part => part.ProjectileTypes)], [AiOwner.Vanilla, AiOwner.Calamity])
    {
        JoinedFrom = [.. parts.Select(part => part.Key)],
        CalamityHelpers = [.. parts.SelectMany(part => part.CalamityHelpers)],
        CalmedProjectiles = [.. parts.SelectMany(part => part.CalmedProjectiles)],
        HitProjectiles = [.. parts.SelectMany(part => part.HitProjectiles)],
    };

    static BossGroup Calamity(string key, string head, string folder, string infernumFolder) => new(key, [], [], [AiOwner.Calamity, AiOwner.Infernum])
    {
        CalamityHead = head,
        CalamityFolder = folder,
        InfernumFolder = infernumFolder,
    };
}
