using Microsoft.Xna.Framework.Graphics;

namespace BossAIChoiceOldFights.Empress;

/// <summary>
/// The pictures and shaders of the installed Calamity Overhaul that this fight uses. One shader has been changed there since then, so the
/// old one is in our own mod.
/// </summary>
internal static class EmpressAssets
{
    /// <summary>For projectiles that draw themselves.</summary>
    public const string NoPicture = "InnoVault/Assets/placeholder2";

    // Before the fields below, which put themselves on this list.
    static readonly OverhaulFiles Files = new();

    public static readonly OverhaulAsset<Texture2D> SoftGlow = Picture("Masking/SoftGlow");
    public static readonly OverhaulAsset<Texture2D> StarTexture_White = Picture("Masking/StarTexture_White");
    public static readonly OverhaulAsset<Texture2D> StarFlare01 = Picture("Masking/StarFlare01");
    public static readonly OverhaulAsset<Texture2D> PerlinNoise = Picture("Masking/PerlinNoise");
    public static readonly OverhaulAsset<Texture2D> DiffusionCircle4 = Picture("Masking/DiffusionCircle4");

    // InnoVault loads the picture of a particle itself.
    public static readonly string GlowPath = Listed("Masking/SoftGlow");
    public static readonly string StarPath = Listed("Masking/StarTexture_White");
    public static readonly string RipplePath = Listed("Masking/DiffusionCircle5");

    // The installed ones are the same as in the old version.
    public static readonly OverhaulAsset<Effect> AuroraShader = new(Listed("Effects/EmpressAurora"));
    public static readonly OverhaulAsset<Effect> LanceBeamShader = new(Listed("Effects/EmpressLanceBeam"));
    public static readonly OverhaulAsset<Effect> SunbeamShader = new(Listed("Effects/EmpressSunbeam"));
    public static readonly OverhaulAsset<Effect> ShockRingShader = new(Listed("Effects/ShockRing"));

    public static readonly OverhaulAsset<Effect> ScreenPrismShader = OurShader("EmpressScreenPrism");

    /// <returns>The first file that the installed Calamity Overhaul does not have, or null.</returns>
    public static string FindMissing() => Files.FindMissing();

    static OverhaulAsset<Texture2D> Picture(string path) => Files.Picture(path);

    static string Listed(string path) => Files.Add(path);

    static OverhaulAsset<Effect> OurShader(string name) => new($"{nameof(BossAIChoiceOldFights)}/Empress/Effects/{name}");
}
