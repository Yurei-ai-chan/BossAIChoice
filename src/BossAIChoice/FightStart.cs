using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace BossAIChoice;

/// <summary>Says when a boss has come. The next update would be too late for what it calls in its first one.</summary>
internal sealed class FightStart : GlobalNPC
{
    public override void OnSpawn(NPC npc, IEntitySource source) => ModContent.GetInstance<ChoiceSystem>().HasCome(npc);
}
