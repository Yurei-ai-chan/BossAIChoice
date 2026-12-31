using Terraria.ModLoader;

namespace BossAIChoiceOldFights;

public sealed class BossAIChoiceOldFightsMod : Mod
{
    // Not left to OverhaulPrime.FindProblem: a client that only follows its server never has to ask that.
    public override void PostSetupContent() => OtherMods.Find();

    public override void Unload() => OtherMods.Forget();
}
