using System.IO;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace BossAIChoice;

/// <summary>
/// The life of a boss on the clients. The game does not send how much it can have at most: a client works that out itself, without our
/// factor. So the server says it, with everything else about the NPC.
/// </summary>
internal sealed class LifeSync : GlobalNPC
{
    // For every NPC, because the other side has to read the same number of bits.
    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
    {
        bool isOurs = ModContent.GetInstance<ChoiceSystem>().MayHaveOurLife(npc.type);
        bitWriter.WriteBit(isOurs);
        if (!isOurs)
            return;
        binaryWriter.Write(npc.lifeMax);
        // One that has left can still have some.
        binaryWriter.Write(npc.active ? npc.life : 0);
    }

    // The game has read the life before this, and compared it with its own number.
    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
    {
        if (!bitReader.ReadBit())
            return;
        npc.lifeMax = binaryReader.ReadInt32();
        npc.life = binaryReader.ReadInt32();
    }
}
