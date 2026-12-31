using System;
using System.IO;
using Terraria.ModLoader;

namespace BossAIChoice;

public sealed class BossAIChoiceMod : Mod
{
    /// <summary>
    /// Call("Applied", "SkeletronPrime") returns the name of the <see cref="Core.AiOwner"/> whose AI the boss uses now, or "Mod/Name"
    /// of an <see cref="AddedAI"/>, and null for a boss that is not on the list. Every other call returns null.
    /// </summary>
    public override object Call(params object[] args) => args is ["Applied", string key]
        ? Array.Find(ModContent.GetInstance<ChoiceSystem>().Groups, state => state.Group.Key == key)?.Name
        : null;

    // The server has only one thing to say.
    public override void HandlePacket(BinaryReader reader, int whoAmI) => ModContent.GetInstance<ChoiceSystem>().NetReceive(reader);
}
