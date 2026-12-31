using Microsoft.Xna.Framework.Graphics;
using Terraria.Audio;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Prime;

/// <summary>
/// Everything that is taken from the installed Calamity Overhaul: pictures, shaders, sounds and one debuff. Nothing of it is in
/// our own mod. A picture is loaded when it is drawn for the first time.
/// </summary>
internal static class OverhaulAssets
{
    public const string Overhaul = OverhaulFiles.Overhaul;

    // Before the fields below, which put themselves on this list.
    static readonly OverhaulFiles Files = new();

    // Skeletron Prime, in frames from top to bottom. The second picture of each pair is what glows by itself.
    public static readonly OverhaulAsset<Texture2D> Head = Picture("NPCs/BSP/BrutalSkeletron");
    public static readonly OverhaulAsset<Texture2D> HeadGlow = Picture("NPCs/BSP/BrutalSkeletronGlow");
    public static readonly OverhaulAsset<Texture2D> Cannon = Picture("NPCs/BSP/BSPCannon");
    public static readonly OverhaulAsset<Texture2D> CannonGlow = Picture("NPCs/BSP/BSPCannonGlow");
    public static readonly OverhaulAsset<Texture2D> Laser = Picture("NPCs/BSP/BSPlaser");
    public static readonly OverhaulAsset<Texture2D> LaserGlow = Picture("NPCs/BSP/BSPlaserGlow");
    public static readonly OverhaulAsset<Texture2D> Vice = Picture("NPCs/BSP/BSPPliers");
    public static readonly OverhaulAsset<Texture2D> ViceGlow = Picture("NPCs/BSP/BSPPliersGlow");
    public static readonly OverhaulAsset<Texture2D> Saw = Picture("NPCs/BSP/BSPSAW");
    public static readonly OverhaulAsset<Texture2D> SawGlow = Picture("NPCs/BSP/BSPSAWGlow");
    public static readonly OverhaulAsset<Texture2D> UpperArm = Picture("NPCs/BSP/BSPRAM");
    public static readonly OverhaulAsset<Texture2D> UpperArmGlow = Picture("NPCs/BSP/BSPRAMGlow");
    public static readonly OverhaulAsset<Texture2D> Forearm = Picture("NPCs/BSP/BSPRAM_Forearm");
    public static readonly OverhaulAsset<Texture2D> ForearmGlow = Picture("NPCs/BSP/BSPRAM_ForearmGlow");

    // The Twins
    public static readonly OverhaulAsset<Texture2D> Spazmatism = Picture("NPCs/BEYE/Spazmatism");
    public static readonly OverhaulAsset<Texture2D> SpazmatismSecond = Picture("NPCs/BEYE/SpazmatismAlt");
    public static readonly OverhaulAsset<Texture2D> Retinazer = Picture("NPCs/BEYE/Retinazer");
    public static readonly OverhaulAsset<Texture2D> RetinazerSecond = Picture("NPCs/BEYE/RetinazerAlt");

    // The two Destroyers of the storm and its probes
    public static readonly OverhaulAsset<Texture2D> WormHead = Picture("NPCs/BTD/Head");
    public static readonly OverhaulAsset<Texture2D> WormHeadGlow = Picture("NPCs/BTD/Head_Glow");
    public static readonly OverhaulAsset<Texture2D> WormBody = Picture("NPCs/BTD/Body");
    public static readonly OverhaulAsset<Texture2D> WormBodyWithoutProbe = Picture("NPCs/BTD/Body_Stingless");
    public static readonly OverhaulAsset<Texture2D> WormTail = Picture("NPCs/BTD/Tail");
    public static readonly OverhaulAsset<Texture2D> Probe = Picture("NPCs/BTD/Probe");

