using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;

namespace BossAIChoiceOldFights.Prime;

/// <summary>What Skeletron Prime and the Twins say in the chat.</summary>
internal static class PrimeTexts
{
    // The names in the localization files, under "OldPrime"
    public const string
        CoinGun = nameof(CoinGun),
        SpazmatismComes = nameof(SpazmatismComes),
        RetinazerComes = nameof(RetinazerComes),
        SpazmatismDamaged = nameof(SpazmatismDamaged),
        RetinazerDamaged = nameof(RetinazerDamaged),
        TargetDead = nameof(TargetDead),
        Leaving = nameof(Leaving),
        MissionFailed = nameof(MissionFailed);

    /// <summary>Everybody reads it once and in their own language. A client on its own says nothing.</summary>
    public static void Say(string name, Color color)
    {
        string key = $"Mods.{nameof(BossAIChoiceOldFights)}.OldPrime.{name}";
        if (Main.netMode == NetmodeID.Server)
            ChatHelper.BroadcastChatMessage(NetworkText.FromKey(key), color);
        else if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(Language.GetTextValue(key), color);
    }
}
