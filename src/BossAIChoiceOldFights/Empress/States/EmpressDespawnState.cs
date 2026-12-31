// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/States/EmpressDespawnState.cs at commit 0d48d1651f.

using InnoVault.PRT;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Empress.States;

/// <summary>She rises and fades away, because nobody is left to fight.</summary>
[VaultState((int)EmpressStateIndex.Despawn, typeof(EmpressStateContext))]
internal class EmpressDespawnState : EmpressStateBase
{
    public override string StateName => "EmpressDespawn";
    public override EmpressStateIndex StateIndex => EmpressStateIndex.Despawn;

    private const int TotalTime = 110;

    public override void OnEnter(EmpressStateContext context) {
        base.OnEnter(context);
        context.Npc.damage = 0;
        PlayLocal(SoundID.Item165 with { Volume = 0.9f }, context.Npc.Center);
    }

    public override IEmpressState OnUpdate(EmpressStateContext context) {
        NPC npc = context.Npc;
        Timer++;

        npc.damage = 0;
        npc.velocity = Vector2.Lerp(npc.velocity, new Vector2(0f, -6.5f), 0.045f);
        npc.Opacity = MathHelper.Clamp(1f - Timer / (TotalTime - 20f), 0f, 1f);

        context.Pose = EmpressPose.Idle;
        context.PoseTimer = 0f;

        if (!VaultUtils.isServer && Timer % 2 == 0) {
            float hue = Main.rand.NextFloat();
            PRTLoader.NewParticle<PRT_EmpressPetalDust>(npc.Center + Main.rand.NextVector2Circular(70f, 90f),
                new Vector2(Main.rand.NextFloat(-0.5f, 0.5f), Main.rand.NextFloat(-2.6f, -1.2f)),
                EmpressMotion.Prism(hue, 0.62f), Main.rand.NextFloat(0.5f, 0.95f))?.Configure(44, hue);
        }

        if (Timer >= TotalTime && !VaultUtils.isClient) {
            npc.active = false;
            npc.netUpdate = true;
        }
        return null;
    }
}
