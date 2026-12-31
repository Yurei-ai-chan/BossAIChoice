// Ported from Calamity Overhaul, MIT License, Copyright 2023 HoCha113 (LICENSE-CalamityOverhaul.txt).
// Source: Content/NPCs/BrutalNPCs/BrutalLunaticCultist/States/CultistWeaveState.cs at commit b1e67bdfad.

using System;
using Terraria;
using Terraria.ID;

namespace BossAIChoiceOldFights.Cultist.States;

/// <summary>The pause between two attacks. He changes his element, moves to another side of his target and chooses what comes next. After he was seen through or stopped he staggers here.</summary>
/// <remarks>npc.ai[1]: why he staggers (1 seen through, 2 ritual stopped, 3 exhausted), [3]: the side</remarks>
[VaultState((int)CultistStateIndex.Weave, typeof(CultistStateContext))]
internal class CultistWeaveState : CultistStateBase
{
    public override string StateName => "Weave";
    public override CultistStateIndex StateIndex => CultistStateIndex.Weave;

    private const int BlinkMoment = 16;

    private int Duration(CultistStateContext ctx) {
        int baseTime = ctx.IsPhase2 ? 34 : 46;
        if (ctx.IsDeathMode) {
            baseTime -= 6;
        }
        return baseTime;
    }

    public override void OnEnter(CultistStateContext context) {
        base.OnEnter(context);
        if (!VaultUtils.isClient) {
            context.AdvanceElement();
            context.Npc.ai[3] = Main.rand.Next(2);
            context.Npc.netUpdate = true;
        }
        else if (context.StaggerTimer > 50 && (int)context.Npc.ai[1] == 1) {
            CultistMirrorBlinkState.PlayRevealFx(context);
        }
    }

    public override ICultistState OnUpdate(CultistStateContext context) {
        NPC npc = context.Npc;
        Player player = context.Target;
        Timer++;

        FaceTarget(context);
        context.ElementAura = 0.85f;
        context.CastGlow = 0.3f + 0.2f * (float)Math.Sin(Timer * 0.3f);

        bool staggered = context.StaggerTimer > 0;
        if (staggered) {
            context.CastPose = CultistPose.Stand;
            context.SkipDefaultHover = true;
            npc.velocity *= 0.9f;
            if (!VaultUtils.isServer && Main.rand.NextBool(5)) {
                CultistRenderHelper.SpawnElementMote(npc.Center + Main.rand.NextVector2Circular(30f, 40f),
                    -Vector2.UnitY * Main.rand.NextFloat(0.5f, 1.5f), context.Element, 0.6f, 20);
            }
            return null;
        }
        if (!VaultUtils.isClient && npc.ai[1] != 0f) {
            npc.ai[1] = 0f;
            npc.netUpdate = true;
        }

        CultistScreenFX.DeclareVeil(npc.Center, 0.1f, context.Element);

        int side = (int)npc.ai[3] % 2 == 0 ? 1 : -1;
        if ((int)Timer == BlinkMoment && player.Alives()) {
            Vector2 target = player.Center + new Vector2(side * 440f, -280f);
            if (!VaultUtils.isClient) {
                CultistBossAI.BlinkTo(context, target);
            }
            else {
                CultistRenderHelper.BlinkOut(npc.Center, context.Element);
                CultistRenderHelper.BlinkIn(target, context.Element);
            }
        }

        if (player.Alives()) {
            SetHover(context, player.Center + new Vector2(side * 440f, -280f));
        }

        if (Timer >= Duration(context) && !VaultUtils.isClient) {
            return ChooseNextAttack(context);
        }
        return null;
    }

    private ICultistState ChooseNextAttack(CultistStateContext context) {
        ICultistState[] cycle = context.IsPhase2
            ? new ICultistState[] {
                new CultistElementBarrageState(),
                new CultistMirrorBlinkState(),
                new CultistAncientAssaultState(),
                new CultistSigilVolleyState(),
                new CultistElementWheelState(),
                new CultistElementBarrageState(),
                new CultistGrandRitualState(),
                new CultistAncientAssaultState(),
            }
            : new ICultistState[] {
                new CultistElementBarrageState(),
                new CultistSigilVolleyState(),
                new CultistMirrorBlinkState(),
                new CultistElementBarrageState(),
                new CultistElementWheelState(),
                new CultistGrandRitualState(),
            };

        ICultistState next = cycle[context.AttackCycleIndex % cycle.Length];
        context.AttackCycleIndex++;

        if (next is CultistGrandRitualState
            && (NPC.AnyNPCs(NPCID.CultistDragonHead) || NPC.AnyNPCs(NPCID.AncientCultistSquidhead))) {
            next = new CultistSigilVolleyState();
        }
        return next;
    }
}