    // Shapes for lines, light and trails
    public static readonly OverhaulAsset<Texture2D> LaserLine = Picture("Masking/MaskLaserLine");
    public static readonly OverhaulAsset<Texture2D> SlashBlur = Picture("Masking/SlashFlatBlurHVMirror");
    public static readonly OverhaulAsset<Texture2D> Dissolve = Picture("Masking/Extra_193");
    public static readonly OverhaulAsset<Texture2D> SoftGlow = Picture("Masking/SoftGlow");
    public static readonly OverhaulAsset<Texture2D> Star = Picture("Masking/StarTexture");
    public static readonly OverhaulAsset<Texture2D> Circle = Picture("Masking/DiffusionCircle");
    public static readonly OverhaulAsset<Texture2D> CircleBright = Picture("Masking/DiffusionCircle6");
    public static readonly OverhaulAsset<Texture2D> CircleFire = Picture("Masking/DiffusionCircle3");
    public static readonly OverhaulAsset<Texture2D> BloodRed = Picture("ColorBar/BloodRed_Bar");
    public static readonly OverhaulAsset<Texture2D> Fireball = Picture("Projectiles/Fireball");

    // InnoVault loads the picture of a particle itself.
    public static readonly string FirePath = Listed("Masking/DiffusionCircle3");
    public static readonly string LightPath = Listed("Masking/Photosphere");
    public static readonly string GlowPath = Listed("Masking/SoftGlow");
    public static readonly string SmokePath = Listed("Masking/Smoke");
    public static readonly string SparkPath = Listed("Masking/Extra_98");

    public static readonly OverhaulAsset<Effect> StormHalo = new(Listed("Effects/PrimeHalo"));
    public static readonly OverhaulAsset<Effect> GradientTrail = new(Listed("Effects/GradientTrail"));
    public static readonly OverhaulAsset<Effect> Thermal = new(Listed("Effects/DestroyerThermalOutline"));

    // Calamity Overhaul registers these heads for the map itself.
    static readonly string PrimeMapHead = Listed("NPCs/BSP/Skeletron_Head");
    static readonly string SpazmatismMapHead = Listed("NPCs/BEYE/Spazmatism_Head");
    static readonly string SpazmatismSecondMapHead = Listed("NPCs/BEYE/SpazmatismAlt_Head");
    static readonly string RetinazerMapHead = Listed("NPCs/BEYE/Retinazer_Head");
    static readonly string RetinazerSecondMapHead = Listed("NPCs/BEYE/RetinazerAlt_Head");

    public static readonly SoundStyle Repair = new(Listed("Sounds/MechanicalFullBloodFlow"));
    public static readonly SoundStyle ArmsAppear = new(Listed("Sounds/SpawnArmMgs"));

    /// <summary>A sound of Calamity. Without that mod it is a roar of the game.</summary>
    public static SoundStyle Enraged => ModContent.HasAsset(EnragedPath) ? new SoundStyle(EnragedPath) : Terraria.ID.SoundID.ForceRoar;

    const string EnragedPath = "CalamityMod/Sounds/Custom/ExoMechs/AresEnraged";
    const string Hellburn = Overhaul + "/HellburnBuff";

    /// <summary>What burns everybody who is outside of the storm.</summary>
    public static int HellburnType => ModContent.TryFind<ModBuff>(Hellburn, out var buff) ? buff.Type : Terraria.ID.BuffID.OnFire3;

    public static void UsePrimeHead(ref int slot) => UseHead(PrimeMapHead, ref slot);

    public static void UseSpazmatismHead(bool second, ref int slot) => UseHead(second ? SpazmatismSecondMapHead : SpazmatismMapHead, ref slot);

    public static void UseRetinazerHead(bool second, ref int slot) => UseHead(second ? RetinazerSecondMapHead : RetinazerMapHead, ref slot);

    /// <returns>The first thing that the installed Calamity Overhaul does not have, or null. A server has no pictures and no sounds.</returns>
    public static string FindMissing() => ModContent.TryFind<ModBuff>(Hellburn, out _) ? Files.FindMissing() : Hellburn[OverhaulFiles.Prefix..];

    static void UseHead(string path, ref int slot)
    {
        int found = ModContent.GetModBossHeadSlot(path);
        if (found >= 0)
            slot = found;
    }

    static OverhaulAsset<Texture2D> Picture(string path) => Files.Picture(path);

    static string Listed(string path) => Files.Add(path);
}
