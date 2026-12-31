using System;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace BossAIChoiceOldFights.Empress;

/// <summary>
/// Today's Calamity Overhaul has a new fight for her that is switched off, but what it does to a player whom she touches is still on: longer
/// immunity, and by day a burn that makes the next touch take half of the life. The old fight did not have that, so it waits while she is ours.
/// Without these two methods there is nothing to do.
/// </summary>
internal sealed class TodaysScorch : ModSystem
{
    const string Scorch = "CalamityOverhaul.Content.NPCs.BrutalNPCs.BrutalEmpressOfLight.Core.EmpressScorchPlayer";

    delegate void Modify(object self, ref Player.HurtModifiers modifiers);

    delegate void ModifyHook(Modify original, object self, ref Player.HurtModifiers modifiers);

    public override void PostSetupContent()
    {
        const BindingFlags own = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var scorch = ModLoader.TryGetMod(OverhaulFiles.Overhaul, out var overhaul) ? overhaul.Code.GetType(Scorch) : null;
        if (scorch?.GetMethod(nameof(ModPlayer.ModifyHurt), own) is { } modifyHurt)
            MonoModHooks.Add(modifyHurt, (ModifyHook)ModifyHurt);
        if (scorch?.GetMethod(nameof(ModPlayer.OnHurt), own) is { } onHurt)
            MonoModHooks.Add(onHurt, (Action<Action<object, Player.HurtInfo>, object, Player.HurtInfo>)OnHurt);
    }

    static void ModifyHurt(Modify original, object self, ref Player.HurtModifiers modifiers)
    {
        if (!OverhaulEmpress.IsEmpressOurs)
            original(self, ref modifiers);
    }

    static void OnHurt(Action<object, Player.HurtInfo> original, object self, Player.HurtInfo info)
    {
        if (!OverhaulEmpress.IsEmpressOurs)
            original(self, info);
    }
}
