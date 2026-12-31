using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoice;

/// <summary>Tells a player who joins what is in force. Something can have changed after they got the world.</summary>
internal sealed class ChoicePlayer : ModPlayer
{
    // On a server the game never says that a player is new. It introduces them to all others, with their own number as the sender, and
    // then all others to them. The first of these happens once, and from then on they get our packets like everybody else.
    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
    {
        if (Main.netMode == NetmodeID.Server && toWho == -1 && fromWho == Player.whoAmI)
            ModContent.GetInstance<ChoiceSystem>().Tell(fromWho);
    }
}
