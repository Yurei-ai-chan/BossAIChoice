using System;
using Microsoft.Xna.Framework.Graphics;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Cultist;

/// <summary>
/// The pictures of the installed Calamity Overhaul that this fight uses, and its four shaders. The installed version does not have three
/// of the shaders any more and a changed fourth one, so they are in our own mod.
/// </summary>
internal static class CultistAssets
{
    /// <summary>For projectiles that draw themselves.</summary>
    public const string NoPicture = "InnoVault/Assets/placeholder2";

    // Before the fields below, which put themselves on this list.
    static readonly OverhaulFiles Files = new();

    public static readonly OverhaulAsset<Texture2D> SoftGlow = Picture("Masking/SoftGlow");
    public static readonly OverhaulAsset<Texture2D> DiffusionCircle = Picture("Masking/DiffusionCircle");
    public static readonly OverhaulAsset<Texture2D> StarGlow01 = Picture("Masking/StarGlow01");
    public static readonly OverhaulAsset<Texture2D> SlashStreak01 = Picture("Masking/SlashStreak01");
    public static readonly OverhaulAsset<Texture2D> LightShot = Picture("Masking/LightShot");
    public static readonly OverhaulAsset<Texture2D> LightShotAlt = Picture("Masking/LightShotAlt");
    public static readonly OverhaulAsset<Texture2D> ThunderTrail = Picture("Masking/ThunderTrail");
    public static readonly OverhaulAsset<Texture2D> Fire = Picture("Masking/Fire");
    public static readonly OverhaulAsset<Texture2D> TearFlame01 = Picture("Masking/TearFlame01");
    public static readonly OverhaulAsset<Texture2D> TearSpread01 = Picture("Masking/TearSpread01");
    public static readonly OverhaulAsset<Texture2D> Fog = Picture("Masking/Fog");
    public static readonly OverhaulAsset<Texture2D> PerlinNoise = Picture("Masking/PerlinNoise");

    // InnoVault loads the picture of a particle itself.
    public static readonly string LinePath = Listed("Masking/Line");
    public static readonly string StarPath = Listed("Masking/StarGlow01");
    public static readonly string SmokePath = Listed("Masking/SmokeWisp01");
    public static readonly string BoltPath = Listed("Masking/ThunderTrail");
    public static readonly string TrianglePath = Listed("Masking/Triangle");
    public static readonly string RingPath = Listed("Masking/DiffusionCircle4");

    public static readonly OverhaulAsset<Effect> SigilShader = OurShader("CultistSigil");
    public static readonly OverhaulAsset<Effect> ElementOrbShader = OurShader("CultistElementOrb");
    public static readonly OverhaulAsset<Effect> CrystalShader = OurShader("CultistCrystal");
    public static readonly OverhaulAsset<Effect> VeilShader = OurShader("CultistVeil");

    static readonly Lazy<OverhaulAsset<Texture2D>> CalamitySparkle = new(() => PictureOfCalamity("ThinSparkle"));
    static readonly Lazy<OverhaulAsset<Texture2D>> CalamityBloom = new(() => PictureOfCalamity("BloomCircle"));

    /// <summary>The light in the middle of a ring. Null without Calamity, then it is only a ring.</summary>
    public static Texture2D Sparkle => CalamitySparkle.Value?.Value;

    /// <summary>As <see cref="Sparkle"/>.</summary>
    public static Texture2D Bloom => CalamityBloom.Value?.Value;

    /// <returns>The first picture that the installed Calamity Overhaul does not have, or null.</returns>
    public static string FindMissing() => Files.FindMissing();

    static OverhaulAsset<Texture2D> Picture(string path) => Files.Picture(path);

    static string Listed(string path) => Files.Add(path);

    static OverhaulAsset<Effect> OurShader(string name) => new($"{nameof(BossAIChoiceOldFights)}/Cultist/Effects/{name}");

    static OverhaulAsset<Texture2D> PictureOfCalamity(string name) =>
        ModContent.HasAsset("CalamityMod/Particles/" + name) ? new("CalamityMod/Particles/" + name) : null;
}
