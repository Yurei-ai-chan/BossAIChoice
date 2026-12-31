using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights;

/// <summary>What one old fight takes from the installed Calamity Overhaul. Each fight has a list of its own, so that a missing picture only stops that one.</summary>
internal sealed class OverhaulFiles
{
    public const string Overhaul = "CalamityOverhaul";

    /// <summary>The length of the name of the mod in front of a path.</summary>
    public static readonly int Prefix = Overhaul.Length + 1;

    readonly List<string> _paths = [];

    /// <param name="path">Inside of the folder "Assets", without an ending.</param>
    public OverhaulAsset<Texture2D> Picture(string path) => new(Add(path));

    /// <returns>The whole path.</returns>
    public string Add(string path)
    {
        path = $"{Overhaul}/Assets/{path}";
        _paths.Add(path);
        return path;
    }

    /// <returns>The first file that is not there, or null. A server has no pictures and no sounds.</returns>
    public string FindMissing() => Main.dedServ ? null : _paths.FirstOrDefault(path => !ModContent.HasAsset(path))?[Prefix..];
}

/// <summary>Loaded at its first use, on a client.</summary>
internal sealed class OverhaulAsset<T>(string path) where T : class
{
    Asset<T> _asset;

    public T Value => (_asset ??= ModContent.Request<T>(path, AssetRequestMode.ImmediateLoad)).Value;
}
