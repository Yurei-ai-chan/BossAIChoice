using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossChoiceTests;

/// <summary>
/// The hooks of 0.2.0 on the real methods. Most of these need a running game to do anything, so each gets a line of ours at
/// its start: it tells whether the method was reached.
/// </summary>
static class InstalledHookTests
{
    const BindingFlags Any = InstalledModTests.Any;

    internal static Func<string> _reachedBy;
    static string _reached;

    static void Arrive() => _reached = _reachedBy();

    internal static ILHook Watch(MethodInfo method) => new(method, il => new ILCursor(il).EmitDelegate(Arrive));

    /// <summary>What the method was reached with, or null. It may fail after that: the game is not running.</summary>
    internal static string Reach(MethodInfo method, object self, object[] arguments, out object result)
    {
        _reached = null;
        result = null;
        try
        {
            result = method.Invoke(self, arguments);
        }
        catch (TargetInvocationException) when (_reached != null)
        {
        }
        return _reached;
    }

    static object Hit<T>() where T : struct => default(T);

    public static void Infernum_does_nothing_to_blocked_bosses()
    {
        const string Global = "InfernumMode.Core.GlobalInstances.GlobalNPCOverrides";
        var code = InstalledModTests.CodeOf("InfernumMode");
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"));
        Check.Equal(null, adapter.Problem, "problem");
        _reachedBy = () => "reached";

        object self = InstalledModTests.New(code, Global);
        Player player = new();
        Projectile projectile = new();
        // With what the game itself returns: nothing, or true.
        (string Name, bool IsTrue, Func<NPC, object[]> Arguments)[] methods =
        [
            ("BossHeadSlot", false, npc => [npc, 7]),
            ("BossHeadSpriteEffects", false, npc => [npc, SpriteEffects.FlipHorizontally]),
            ("ModifyTypeName", false, npc => [npc, "its own name"]),
            ("HitEffect", false, npc => [npc, Hit<NPC.HitInfo>()]),
            ("ModifyIncomingHit", false, npc => [npc, Hit<NPC.HitModifiers>()]),
            ("PreDraw", true, npc => [npc, null, Vector2.Zero, Color.White]),
            ("PreKill", true, npc => [npc]),
            ("CanHitPlayer", true, npc => [npc, player, 3]),
            ("ApplyFromProjectile", false, npc => [npc, Hit<NPC.HitModifiers>(), projectile]),
        ];
        var found = methods.Select(method => method.Name == "ApplyFromProjectile"
            ? code.GetType("InfernumMode.Core.Balancing.BalancingChangesManager", true).GetMethod(method.Name, Any)
            : code.GetType(Global, true).GetMethod(method.Name, Any)).ToArray();
        var watches = found.Select(Watch).ToArray();
        try
        {
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            for (int i = 0; i < methods.Length; i++)
            {
                var (name, isTrue, argumentsFor) = methods[i];
                InstalledModTests.CheckHook(found[i]);
                Check.Equal("reached", Reach(found[i], self, argumentsFor(InstalledModTests.Npc(NPCID.SkeletronPrime)), out _), name + " for another boss");

                var npc = InstalledModTests.Npc(NPCID.EyeofCthulhu);
                object[] arguments = argumentsFor(npc), before = [.. arguments];
                Check.Equal(null, Reach(found[i], self, arguments, out object result), name + " for the blocked boss");
                Check.Equal(isTrue ? true : null, result, name + " returns what the game does");
                Check.True(arguments.SequenceEqual(before), name + " changes nothing");
            }
            adapter.SetBlocked(Bosses.Eye, false);
            for (int i = 0; i < methods.Length; i++)
                Check.Equal("reached", Reach(found[i], self, methods[i].Arguments(InstalledModTests.Npc(NPCID.EyeofCthulhu)), out _), methods[i].Name + " after it was given back");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var watch in watches)
                watch.Dispose();
        }
        foreach (var method in found)
            Check.Equal(0, InstalledModTests.HooksOn(method), "hooks left on " + method.Name);
    }

    public static void The_base_of_each_method_is_what_we_return()
    {
        var game = new Plain();
        int slot = 0;
        Check.True(game.PreKill(null) && game.PreDraw(null, null, default, default) && game.CanHitPlayer(null, null, ref slot), "true in the game itself");
        // So a mod's method that does something would be seen here.
        foreach (string name in new[] { "BossHeadSlot", "BossHeadSpriteEffects", "ModifyTypeName", "HitEffect", "ModifyIncomingHit" })
            Check.True(typeof(GlobalNPC).GetMethod(name).GetMethodBody().GetILAsByteArray().All(code => code is 0x00 or 0x2A), name + " is empty in the game itself");
    }

    sealed class Plain : GlobalNPC;

    public static void Infernum_leaves_the_player_alone_in_a_blocked_fight()
    {
        const string Edits = "InfernumMode.Core.ILEditingStuff.";
        const int Scourge = 2, Wyrm = 3;
        var code = InstalledModTests.CodeOf("InfernumMode");
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"));
        _reachedBy = () => "Infernum";

        var abyssEdit = code.GetType(Edits + "DisableAbyssEffectsDuringWyrm", true);
        var waterEdit = code.GetType(Edits + "DisableWaterEffectsInFightsHook+<>c", true);
        var abyss = abyssEdit.GetMethod("AbyssEffects_Detour", Any);
        var water = waterEdit.GetMethods(Any).Single(method => method.ReturnType == typeof(bool) && method.GetParameters().Length == 0);
        var calamityPlayer = InstalledModTests.CodeOf("CalamityMod").GetType("CalamityMod.CalPlayer.CalamityPlayer", true);
        object player = InstalledModTests.New(calamityPlayer.Assembly, calamityPlayer.FullName);
        var (abyssSelf, waterSelf) = (InstalledModTests.New(code, abyssEdit.FullName), InstalledModTests.New(code, waterEdit.FullName));
        // Calamity's own method, as Infernum's edit gets it.
        var passed = new List<object>();
        var calamitysOwn = Delegate.CreateDelegate(abyss.GetParameters()[0].ParameterType, passed, typeof(List<object>).GetMethod("Add"));
        string Who()
        {
            passed.Clear();
            string abyssBy = Reach(abyss, abyssSelf, [calamitysOwn, player], out _) ?? (passed.Count == 1 && passed[0] == player ? "Calamity" : "nobody");
            string waterBy = Reach(water, waterSelf, [], out object isWet) ?? ((bool)isWet ? "game" : "nobody");
            return abyssBy + " " + waterBy;
        }

        var watches = new[] { abyss, water }.Select(Watch).ToArray();
        InstalledModTests.ClearNpcs();
        try
        {
            // Two other NPCs stand in for the bosses, whose types only exist in the game.
            var scourge = new BossGroup("AquaticScourge", [Scourge], [], []);
            var wyrm = new BossGroup("PrimordialWyrm", [Wyrm], [], []);
            Check.True(adapter.SetBlocked(scourge, true) && adapter.SetBlocked(wyrm, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            Check.Equal("Infernum Infernum", Who(), "abyss and water without a boss");
            (Main.npc[0].type, Main.npc[0].active) = (Scourge, true);
            Check.Equal("Infernum game", Who(), "with the Aquatic Scourge");
            Main.npc[0].type = Wyrm;
            Check.Equal("Calamity game", Who(), "with the Primordial Wyrm");
            adapter.SetBlocked(wyrm, false);
            Check.Equal("Infernum Infernum", Who(), "with a Wyrm that Infernum may have");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var watch in watches)
                watch.Dispose();
            InstalledModTests.ClearNpcs();
        }
        foreach (var method in new[] { abyss, water })
            Check.Equal(0, InstalledModTests.HooksOn(method), "hooks left on " + method.Name);
    }

    public static void Calamity_changes_no_projectile_of_a_blocked_boss()
    {
        const string World = "CalamityMod.World.CalamityWorld";
        var code = InstalledModTests.CodeOf("CalamityMod");
        var adapter = new CalamityAdapter(code);
        _reachedBy = () => "reached";
        object npcs = InstalledModTests.New(code, "CalamityMod.NPCs.CalamityGlobalNPC"), projectiles = InstalledModTests.New(code, "CalamityMod.Projectiles.CalamityGlobalProjectile");
        var hit = npcs.GetType().GetMethod("HitEffect", Any);
        var (preAI, ai, canDamage, preDraw) = (Of("PreAI"), Of("AI"), Of("CanDamage"), Of("PreDraw"));
        MethodInfo Of(string name) => projectiles.GetType().GetMethod(name, Any);

        // An ice spike that is not yet out does no damage in Revengeance.
        static Projectile Shot(int type)
        {
            var shot = new Projectile { type = type, hostile = true, damage = 10, velocity = Vector2.One, timeLeft = 660 };
            shot.ai[0] = 10;
            return shot;
        }
        string Reached() => string.Join(" ", new[] { ("HitEffect", Reach(hit, npcs, [InstalledModTests.Npc(NPCID.PlanterasTentacle), Hit<NPC.HitInfo>()], out _)) }
            .Concat(new int[] { 275, 276, 386, 464, 593, 872, 961, 962 }.SelectMany(type => new[]
            {
                ($"PreAI{type}", Reach(preAI, projectiles, [Shot(type)], out _)),
                ($"AI{type}", Reach(ai, projectiles, [Shot(type)], out _)),
                ($"CanDamage{type}", Reach(canDamage, projectiles, [Shot(type)], out _)),
                ($"PreDraw{type}", Reach(preDraw, projectiles, [Shot(type), Color.White], out _)),
            })).Where(call => call.Item2 == null).Select(call => call.Item1));

        BossGroup[] groups = [Bosses.Of("Plantera"), .. BossTable.All.Where(group => group.CalmedProjectiles.Length > 0).Select(group => Bosses.Resolved(group.Key).SharedPart)];
        var watches = new[] { hit, preAI, ai, canDamage, preDraw }.Select(Watch).ToArray();
        InstalledModTests.Write(code, World, "revenge", true);
        try
        {
            canDamage.Invoke(projectiles, [Shot(961)]);
            Check.Equal(false, canDamage.Invoke(projectiles, [Shot(961)]), "a spike in Revengeance");
            foreach (var group in groups)
                Check.True(adapter.SetBlocked(group, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            Check.Equal("HitEffect PreAI275 PreAI276 PreAI386 PreAI464 PreAI593 PreAI961 PreDraw961 PreAI962", Reached(), "left out for blocked bosses");
            Check.Equal(null, canDamage.Invoke(projectiles, [Shot(961)]), "a spike of a blocked Deerclops");
            Check.Equal(true, preAI.Invoke(projectiles, [Shot(386)]), "the game's own AI runs");

            // A weapon of the player's can take this much off its damage, in every world.
            var weakened = InstalledModTests.New(code, "CalamityMod.Projectiles.CalamityGlobalProjectile");
            weakened.GetType().GetField("flatDR", Any).SetValue(weakened, 10);
            var spike = Shot(961);
            Check.Equal(false, canDamage.Invoke(weakened, [spike]), "a spike without damage");
            Check.Equal(961, spike.type, "still a spike");

            // Calamity's method wants a player in a world. In its place, one that only makes them faster.
            using (new ILHook(ai, HastenOnly))
            {
                foreach (var (type, speed) in new[] { (872, Vector2.One), (871, Vector2.One * 2) })
                {
                    var shot = Shot(type);
                    ai.Invoke(projectiles, [shot]);
                    Check.Equal(speed, shot.velocity, "speed of " + type);
                }
            }
            // Something else is blocked, so that the hooks are still there.
            adapter.SetBlocked(Bosses.Eye, true);
            foreach (var group in groups)
                adapter.SetBlocked(group, false);
            Check.Equal("", Reached(), "left out for others");
            Check.Equal(false, canDamage.Invoke(projectiles, [Shot(961)]), "a spike of another Deerclops");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var watch in watches)
                watch.Dispose();
            InstalledModTests.Write(code, World, "revenge", false);
        }
        foreach (var method in new[] { hit, preAI, ai, canDamage, preDraw })
            Check.Equal(0, InstalledModTests.HooksOn(method), "hooks left on " + method.Name);
    }

    static BossGroup Fight(string key) => Bosses.Resolved(key).SharedPart;

    public static void Calamity_lets_hits_against_blocked_worms_through()
    {
        const string Global = "CalamityMod.NPCs.CalamityGlobalNPC", World = "CalamityMod.World.CalamityWorld", Sets = "CalamityMod.Systems.Collections.CalamityNPCTypeSets";
        var code = InstalledModTests.CodeOf("CalamityMod");
        var adapter = new CalamityAdapter(code);
        var hit = code.GetType(Global, true).GetMethod("ModifyIncomingHit", Any);
        foreach (string set in new[] { "EaterOfWorlds", "Destroyer", "AstrumDeus" })
            Check.True(code.GetType(Sets, true).GetField(set, Any) != null, "the list of " + set);
        // The mod fills these while the game loads.
        InstalledModTests.Write(code, Sets, "EaterOfWorlds", new List<int> { 13, 14, 15 });
        InstalledModTests.Write(code, Sets, "Destroyer", new List<int> { 134, 135, 136 });
        InstalledModTests.Write(code, Sets, "AstrumDeus", new List<int>());
        object global = InstalledModTests.New(code, Global);
        global.GetType().GetField("newAI", Any).SetValue(global, new float[4]);
        string Damage(int type)
        {
            var npc = InstalledModTests.Npc(type);
            npc.ichor = true;
            object[] arguments = [npc, new NPC.HitModifiers()];
            hit.Invoke(global, arguments);
            var modifiers = (NPC.HitModifiers)arguments[1];
            Check.True(modifiers.Defense.Flat != default(NPC.HitModifiers).Defense.Flat, $"the general rules count for {type}");
            return modifiers.FinalDamage.Multiplicative.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
        }
        string All() => string.Join(" ", new int[] { 13, 14, 15, 134, 135, 136 }.Select(Damage));

        const string Little = "0.005 0.005 0.005", Full = "1.000 1.000 1.000";
        InstalledModTests.Write(code, World, "revenge", true);
        try
        {
            Check.Equal($"{Little} {Little}", All(), "in Revengeance");
            Check.True(adapter.SetBlocked(Bosses.Of("Destroyer"), true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            Check.Equal($"{Little} {Full}", All(), "with a blocked Destroyer");
            adapter.SetBlocked(Bosses.Of("EaterOfWorlds"), true);
            Check.Equal($"{Full} {Full}", All(), "with both blocked");
            Check.Equal(true, InstalledModTests.Read(code, World, "revenge"), "the mode is still on");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            string after = All();
            InstalledModTests.Write(code, World, "revenge", false);
            Check.Equal($"{Little} {Little}", after, "given back");
        }
        Check.Equal(0, DetourManager.GetDetourInfo(hit).ILHooks.Count(), "hooks left");
    }

    public static void Calamity_adds_nothing_to_hits_by_a_blocked_boss()
    {
        const string World = "CalamityMod.World.CalamityWorld";
        var code = InstalledModTests.CodeOf("CalamityMod");
        var adapter = new CalamityAdapter(code);
        var calamityPlayer = code.GetType("CalamityMod.CalPlayer.CalamityPlayer", true);
        var (modify, hitBy) = (calamityPlayer.GetMethod("ModifyHitByProjectile", Any), calamityPlayer.GetMethod("OnHitByProjectile", Any));
        object npcs = InstalledModTests.New(code, "CalamityMod.NPCs.CalamityGlobalNPC");
        var (touch, fallThrough) = (npcs.GetType().GetMethod("OnHitPlayer", Any), npcs.GetType().GetMethod("CanFallThroughPlatforms", Any));

        // Without a running game these methods stop somewhere after the part that counts here.
        static void Try(MethodInfo method, object self, object[] arguments)
        {
            try
            {
                method.Invoke(self, arguments);
            }
            catch (TargetInvocationException e) when (e.InnerException is NullReferenceException or KeyNotFoundException or IndexOutOfRangeException)
            {
            }
        }
        string BuffsBy(MethodInfo method, int type, object hit)
        {
            var player = new Player { creativeGodMode = true }; // no damage to the defense, which needs a running game
            object self = InstalledModTests.New(code, calamityPlayer.FullName);
            typeof(ModType<Player, ModPlayer>).GetProperty("Entity").SetValue(self, player);
            Try(method, self, [new Projectile { type = type, hostile = true, friendly = true, damage = 10 }, hit]);
            return string.Join(" ", player.buffType.Where(buff => buff > 0));
        }
        string Hits() => $"mist {BuffsBy(modify, 464, new Player.HurtModifiers())}, "
            + string.Join(", ", new[] { 96, 101, 277, 466 }.Select(type => $"{type} {BuffsBy(hitBy, type, new Player.HurtInfo { Damage = 10 })}"));

        const string Revengeance = "mist 46, 96 39, 101 39, 277 70, 466 144";
        InstalledModTests.Write(code, World, "revenge", true);
        try
        {
            Check.Equal(Revengeance, Hits(), "in Revengeance");
            Check.Equal(true, fallThrough.Invoke(npcs, [InstalledModTests.Npc(NPCID.GolemHeadFree)]), "Golem's head and platforms in Revengeance");
            foreach (string key in new[] { "Twins", "LunaticCultist" })
                Check.True(adapter.SetBlocked(Fight(key), true), "blocked: " + adapter.Problem);
            adapter.SetBlocked(Bosses.Of("Golem"), true);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            Check.Equal("mist , 96 , 101 , 277 70, 466 ", Hits(), "with the Twins and the Cultist blocked");
            Check.Equal(null, fallThrough.Invoke(npcs, [InstalledModTests.Npc(NPCID.GolemHeadFree)]), "the game decides about platforms");
            foreach (var method in new[] { modify, hitBy, touch })
                Check.Equal(1, DetourManager.GetDetourInfo(method).ILHooks.Count(), "edits of " + method.Name);
            adapter.SetBlocked(Fight("Twins"), false);
            Check.Equal("mist , 96 39, 101 39, 277 70, 466 ", Hits(), "with the Cultist only");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            string after = Hits();
            InstalledModTests.Write(code, World, "revenge", false);
            Check.Equal(Revengeance, after, "given back");
        }
    }

    public static void A_blocked_Golem_falls()
    {
        var code = InstalledModTests.CodeOf("CalamityMod");
        var adapter = new CalamityAdapter(code);
        object npcs = InstalledModTests.New(code, "CalamityMod.NPCs.CalamityGlobalNPC");
        var defaults = npcs.GetType().GetMethod("SetDefaults", Any);
        bool Floats(int type)
        {
            var npc = InstalledModTests.Npc(type);
            defaults.Invoke(npcs, [npc]);
            Check.Equal(7, npc.defense, "the rest of the method counts");
            return npc.noGravity;
        }
        // Calamity's method wants a running game. In its place, what it does to Golem, and something else.
        using var onlyThis = new ILHook(defaults, il =>
        {
            var start = new ILCursor(il);
            start.Emit(OpCodes.Ldarg_1);
            start.EmitDelegate((NPC npc) => { (npc.noGravity, npc.defense) = (true, 7); });
            start.Emit(OpCodes.Ret);
        });
        try
        {
            Check.True(Floats(NPCID.Golem), "in Revengeance");
            Check.True(adapter.SetBlocked(Bosses.Of("Golem"), true), "blocked: " + adapter.Problem);
            InstalledModTests.CheckHook(defaults);
            Check.True(!Floats(NPCID.Golem) && Floats(NPCID.GolemHead) && Floats(NPCID.Plantera), "only the body falls");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
        }
        Check.True(Floats(NPCID.Golem), "given back");
    }

    public static void Infernums_sky_and_boss_bars_are_not_for_a_blocked_boss()
    {
        var code = InstalledModTests.CodeOf("InfernumMode");
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"));
        _reachedBy = () => "Infernum";
        MethodInfo Scene(string name) => code.GetType("InfernumMode.Content.Skies." + name, true).GetMethod("IsSceneEffectActive", Any);
        var (sky, yharons, clones, bar) = (Scene("SCalSkyScene"), Scene("YharonSkyScene"), Scene("CalShadowSkyScene"), code.GetType("InfernumMode.Core.GlobalInstances.InfernumGlobalBossBar", true).GetMethod("PreDraw", Any));
        string Who(MethodInfo method, params object[] arguments) => Reach(method, InstalledModTests.New(code, method.DeclaringType.FullName), arguments, out object result) ?? result.ToString();
        string Bar(int type) => Who(bar, null, InstalledModTests.Npc(type), new BossBarDrawParams());
        string All() => $"{Who(sky, new Player())} {Who(yharons, new Player())} {Who(clones, new Player())} {Bar(NPCID.Golem)} {Bar(NPCID.BrainofCthulhu)} {Bar(NPCID.Plantera)}";

        var watches = new[] { sky, yharons, clones, bar }.Select(Watch).ToArray();
        try
        {
            foreach (var group in new[] { Bosses.Of("Golem"), Bosses.Of("BrainOfCthulhu"), Calamitas, Clone, Yharon })
                Check.True(adapter.SetBlocked(group, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            foreach (var method in new[] { sky, yharons, bar })
                InstalledModTests.CheckHook(method);
            // The effect for the Clone is also there in a world without Infernum's mode.
            Check.Equal("False False Infernum True True Infernum", All(), "three skies and three bars");
            adapter.SetBlocked(Calamitas, false);
            Check.Equal("Infernum False Infernum True True Infernum", All(), "each sky for its own boss");
            adapter.SetBlocked(Bosses.Eye, true);
            foreach (var group in new[] { Bosses.Of("Golem"), Bosses.Of("BrainOfCthulhu"), Clone, Yharon })
                adapter.SetBlocked(group, false);
            Check.Equal("Infernum Infernum Infernum Infernum Infernum Infernum", All(), "given back");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var watch in watches)
                watch.Dispose();
        }
        foreach (var method in new[] { sky, yharons, clones, bar })
            Check.Equal(0, InstalledModTests.HooksOn(method), "hooks left on " + method.Name);
    }

    internal static ILHook[] AnswerOnly(MethodInfo mode, IEnumerable<MethodInfo> methods) => methods.Select(method => new ILHook(method, il =>
    {
        var start = new ILCursor(il);
        start.Emit(OpCodes.Call, mode);
        start.EmitDelegate(NoteMode);
        if (method.ReturnType != typeof(void))
        {
            var nothing = new VariableDefinition(il.Import(method.ReturnType));
            il.Body.Variables.Add(nothing);
            start.Emit(OpCodes.Ldloca, nothing);
            start.Emit(OpCodes.Initobj, method.ReturnType);
            start.Emit(OpCodes.Ldloc, nothing);
        }
        start.Emit(OpCodes.Ret);
    })).ToArray();

    /// <summary>What this method of Infernum now hears about its mode.</summary>
    internal static bool Hears(MethodInfo method, params object[] arguments)
    {
        _asksForMode = false;
        method.Invoke(method.IsStatic ? null : InstalledModTests.New(method.Module.Assembly, method.DeclaringType.FullName), arguments);
        return _asksForMode;
    }

    /// <summary>
    /// The mode is on. In place of its own code, each method asks for it once and says what it heard. The adapter edits
    /// that question like those of the method itself. A look at the finished code shows that it has left none out.
    /// </summary>
    public static void Infernums_looks_do_not_hear_of_the_mode_for_a_blocked_boss()
    {
        const string World = "InfernumMode.Core.GlobalInstances.Systems.WorldSaveSystem", Cards = "IntroScreen";
        var (code, luminance, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, luminance, calamity);
        var members = InfernumMembers.Find(code, luminance, calamity, null, out _);
        var mode = members.CanUseCustomAIs.Method;
        var looks = members.Looks;
        Check.Equal("ProfanedGuardians ProfanedGuardiansSky.Draw, EmpressOfLight EmpressOfLightSky.Draw, EmpressOfLight ManipulateSunPositionHook.DrawStrongerSunInColosseum, Deerclops <>c.<DrawBlackout>b__16_3, "
            + "MoonLord MLSkyScene.IsSceneEffectActive, MoonLord MLSky.IsActive, MoonLord DrawVoidBackgroundDuringMLFightHook.PrepareShaderForBG, MoonLord <>c.<DisableMoonLordBuilding_IL>b__1_1, "
            + "Providence NightProvidenceScene.IsSceneEffectActive, Providence NightProvidenceSky.IsActive, DevourerOfGods ChangeDoGHoveringHeadIconHook.DoGHeadBossHeadSlot_Detour, ExoMechs <>c.<ChangeExoMechBackgroundColor_IL>b__3_1",
            string.Join(", ", looks.Where(look => !look.Method.DeclaringType.Name.EndsWith(Cards)).Select(look => $"{look.Key} {look.Method.DeclaringType.Name}.{look.Method.Name}")), "the looks besides cards");
        var cards = looks.Where(look => look.Method.DeclaringType.Name.EndsWith(Cards)).ToArray();
        Check.Equal(Bosses.Single.Length, cards.Select(card => card.Key).Distinct().Count(), "bosses with a card");
        Check.Equal(49, cards.Select(card => card.Method).Distinct().Count(), "cards");

        MethodInfo[] all = [.. looks.Select(look => look.Method), members.AlterGores, members.DrawHealthBar, members.ModifyTooltips,
            members.CanUseCore, members.ProjectileCanHit, members.ProjectileHitsTile, members.ProjectileDefaults, members.ProjectilePreDraw, members.GetAlpha];
        InstalledModTests.Write(code, World, "infernumModeEnabled", true);
        ILHook[] probes = [];
        try
        {
            // The real cards first. A type of a mod that has not started is 0, so that NPC stands in for all bosses of Calamity.
            // The card of the Desert Scourge needs more of the game.
            InstalledModTests.ClearNpcs();
            int[] types = [0, .. BossTable.All.Where(group => !group.IsOfCalamity).Select(group => group.NpcTypes[0])];
            for (int i = 0; i < types.Length; i++)
            {
                (Main.npc[i].type, Main.npc[i].active) = (types[i], true);
                Array.Fill(Main.npc[i].ai, 1);
            }
            InstalledModTests.Write(calamity, "CalamityMod.NPCs.CalamityGlobalNPC", "voidBoss", 0);
            var real = cards.Where(card => card.Key != "DesertScourge").ToArray();
            string Shown() => string.Join(" ", real.Where(card => (bool)card.Method.Invoke(InstalledModTests.New(code, card.Method.DeclaringType.FullName), null)).Select(card => card.Key).Distinct());
            string everybody = string.Join(" ", real.Select(card => card.Key).Distinct());
            Check.Equal(everybody, Shown(), "cards on Auto");
            foreach (var group in BossTable.All.Select(boss => Bosses.Resolved(boss.Key)))
            {
                Check.True(adapter.SetBlocked(group, true), "blocked: " + adapter.Problem);
                Check.Equal(string.Join(" ", real.Select(card => card.Key).Distinct().Where(key => key != group.Key)), Shown(), "cards without " + group.Key);
                adapter.SetBlocked(group, false);
            }
            Check.Equal(everybody, Shown(), "cards given back");
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            adapter.RemoveIdleHooks();

            probes = AnswerOnly(mode, all);
            object[] Nothing(MethodInfo method) => [.. method.GetParameters().Select(parameter => parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null)];
            string Without() => string.Join(" ", looks.Where(look => !Hears(look.Method, Nothing(look.Method))).Select(look => look.Method.DeclaringType.Name));
            Check.Equal("", Without(), "on Auto");
            foreach (var group in BossTable.All.Select(boss => Bosses.Resolved(boss.Key)))
            {
                Check.True(adapter.SetBlocked(group, true), "blocked: " + adapter.Problem);
                Check.Equal(string.Join(" ", looks.Where(look => look.Key == group.Key).Select(look => look.Method.DeclaringType.Name)), Without(), "blocked " + group.Key);
                adapter.SetBlocked(group, false);
            }

            var (eye, prime) = (InstalledModTests.Npc(NPCID.EyeofCthulhu), InstalledModTests.Npc(NPCID.SkeletronPrime));
            bool Gore(IEntitySource source) => Hears(members.AlterGores, null, source, Vector2.Zero, Vector2.Zero, 1, 1f);
            bool Bar(NPC npc) => Hears(members.DrawHealthBar, npc, (byte)1, 1f, Vector2.Zero);
            string Gores() => $"{Gore(eye.GetSource_Death())} {Gore(new EntitySource_Parent(eye))} {Gore(prime.GetSource_Death())} {Gore(new EntitySource_Parent(new Projectile()))} {Gore(null)}, {Bar(eye)} {Bar(prime)}";
            Check.Equal("True True True True True, True True", Gores(), "gores and life bars on Auto");
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("False False True True True, False True", Gores(), "gores and life bars of a blocked boss");

            var complete = all.Select(method =>
            {
                int asks = 0, edited = 0;
                using var reader = new ILHook(method, il =>
                {
                    foreach (var line in il.Instrs.Where(line => line.MatchCall(mode.DeclaringType, mode.Name)))
                    {
                        asks++;
                        edited += line.Next.OpCode.Name.StartsWith("ldarg") ? 1 : 0;
                    }
                });
                return (method.Name, asks, edited);
            }).ToArray();
            foreach (var (name, asks, edited) in complete)
                Check.True(asks >= 2 && asks == edited, $"{name}: {edited} of {asks} questions");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var probe in probes)
                probe.Dispose();
            InstalledModTests.Write(code, World, "infernumModeEnabled", false);
            InstalledModTests.Write(calamity, "CalamityMod.NPCs.CalamityGlobalNPC", "voidBoss", -1);
            InstalledModTests.ClearNpcs();
        }
        foreach (var method in all)
            Check.Equal(0, DetourManager.GetDetourInfo(method).ILHooks.Count(), "edits left on " + method.Name);
    }

    static readonly (string Key, int Type)[] ItemsOfTheGame =
    [
        ("EaterOfWorlds", ItemID.WormFood), ("BrainOfCthulhu", ItemID.BloodySpine), ("Skeletron", ItemID.ClothierVoodooDoll), ("Twins", ItemID.MechanicalEye),
        ("Destroyer", ItemID.MechanicalWorm), ("SkeletronPrime", ItemID.MechanicalSkull), ("Golem", ItemID.LihzahrdPowerCell),
    ];

    static readonly (string Key, string Name)[] ItemsOfCalamity =
    [
        ("Crabulon", "DecapoditaSprout"), ("HiveMind", "Teratoma"), ("Perforators", "BloodyWormFood"), ("AquaticScourge", "Seafood"), ("CalamitasClone", "EyeofDesolation"),
        ("PlaguebringerGoliath", "Abombination"), ("ProfanedGuardians", "ProfanedShard"), ("Dragonfolly", "ExoticPheromones"), ("CeaselessVoid", "MarkofProvidence"), ("Polterghast", "NecroplasmicBeacon"), ("Providence", "ProfanedCore"),
    ];

    /// <summary>A thing of Calamity with what the game gives it when it starts the mod.</summary>
    internal static T OfCalamity<T>(string name) where T : ModType
    {
        var calamity = InstalledModTests.CodeOf("CalamityMod");
        var file = InstalledModTests.New(typeof(Mod).Assembly, "Terraria.ModLoader.Core.TmodFile");
        file.GetType().GetProperty("Name").SetValue(file, "CalamityMod");
        var mod = (Mod)InstalledModTests.New(calamity, "CalamityMod.CalamityMod");
        typeof(Mod).GetProperty("File", Any).SetValue(mod, file);
        var type = calamity.GetTypes().Single(found => found.Name == name && found.IsSubclassOf(typeof(T)));
        var own = (T)InstalledModTests.New(calamity, type.FullName);
        typeof(ModType).GetProperty("Mod", Any).SetValue(own, mod);
        return own;
    }

    internal static Item OfCalamity(string name)
    {
        Item item = new() { type = 6000 };
        typeof(Item).GetProperty("ModItem", Any).SetValue(item, OfCalamity<ModItem>(name));
        return item;
    }

    /// <summary>Infernum's new text for an item that calls a boss is only there when Infernum may have that boss.</summary>
    public static void Items_that_call_a_blocked_boss_keep_their_own_text()
    {
        var (code, luminance, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, luminance, calamity);
        var members = InfernumMembers.Find(code, luminance, calamity, null, out _);
        (string Key, Item Item)[] items =
        [
            .. ItemsOfTheGame.Select(item => (item.Key, new Item { type = item.Type })),
            .. ItemsOfCalamity.Select(item => (item.Key, OfCalamity(item.Name))),
            ("nobody", new Item { type = ItemID.SuspiciousLookingEye }),
            ("nobody", OfCalamity("CosmicWorm")),
        ];
        string Own() => string.Join(" ", items.Where(item => !Hears(members.ModifyTooltips, item.Item, null)).Select(item => item.Key));

        InstalledModTests.Write(code, "InfernumMode.Core.GlobalInstances.Systems.WorldSaveSystem", "infernumModeEnabled", true);
        var probes = AnswerOnly(members.CanUseCustomAIs.Method, [members.ModifyTooltips]);
        try
        {
            Check.Equal("", Own(), "on Auto");
            foreach (var group in BossTable.All.Select(boss => Bosses.Resolved(boss.Key)))
            {
                Check.True(adapter.SetBlocked(group, true), "blocked: " + adapter.Problem);
                Check.Equal(string.Join(" ", items.Where(item => item.Key == group.Key).Select(item => item.Key)), Own(), "blocked " + group.Key);
                adapter.SetBlocked(group, false);
            }
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var probe in probes)
                probe.Dispose();
            InstalledModTests.Write(code, "InfernumMode.Core.GlobalInstances.Systems.WorldSaveSystem", "infernumModeEnabled", false);
        }
    }

    public static void Infernums_bar_has_no_phase_marks_for_a_blocked_boss()
    {
        const string Manager = "InfernumMode.Content.BossBars.BossBarManager";
        var code = InstalledModTests.CodeOf("InfernumMode");
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"));
        var field = code.GetType(Manager, true).GetField("PhaseInfos", Any);
        var marks = (IDictionary)Activator.CreateInstance(field.FieldType);
        int[] types = [NPCID.EyeofCthulhu, NPCID.SkeletronPrime];
        foreach (int type in types)
            marks.Add(type, InstalledModTests.New(code, field.FieldType.GetGenericArguments()[1].FullName));
        object[] before = [.. types.Select(type => marks[type])];
        string Marked() => string.Join(" ", marks.Keys.Cast<int>().Order());
        try
        {
            // Infernum fills the list after we have looked.
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "without a list: " + adapter.Problem);
            field.SetValue(null, marks);
            adapter.SetBlocked(Bosses.Eye, false);
            Check.Equal("4 127", Marked(), "nothing was hidden");
            adapter.SetBlocked(Bosses.Eye, true);
            Check.Equal("127", Marked(), "blocked");
            adapter.SetBlocked(Bosses.Eye, false);
            Check.True(types.Select(type => marks[type]).SequenceEqual(before), "the same marks as before");
            adapter.SetBlocked(Bosses.Of("SkeletronPrime"), true);
            Check.Equal("4", Marked(), "the other one");
            adapter.RestoreAll();
            Check.True(types.Select(type => marks[type]).SequenceEqual(before), "the same marks after leaving the world");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            field.SetValue(null, null);
        }
    }

    delegate void Potions(NPC npc, ref string name);

    delegate void PotionsHook(Potions original, NPC npc, ref string name);

    /// <summary>Another hook stands in for Infernum's, which needs the texts of the game.</summary>
    public static void A_blocked_Clone_is_defeated_under_its_own_name()
    {
        var code = InstalledModTests.CodeOf("InfernumMode");
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"));
        var method = typeof(NPC).GetMethod("DoDeathEvents_DropBossPotionsAndHearts", Any);
        PotionsHook rename = (Potions _, NPC _, ref string name) => name = "new";
        using var infernums = new Hook(method, rename);
        string Name(int type)
        {
            object[] arguments = ["own"];
            method.Invoke(InstalledModTests.Npc(type), arguments);
            return (string)arguments[0];
        }
        try
        {
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("new new new", $"{Name(NPCID.Bird)} {Name(NPCID.EyeofCthulhu)} {Name(NPCID.Bunny)}", "another boss is blocked");
            adapter.SetBlocked(Clone, true);
            Check.Equal("own new new", $"{Name(NPCID.Bird)} {Name(NPCID.EyeofCthulhu)} {Name(NPCID.Bunny)}", "the Clone is blocked");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
        }
        Check.Equal(1, InstalledModTests.HooksOn(method), "hooks left");
    }

    // Other NPCs stand in for these too.
    static readonly BossGroup Calamitas = new("SupremeCalamitas", [NPCID.Bunny], [], []), Clone = new("CalamitasClone", [NPCID.Bird], [], []), Yharon = new("Yharon", [NPCID.Worm], [], []);

    /// <summary>A mod's own detour, the way the mod adds it.</summary>
    static Hook Detour(MethodInfo method, MethodInfo detour)
    {
        var type = System.Linq.Expressions.Expression.GetDelegateType([.. detour.GetParameters().Select(parameter => parameter.ParameterType), detour.ReturnType]);
        return new(method, Delegate.CreateDelegate(type, detour.IsStatic ? null : InstalledModTests.New(detour.DeclaringType.Assembly, detour.DeclaringType.FullName), detour));
    }

    /// <summary>
    /// With Infernum's own detours in place, the way it adds them. The game calls Calamity's methods, and so does this test: a
    /// hook on a detour can be there and still not be reached.
    /// </summary>
    public static void Calamity_draws_what_Infernum_hides_when_the_boss_is_blocked()
    {
        const string Edits = "InfernumMode.Core.ILEditingStuff.", Config = "InfernumMode.Core.InfernumConfig";
        var (code, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        MethodInfo Edit(string type, string name) => code.GetType(Edits + type, true).GetMethod(name, Any);
        MethodInfo Own(string type, string name) => calamity.GetType(type, true).GetMethod(name, Any);
        var (npcs, shield) = (Own(Global, "PreDraw"), Own("CalamityMod.NPCs.CalamityVanillaAIOverrideNPC", "GlobalPostDraw"));
        var skies = new[] { (Calamitas, "SCal", "SCal"), (Clone, "CalamitasClone", "CalClone"), (Yharon, "Yharon", "Yharon") }.Select(sky =>
        {
            string scene = $"CalamityMod.Systems.{sky.Item2}BackgroundScene";
            return (Boss: sky.Item1, Scene: scene, IsActive: Own(scene, "IsSceneEffectActive"), Effects: Own(scene, "SpecialVisuals"), Detour: Edit("DeleteStupidScreenShadersHook", $"Change{sky.Item3}SkyRequirements"));
        }).ToArray();
        MethodInfo[] all = [npcs, shield, .. skies.SelectMany(sky => new[] { sky.IsActive, sky.Effects })];
        IDisposable[] Infernums() =>
        [
            Detour(npcs, Edit("OverrideSystemHooks", "CalGlobalNPCPredrawDetourMethod")),
            Detour(skies[0].IsActive, Edit("FixSCalSkyHook", "SCalBackgroundScene_IsSceneEffectActive_Detour")),
            .. skies.Select(sky => Detour(sky.Effects, sky.Detour)),
            new ILHook(shield, Edit("StopCultistShieldDrawingHook", "CalGlobalNPCPostDraw_IL").CreateDelegate<ILContext.Manipulator>()),
        ];

        string visuals = null;
        using var game = new Hook(typeof(Player).GetMethod("ManageSpecialBiomeVisuals"), (Action<Player, string, bool, Vector2>)((_, name, isActive, _) => visuals = $"{name} {isActive}"));
        object global = InstalledModTests.New(calamity, Global);
        global.GetType().GetField("newAI", Any).SetValue(global, new float[4]);
        var instance = typeof(ContentInstance<>).MakeGenericType(global.GetType()).GetProperty("Instance");
        var globals = typeof(NPC).GetField("_globals", Any);
        NPC WithGlobal(int type)
        {
            var npc = InstalledModTests.Npc(type);
            npc.active = false; // else Calamity looks into its settings, which only the game loads
            var own = Array.CreateInstance(typeof(GlobalNPC), 1);
            own.SetValue(global, 0);
            globals.SetValue(npc, own);
            return npc;
        }
        // Without a screen and a player, Calamity's drawing always stops with this error. Infernum's detours just leave.
        string Drawn(MethodInfo method, object self, int type)
        {
            try
            {
                method.Invoke(self, [WithGlobal(type), null, Vector2.Zero, Color.White]);
                return "nobody";
            }
            catch (TargetInvocationException e) when (e.InnerException is NullReferenceException)
            {
                return "Calamity";
            }
        }
        string Visuals(int sky, bool isActive)
        {
            visuals = "nothing";
            skies[sky].Effects.Invoke(InstalledModTests.New(calamity, skies[sky].Scene), [new Player(), isActive]);
            return visuals;
        }
        string AllVisuals() => string.Join(", ", skies.SelectMany((_, sky) => new[] { Visuals(sky, true), Visuals(sky, false) }));
        // The bosses have no type outside the game, so the first NPC, without one, is taken for each. Without Yharon, Calamity
        // looks for a monolith, and that needs a player of the game.
        string Sky(int sky, bool isHere)
        {
            Main.npc[0].active = isHere;
            return skies[sky].IsActive.Invoke(InstalledModTests.New(calamity, skies[sky].Scene), [new Player()]).ToString();
        }
        string All() => $"head {Drawn(npcs, global, NPCID.GolemHeadFree)}, shields {Drawn(shield, null, NPCID.CultistBoss)} {Drawn(shield, null, NPCID.CultistBossClone)}, sky {Sky(0, true)} {Sky(0, false)} {Sky(1, true)} {Sky(1, false)} {Sky(2, true)}, {AllVisuals()}";

        const string Calamitys = "head Calamity, shields Calamity Calamity, sky True False True False True, "
            + "CalamityMod:SupremeCalamitas True, CalamityMod:SupremeCalamitas False, CalamityMod:CalamitasRun3 True, CalamityMod:CalamitasRun3 False, CalamityMod:Yharon True, CalamityMod:Yharon False";
        const string Hidden = "head nobody, shields nobody nobody, sky False False True False True, nothing, nothing, nothing, nothing, nothing, nothing";
        InstalledModTests.ClearNpcs();
        InstalledModTests.Write(code, InfernumsWorld, "infernumModeEnabled", true);
        instance.SetValue(null, global);
        // For Yharon, Infernum also looks into its settings. Untouched, they do not ask for less graphics.
        var settings = typeof(ContentInstance<>).MakeGenericType(code.GetType(Config, true)).GetProperty("Instance");
        settings.SetValue(null, InstalledModTests.New(code, Config));
        try
        {
            foreach (bool detoured in new[] { true, false })
            {
                var infernums = detoured ? Infernums() : [];
                var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), calamity);
                string auto = detoured ? Hidden : Calamitys, which = detoured ? "" : ", without Infernum's detours";
                try
                {
                    Check.Equal(auto, All(), "on Auto" + which);
                    Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
                    Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
                    Check.Equal(auto, All(), "another boss is blocked" + which);
                    foreach (var (sky, i) in skies.Select((sky, i) => (sky, i)))
                    {
                        adapter.SetBlocked(sky.Boss, true);
                        Check.Equal(string.Join(" ", skies.Select((_, other) => other == i || !detoured)), string.Join(" ", skies.Select((_, other) => Visuals(other, true) != "nothing")), sky.Boss.Key + " alone" + which);
                        adapter.SetBlocked(sky.Boss, false);
                    }
                    BossGroup[] groups = [Bosses.Of("Golem"), Bosses.Of("LunaticCultist"), .. skies.Select(sky => sky.Boss)];
                    foreach (var group in groups)
                        adapter.SetBlocked(group, true);
                    Check.Equal(Calamitys, All(), "blocked" + which);
                    Check.Equal("Calamity", Drawn(npcs, global, NPCID.Plantera), "another NPC" + which);
                    foreach (var group in groups)
                        adapter.SetBlocked(group, false);
                    Check.Equal(auto, All(), "given back" + which);
                }
                finally
                {
                    adapter.RestoreAll();
                    adapter.RemoveIdleHooks();
                    foreach (var one in infernums)
                        one.Dispose();
                }
            }
        }
        finally
        {
            instance.SetValue(null, null);
            settings.SetValue(null, null);
            InstalledModTests.Write(code, InfernumsWorld, "infernumModeEnabled", false);
            InstalledModTests.ClearNpcs();
        }
        foreach (var method in all)
            Check.Equal(0, InstalledModTests.HooksOn(method) + DetourManager.GetDetourInfo(method).ILHooks.Count(), "hooks left on " + method.Name);
    }

    static bool _asksForMode;

    static void NoteMode(bool on) => _asksForMode = on;

    /// <summary>Calamity draws the Destroyer and its Probes in every world, but in Revengeance with other colors.</summary>
    public static void A_blocked_Destroyer_is_drawn_as_without_Revengeance()
    {
        const string Overrides = "CalamityMod.NPCs.CalamityVanillaAIOverrideNPC", World = "CalamityMod.World.CalamityWorld";
        var code = InstalledModTests.CodeOf("CalamityMod");
        var adapter = new CalamityAdapter(code);
        var methods = new[] { "GlobalPreDraw", "GlobalPostDraw" }.Select(name => code.GetType(Overrides, true).GetMethod(name, Any)).ToArray();
        // Both first look up a part of the NPC that only the game gives it, and then ask for the mode. The rest needs a screen.
        var probes = methods.Select(method => new ILHook(method, il =>
        {
            var start = new ILCursor(il);
            start.GotoNext(MoveType.Before, code => code.OpCode == OpCodes.Callvirt);
            start.Remove();
            start.Emit(OpCodes.Pop);
            start.Emit(OpCodes.Ldnull);
            start.GotoNext(MoveType.After, code => code.MatchStloc(1));
            start.Emit(OpCodes.Ldloc_1);
            start.EmitDelegate(NoteMode);
            if (method.ReturnType == typeof(bool))
                start.Emit(OpCodes.Ldc_I4_0);
            start.Emit(OpCodes.Ret);
        })).ToArray();
        string Modes() => string.Join(" ", methods.SelectMany(method => new[] { NPCID.TheDestroyer, NPCID.Probe, NPCID.CultistBoss }.Select(type =>
        {
            method.Invoke(null, [InstalledModTests.Npc(type), null, Vector2.Zero, Color.White]);
            return _asksForMode;
        })));
        InstalledModTests.Write(code, World, "revenge", true);
        try
        {
            Check.Equal("True True True True True True", Modes(), "in Revengeance");
            Check.True(adapter.SetBlocked(Bosses.Of("Destroyer"), true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            Check.Equal("False False True False False True", Modes(), "with a blocked Destroyer");
            adapter.SetBlocked(Bosses.Eye, true);
            adapter.SetBlocked(Bosses.Of("Destroyer"), false);
            Check.Equal("True True True True True True", Modes(), "given back");
            Check.Equal(0, ((HashSet<int>)code.GetType(Overrides, true).GetProperty("GlobalChangeBlacklist", Any).GetValue(null)).Count, "nobody on the list of those whom Calamity does not draw");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            InstalledModTests.Write(code, World, "revenge", false);
            foreach (var probe in probes)
                probe.Dispose();
        }
        foreach (var method in methods)
            Check.Equal(0, DetourManager.GetDetourInfo(method).ILHooks.Count(), "edits left on " + method.Name);
    }

    sealed class Painter
    {
        public string Name = "";
        public bool Paint(string what, int times) => (Name += what + times) != null;
        public static void Clean(Painter painter) => painter.Name = "";
    }

    public static void A_copy_of_the_code_knows_nothing_of_detours_and_edits()
    {
        var (paint, clean) = (typeof(Painter).GetMethod(nameof(Painter.Paint)), typeof(Painter).GetMethod(nameof(Painter.Clean)));
        using var detour = new Hook(paint, (Func<Func<object, string, int, bool>, object, string, int, bool>)((_, _, _, _) => false));
        using var edit = new ILHook(clean, il => new ILCursor(il).Emit(OpCodes.Ret));
        var painter = new Painter();
        Check.True(!painter.Paint("a", 1), "detoured");
        Check.True(Copier.Copy<Func<object, string, int, bool>>(paint)(painter, "b", 2), "the result");
        Check.Equal("b2", painter.Name, "the copy ran");
        Painter.Clean(painter);
        Check.Equal("b2", painter.Name, "edited");
        Copier.Copy<Action<object>>(clean)(painter);
        Check.Equal("", painter.Name, "the copy of a static method ran");
    }

    abstract class Copier() : ModAdapter(AiOwner.Infernum, present: true)
    {
        public static T Copy<T>(MethodInfo method) where T : Delegate => OwnCode<T>(method);
    }

    static bool _empties;

    public static void Blocked_bosses_come_by_themselves_only_where_they_do_without_Infernum()
    {
        const int Scourge = 2, Other = 3, Signus = 4, Weaver = 5;
        var code = InstalledModTests.CodeOf("InfernumMode");
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"));
        object npcs = InstalledModTests.New(code, "InfernumMode.Core.GlobalInstances.GlobalNPCOverrides");
        var edit = npcs.GetType().GetMethod("EditSpawnPool", Any);
        string Pool(params (int Type, float Chance)[] more)
        {
            var pool = new SortedDictionary<int, float> { [0] = 1, [Other] = 0.5f };
            foreach (var (type, chance) in more)
                pool[type] = chance;
            edit.Invoke(npcs, [pool, new NPCSpawnInfo()]);
            return string.Join(" ", pool.Select(entry => FormattableString.Invariant($"{entry.Key}:{entry.Value}")));
        }
        // Infernum's method knows its types only in the game. In its place, the things that it does.
        using var onlyThis = new ILHook(edit, il =>
        {
            var start = new ILCursor(il);
            start.Emit(OpCodes.Ldarg_1);
            start.EmitDelegate((IDictionary<int, float> pool) =>
            {
                pool.Remove(Scourge);
                if (_empties)
                    pool.Clear();
                (pool[Signus], pool[Weaver], pool[9]) = (0.2f, 0.3f, 0.1f);
            });
            start.Emit(OpCodes.Ret);
        });
        const string Infernums = "0:1 3:0.5 4:0.2 5:0.3 9:0.1";
        BossGroup scourge = new("AquaticScourge", [Scourge], [], []), signus = new("Signus", [Signus], [], []), weaver = new("StormWeaver", [Weaver], [], []);
        try
        {
            Check.Equal(Infernums, Pool((Scourge, 0.01f)), "with Infernum");
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            Check.Equal(Infernums, Pool((Scourge, 0.01f)), "another boss is blocked");
            adapter.SetBlocked(scourge, true);
            Check.Equal("0:1 2:0.01 3:0.5 4:0.2 5:0.3 9:0.1", Pool((Scourge, 0.01f)), "the Aquatic Scourge");
            Check.Equal(Infernums, Pool(), "where it does not live");
            adapter.SetBlocked(signus, true);
            Check.Equal("0:1 3:0.5 5:0.3 9:0.1", Pool(), "Signus too");
            adapter.SetBlocked(weaver, true);
            Check.Equal("0:1 2:0.01 3:0.5 9:0.1", Pool((Scourge, 0.01f)), "all three");
            Check.Equal("0:1 3:0.5 4:0.7 9:0.1", Pool((Signus, 0.7f)), "when a third mod has Signus come");
            _empties = true;
            Check.Equal("9:0.1", Pool((Scourge, 0.01f), (Signus, 0.7f)), "where Infernum wants nothing else");
        }
        finally
        {
            _empties = false;
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
        }
        Check.Equal(Infernums, Pool((Scourge, 0.01f)), "given back");
        Check.Equal(0, InstalledModTests.HooksOn(edit), "hooks left");
    }

    const string Global = "CalamityMod.NPCs.CalamityGlobalNPC";

    // Other NPCs stand in for the three, whose types only exist in the game.
    static readonly BossGroup Void = new("CeaselessVoid", [NPCID.Bunny], [], []), Signus = new("Signus", [NPCID.Bird], [], []), Weaver = new("StormWeaver", [NPCID.Worm], [], []),
        Empress = new("EmpressOfLight", [NPCID.HallowBoss], [], []), Deus = new("AstrumDeus", [NPCID.Penguin], [], []), Hive = new("HiveMind", [NPCID.Squirrel], [], []);

    public static void Infernum_neither_spawns_nor_shows_a_blocked_boss()
    {
        const string Systems = "InfernumMode.Core.GlobalInstances.Systems.", Fights = "InfernumMode.Content.BehaviorOverrides.BossAIs.", Drawer = "InfernumMode.Common.Graphics.Drawers.NPCDrawers.StormWeaverDrawSystem";
        var (code, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), calamity);
        Player player = new();
        (BossGroup Boss, MethodInfo Method, object[] Arguments, object Result)[] methods =
        [
            .. new (BossGroup, string, string, object[], object)[]
            {
                (Void, Systems + "CeaselessVoidArchivesSpawnSystem", "PreUpdateWorld", [], null),
                (Signus, Systems + "SignusGardenSpawnSystem", "PreUpdateWorld", [], null),
                (Void, Fights + "CeaselessVoid.CeaselessVoidMusicSceneInfernum", "IsSceneEffectActive", [player], false),
                (Signus, Fights + "Signus.SignusMusicSceneInfernum", "IsSceneEffectActive", [player], false),
                (Weaver, Fights + "StormWeaver.StormWeaverSceneInfernum", "IsSceneEffectActive", [player], false),
                (Weaver, Drawer, "DrawToMainTarget", [null], null),
                (Weaver, Drawer, "DrawMainTargetContents", [null], null),
                (Empress, "InfernumMode.Content.Skies.EmpressOfLightSkyScene", "IsSceneEffectActive", [player], false),
                (Deus, "InfernumMode.Content.Skies.DeusSkyScene", "IsSceneEffectActive", [player], false),
                (Hive, "InfernumMode.Content.Skies.HiveMindSkyScene", "IsSceneEffectActive", [player], false),
                (Void, "InfernumMode.Core.GlobalInstances.InfernumGlobalBuff", "Update", [1, player, 0], null),
            }.Select(entry => (entry.Item1, code.GetType(entry.Item2, true).GetMethod(entry.Item3, Any), entry.Item4, entry.Item5)),
        ];
        var view = code.GetType("InfernumMode.Common.Graphics.ScreenEffects.CeaselessDimensionDrawSystem", true).GetMethod("PostUpdateEverything", Any);
        MethodInfo[] all = [.. methods.Select(method => method.Method), view];
        string Place() => InstalledModTests.Read(calamity, Global, "voidBoss").ToString();
        string View() => Reach(view, InstalledModTests.New(code, view.DeclaringType.FullName), [], out _) + ", then " + Place();
        void Expect(string when, params BossGroup[] blocked)
        {
            _reachedBy = () => "reached";
            foreach (var (boss, method, arguments, expected) in methods)
            {
                string by = Reach(method, InstalledModTests.New(code, method.DeclaringType.FullName), [.. arguments], out object result);
                bool isBlocked = blocked.Contains(boss);
                Check.Equal(isBlocked ? null : "reached", by, $"{method.DeclaringType.Name}.{method.Name} {when}");
                if (isBlocked)
                    Check.Equal(expected, result, $"{method.DeclaringType.Name}.{method.Name} returns {when}");
            }
            _reachedBy = Place;
            Check.Equal(blocked.Contains(Void) ? "-1, then 5" : "5, then 5", View(), "the view of the Ceaseless Void " + when);
        }

        var watches = all.Select(Watch).ToArray();
        InstalledModTests.ClearNpcs();
        (Main.npc[5].type, Main.npc[5].active) = (NPCID.Bunny, true);
        InstalledModTests.Write(calamity, Global, "voidBoss", 5);
        try
        {
            foreach (var method in all)
                Check.Equal(0, InstalledModTests.HooksOn(method), "no hook as long as nothing is chosen: " + method.Name);
            Expect("without us");
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            foreach (var method in all)
                InstalledModTests.CheckHook(method);
            Expect("when another boss is blocked");
            foreach (var boss in new[] { Void, Signus, Weaver, Empress, Deus, Hive })
            {
                adapter.SetBlocked(boss, true);
                Expect($"when {boss.Key} is blocked", boss);
                adapter.SetBlocked(boss, false);
            }
            Expect("after they were given back");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var watch in watches)
                watch.Dispose();
            InstalledModTests.Write(calamity, Global, "voidBoss", -1);
            InstalledModTests.ClearNpcs();
        }
        foreach (var method in all)
            Check.Equal(0, InstalledModTests.HooksOn(method), "hooks left on " + method.Name);
    }

    static readonly List<string> Calls = [];

    /// <summary>In place of the method: it takes a note and returns this.</summary>
    internal static ILHook Instead(MethodInfo method, string note, bool? result) => new(method, il =>
    {
        var start = new ILCursor(il);
        start.EmitDelegate(() => Calls.Add(note));
        start.Emit(result switch { true => OpCodes.Ldc_I4_1, false => OpCodes.Ldc_I4_0, null => OpCodes.Ldnull });
        start.Emit(OpCodes.Ret);
    });

    public static void The_Rune_of_Kos_calls_a_blocked_Sentinel_as_without_Infernum()
    {
        const string Edits = "InfernumMode.Core.ILEditingStuff.";
        var (code, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), calamity);
        MethodInfo Edit(string name) => code.GetType(Edits + name + "+<>c", true).GetMethods(Any).Single(method => method.ReturnType == typeof(bool) && method.GetParameters().Length == 1);
        var (canUse, use) = (Edit("ChangeRuneOfKosCanUseHook"), Edit("ChangeRuneOfKosUseItemHook"));
        var spawn = calamity.GetType("CalamityMod.CalamityUtils", true).GetMethod("SpawnBossBetter", Any);
        Player dungeon = new() { ZoneDungeon = true, position = new Vector2(100, 200) }, underworld = new() { ZoneUnderworldHeight = true }, sky = new() { ZoneSkyHeight = true };
        // Infernum asks for the dungeon first.
        Player both = new() { ZoneDungeon = true, ZoneSkyHeight = true };
        bool Ask(MethodInfo method, Player player) => (bool)method.Invoke(InstalledModTests.New(code, method.DeclaringType.FullName), [player]);
        string CanUse() => string.Join(" ", new[] { dungeon, underworld, sky, both }.Select(player => Ask(canUse, player) ? "yes" : "no"));
        string Use(Player player)
        {
            Calls.Clear();
            bool result = Ask(use, player);
            return $"{string.Join(" ", Calls)} {result}";
        }

        // With its mode on, Infernum always lets the rune be used in these places, and says true when it has woken or done nothing.
        using var mayAlways = Instead(canUse, "asked", true);
        using var infernums = Instead(use, "Infernum", true);
        using var spawns = new ILHook(spawn, il =>
        {
            var start = new ILCursor(il);
            start.Emit(OpCodes.Ldarg_0);
            start.Emit(OpCodes.Ldarg_1);
            start.Emit(OpCodes.Ldarg_2);
            start.Emit(OpCodes.Ldarg_3);
            start.Emit(OpCodes.Ldarg_S, (byte)6);
            start.EmitDelegate((Vector2 place, int type, object context, float first, float last) => Calls.Add($"{type} at {place.X} {place.Y}, {context.GetType().Name}, {first} {last}"));
            start.Emit(OpCodes.Ldnull);
            start.Emit(OpCodes.Ret);
        });
        InstalledModTests.ClearNpcs();
        try
        {
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("yes yes yes yes | Infernum True", $"{CanUse()} | {Use(dungeon)}", "another boss is blocked");

            adapter.SetBlocked(Void, true);
            Check.Equal("yes yes yes yes", CanUse(), "a blocked Void, and nobody is there");
            Check.Equal($"{NPCID.Bunny} at {dungeon.Center.X} {dungeon.Center.Y}, ExactPositionBossSpawnContext, 1 1 False", Use(dungeon), "it is called in the dungeon");
            Check.Equal("Infernum True Infernum True", $"{Use(underworld)} {Use(sky)}", "elsewhere Infernum's rune does the same as always");
            (Main.npc[0].type, Main.npc[0].active) = (NPCID.Bunny, true);
            Check.Equal("no yes yes no", CanUse(), "the blocked Void fights");
            Main.npc[0].type = NPCID.Bird;
            Check.Equal("yes yes yes yes", CanUse(), "Infernum's Signus is there and may only be waiting");
            adapter.SetBlocked(Signus, true);
            Check.Equal("no no yes no", CanUse(), "Signus is blocked too");
            adapter.SetBlocked(Weaver, true);
            Check.Equal("no no no no", CanUse(), "all three are blocked");
            Main.npc[0].active = false;
            Check.Equal("yes yes yes yes", CanUse(), "it is gone");
            Check.Equal("Infernum True Infernum True", $"{Use(underworld)} {Use(sky)}", "Infernum calls the other two in the same way");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            InstalledModTests.ClearNpcs();
        }
        Check.Equal("Infernum True", Use(dungeon), "given back");
        foreach (var method in new[] { canUse, use })
            Check.Equal(0, InstalledModTests.HooksOn(method), "hooks left on " + method.Name);
    }

    const string InfernumsWorld = "InfernumMode.Core.GlobalInstances.Systems.WorldSaveSystem";

    /// <summary>Calamity's real method, with Infernum's own edit and detour in place and without them.</summary>
    public static void The_sea_poisons_as_without_Infernum_around_a_blocked_Aquatic_Scourge()
    {
        const string Edits = "InfernumMode.Core.ILEditingStuff.";
        const int Scourge = NPCID.Bunny;
        var (code, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        var ofPlayer = calamity.GetType("CalamityMod.CalPlayer.CalamityPlayer", true);
        var update = ofPlayer.GetMethod("UpdateBadLifeRegen", Any);
        var (level, effigy) = (ofPlayer.GetField("SulphWaterPoisoningLevel", Any), ofPlayer.GetField("decayEffigy", Any));
        MethodInfo Edit(string type, string name) => code.GetType(Edits + type, true).GetMethod(name, Any);

        PropertyInfo InstanceOf(Type type) => typeof(ContentInstance<>).MakeGenericType(type).GetProperty("Instance");
        object Biome(string name, int number)
        {
            object biome = InstalledModTests.New(calamity, calamity.GetTypes().Single(type => type.Name == name).FullName);
            typeof(ModSceneEffect).GetProperty("Type").SetValue(biome, number);
            return biome;
        }
        object[] biomes = [Biome("SulphurousSeaBiome", 0), Biome("AbyssLayer1Biome", 1)];

        // By how much the poison changes in one update, in parts of 7200, and whether the Effigy of Decay is taken away.
        // After the poison, the method always stops: it wants a part of the player that only the game adds.
        string Change(bool inSea = false, bool inAbyss = false, bool hasEffigy = false)
        {
            var player = new Player();
            object self = InstalledModTests.New(calamity, ofPlayer.FullName);
            typeof(ModType<Player, ModPlayer>).GetProperty("Entity").SetValue(self, player);
            typeof(Player).GetField("modPlayers", Any).SetValue(player, new[] { (ModPlayer)self });
            typeof(Player).GetField("modBiomeFlags", Any).SetValue(player, new System.Collections.BitArray(new[] { inSea, inAbyss }));
            InstanceOf(ofPlayer).SetValue(null, self);
            level.SetValue(self, 0.5f);
            effigy.SetValue(self, hasEffigy);
            var before = Main.player[Main.myPlayer];
            Main.player[Main.myPlayer] = player;
            try
            {
                update.Invoke(self, []);
            }
            catch (TargetInvocationException e) when (e.InnerException is NullReferenceException or KeyNotFoundException or IndexOutOfRangeException)
            {
            }
            finally
            {
                Main.player[Main.myPlayer] = before;
            }
            return MathF.Round(((float)level.GetValue(self) - 0.5f) * 7200) + (hasEffigy && !(bool)effigy.GetValue(self) ? " lost" : "");
        }
        string All() => $"land {Change()}, sea {Change(inSea: true)}, effigy {Change(inSea: true, hasEffigy: true)}, abyss {Change(inAbyss: true)}";

        // In the sea, Infernum asks its own scourge how fast the poison is, and without the game there is none to answer.
        const string Infernums = "land -120, sea 0, effigy 0 lost, abyss -120";
        // Infernum's detour keeps the poison out of the first layer of the Abyss in every world, also without its mode.
        const string WithoutMode = "land -48, sea 10, effigy -48, abyss -48", Calamitys = "land -48, sea 10, effigy -48, abyss 3";
        BossGroup scourge = new("AquaticScourge", [Scourge], [], []);

        using var isUnderWater = new Hook(typeof(Collision).GetMethod("DrownCollision"), (Func<Vector2, int, int, float, bool, bool>)((_, _, _, _, _) => true));
        for (int i = 0; i < Main.projectile.Length; i++)
            Main.projectile[i] ??= new Projectile();
        InstalledModTests.ClearNpcs();
        // Infernum's scourge has no type outside the game, so the first NPC, without one, is taken for it. The second one is ours.
        Main.npc[0].active = true;
        (Main.npc[1].type, Main.npc[1].active) = (Scourge, true);
        InstalledModTests.Write(code, InfernumsWorld, "infernumModeEnabled", true);
        foreach (object biome in biomes)
            InstanceOf(biome.GetType()).SetValue(null, biome);
        try
        {
            foreach (bool edited in new[] { true, false })
            {
                IDisposable[] infernums = !edited ? [] :
                [
                    new ILHook(update, Edit("AdjustASWaterPoisonTimersHook", "AdjustASWaterPoisonTimers_IL").CreateDelegate<ILContext.Manipulator>()),
                    Detour(update, Edit("DisableAbyssLayer1PoisonHook", "UpdateBadLifeRegen_Detour")),
                ];
                var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), calamity);
                string auto = edited ? Infernums : Calamitys, which = edited ? "" : ", without Infernum's edits";
                try
                {
                    Check.Equal(auto, All(), "on Auto" + which);
                    Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
                    Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
                    Check.Equal(auto, All(), "another boss is blocked" + which);
                    adapter.SetBlocked(scourge, true);
                    Check.Equal(edited ? WithoutMode : Calamitys, All(), "blocked" + which);
                    Main.npc[1].active = false;
                    Check.Equal(auto, All(), "the blocked one is not here" + which);
                    Main.npc[1].active = true;
                    adapter.SetBlocked(scourge, false);
                    Check.Equal(auto, All(), "given back" + which);
                }
                finally
                {
                    adapter.RestoreAll();
                    adapter.RemoveIdleHooks();
                    foreach (var one in infernums)
                        one.Dispose();
                }
            }
        }
        finally
        {
            InstanceOf(ofPlayer).SetValue(null, null);
            foreach (object biome in biomes)
                InstanceOf(biome.GetType()).SetValue(null, null);
            InstalledModTests.Write(code, InfernumsWorld, "infernumModeEnabled", false);
            InstalledModTests.ClearNpcs();
        }
        Check.Equal(0, InstalledModTests.HooksOn(update) + DetourManager.GetDetourInfo(update).ILHooks.Count(), "hooks left");
    }

    // Another NPC stands in for the Commander, whose type only exists in the game.
    static readonly BossGroup Guardians = new("ProfanedGuardians", [NPCID.Bunny], [], []);

    public static void Players_may_teleport_in_a_fight_against_blocked_Guardians()
    {
        const int Devourer = 1;
        var (code, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), calamity);
        object items = InstalledModTests.New(code, "InfernumMode.Core.GlobalInstances.GlobalItems.UseRestrictionGlobalItem");
        var (canUse, inventory) = (items.GetType().GetMethod("CanUseItem", Any), items.GetType().GetMethod("UpdateInventory", Any));
        _reachedBy = () => "Infernum";
        Player player = new();
        string Asked(int type) => Reach(canUse, items, [new Item { type = type }, player], out object result) ?? result.ToString();
        string All() => $"{Asked(ItemID.RodofDiscord)} {Asked(ItemID.MagicMirror)} {Reach(inventory, items, [new Item(), player], out _) ?? "free"}";

        const string Infernums = "Infernum Infernum Infernum", Free = "True Infernum free";
        var watches = new[] { canUse, inventory }.Select(Watch).ToArray();
        InstalledModTests.ClearNpcs();
        (Main.npc[0].type, Main.npc[0].active) = (NPCID.Bunny, true);
        try
        {
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            foreach (var method in new[] { canUse, inventory })
                InstalledModTests.CheckHook(method);
            Check.Equal(Infernums, All(), "another boss is blocked");
            adapter.SetBlocked(Guardians, true);
            Check.Equal(Free, All(), "blocked Guardians");
            Main.npc[Devourer].active = true;
            InstalledModTests.Write(calamity, Global, "DoGHead", Devourer);
            Check.Equal(Infernums, All(), "the Devourer of Gods is there too");
            Main.npc[Devourer].active = false;
            Check.Equal(Free, All(), "it has just gone");
            InstalledModTests.Write(calamity, Global, "DoGHead", -1);
            Main.npc[0].active = false;
            Check.Equal(Infernums, All(), "after the fight");
            Main.npc[0].active = true;
            adapter.SetBlocked(Guardians, false);
            Check.Equal(Infernums, All(), "given back");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var watch in watches)
                watch.Dispose();
            InstalledModTests.Write(calamity, Global, "DoGHead", -1);
            InstalledModTests.ClearNpcs();
        }
        foreach (var method in new[] { canUse, inventory })
            Check.Equal(0, InstalledModTests.HooksOn(method), "hooks left on " + method.Name);
    }

    /// <summary>Calamity's real item, with Infernum's own edits in place and without them.</summary>
    public static void The_Profaned_Shard_calls_blocked_Guardians_as_without_Infernum()
    {
        const string Edits = "InfernumMode.Core.ILEditingStuff.", Shard = "CalamityMod.Items.SummonItems.ProfanedShard";
        var (code, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        var (canUse, use) = (calamity.GetType(Shard, true).GetMethod("CanUseItem", Any), calamity.GetType(Shard, true).GetMethod("UseItem", Any));
        MethodInfo Lambda(string name, Type returns) => code.GetType(Edits + name + "+<>c", true).GetMethods(Any)
            .Single(method => method.ReturnType == returns && method.GetParameters() is [var only] && only.ParameterType == typeof(Player));
        ILContext.Manipulator Edit(string name, string edit) => code.GetType(Edits + name, true).GetMethod(edit, Any).CreateDelegate<ILContext.Manipulator>();
        Player nowhere = new(), hallow = new() { ZoneHallow = true }, underworld = new() { ZoneUnderworldHeight = true };
        string Ask(MethodInfo method, Player player)
        {
            Calls.Clear();
            object result = method.Invoke(InstalledModTests.New(calamity, Shard), [player]);
            return string.Join(" ", Calls.Append(result.ToString()));
        }
        string All() => $"{string.Join(", ", new[] { nowhere, hallow, underworld }.Select(player => Ask(canUse, player)))}; {Ask(use, hallow)}";

        // What Infernum's two edits do needs a world with its garden. Here they only say that they were reached.
        using var asks = Instead(Lambda("ChangeProfanedShardCanUseHook", typeof(bool)), "Infernum", false);
        using var ritual = new ILHook(Lambda("ChangeProfanedShardUseHook", typeof(void)), il =>
        {
            var start = new ILCursor(il);
            start.EmitDelegate(() => Calls.Add("ritual"));
            start.Emit(OpCodes.Ret);
        });
        using var spawns = new Hook(typeof(NPC).GetMethod("SpawnOnPlayer"), (Action<int, int>)((_, _) => Calls.Add("spawn")));
        const string Infernums = "Infernum False, Infernum False, Infernum False; ritual True", Calamitys = "False, True, True; spawn True";
        InstalledModTests.ClearNpcs();
        try
        {
            foreach (bool edited in new[] { true, false })
            {
                IDisposable[] infernums = !edited ? [] :
                [
                    new ILHook(canUse, Edit("ChangeProfanedShardCanUseHook", "ChangeProfanedShardCanUse_IL")),
                    new ILHook(use, Edit("ChangeProfanedShardUseHook", "ChangeProfanedShardUse_IL")),
                ];
                var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), calamity);
                string auto = edited ? Infernums : Calamitys, which = edited ? "" : ", without Infernum's edits";
                try
                {
                    Check.Equal(auto, All(), "on Auto" + which);
                    Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
                    Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
                    Check.Equal(auto, All(), "another boss is blocked" + which);
                    adapter.SetBlocked(Guardians, true);
                    Check.Equal(Calamitys, All(), "blocked" + which);
                    // The Commander has no type outside the game, so an NPC without one is taken for it.
                    Main.npc[0].active = true;
                    Check.Equal("False", Ask(canUse, hallow), "they are already here" + which);
                    Main.npc[0].active = false;
                    adapter.SetBlocked(Guardians, false);
                    Check.Equal(auto, All(), "given back" + which);
                }
                finally
                {
                    adapter.RestoreAll();
                    adapter.RemoveIdleHooks();
                    foreach (var one in infernums)
                        one.Dispose();
                }
            }
        }
        finally
        {
            InstalledModTests.ClearNpcs();
        }
        foreach (var method in new[] { canUse, use })
            Check.Equal(0, InstalledModTests.HooksOn(method) + DetourManager.GetDetourInfo(method).ILHooks.Count(), "hooks left on " + method.Name);
    }

    public static void Who_waits_may_leave_only_with_Infernums_mode_and_outside_the_Boss_Rush()
    {
        const string Rush = "CalamityMod.Events.BossRushEvent";
        var (code, calamity) = (InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("CalamityMod"));
        InstalledModTests.FillInfernum(code);
        var adapter = new InfernumAdapter(code, InstalledModTests.CodeOf("Luminance"), calamity);
        string Places() => $"{InstalledModTests.Read(calamity, Global, "voidBoss")} {InstalledModTests.Read(calamity, Global, "signus")}";
        try
        {
            Check.True(!adapter.LetsWaitingLeave, "mode off");
            InstalledModTests.Write(code, InfernumsWorld, "infernumModeEnabled", true);
            Check.True(adapter.LetsWaitingLeave, "mode on");
            InstalledModTests.Write(calamity, Rush, "BossRushActive", true);
            Check.True(!adapter.LetsWaitingLeave, "Boss Rush");
            InstalledModTests.Write(calamity, Rush, "BossRushActive", false);

            InstalledModTests.Write(calamity, Global, "voidBoss", 5);
            InstalledModTests.Write(calamity, Global, "signus", 6);
            adapter.HasLeft(new NPC { whoAmI = 7 });
            Check.Equal("5 6", Places(), "somebody else has left");
            adapter.HasLeft(new NPC { whoAmI = 5 });
            Check.Equal("-1 6", Places(), "the Void has left");
            adapter.HasLeft(new NPC { whoAmI = 6 });
            Check.Equal("-1 -1", Places(), "Signus has left");
        }
        finally
        {
            InstalledModTests.Write(code, InfernumsWorld, "infernumModeEnabled", false);
            InstalledModTests.Write(calamity, Rush, "BossRushActive", false);
            InstalledModTests.Write(calamity, Global, "voidBoss", -1);
            InstalledModTests.Write(calamity, Global, "signus", -1);
        }
        foreach (var other in new ModAdapter[] { new CalamityAdapter(calamity), new OverhaulAdapter(InstalledModTests.CodeOf("CalamityOverhaul")) })
            Check.True(!other.LetsWaitingLeave, other.Owner + " has nobody wait");
    }

    public static void Helpers_of_a_blocked_boss_have_no_moves_of_Brutal_World()
    {
        var code = InstalledModTests.CodeOf("CalamityOverhaul");
        var adapter = new OverhaulAdapter(code);
        _reachedBy = () => "bound";
        (string Class, string Boss, int Type)[] cases =
        [
            ("SlimeKin.SlimeKinNPC", "KingSlime", NPCID.BlueSlime),
            ("JungleHell.JungleHellNPC", "QueenBee", NPCID.HornetHoney),
            ("JungleHell.JungleHellNPC", "WallOfFlesh", NPCID.FireImp),
            ("EvilBiome.EvilBiomeMobsNPC", "HiveMind", NPCID.Corruptor),
            ("EvilBiome.EvilBiomeMobsNPC", "Perforators", NPCID.Crimera),
            ("DungeonDeep.DungeonDeepNPC", "Skeletron", NPCID.DarkCaster),
        ];
        Check.True(OverhaulMembers.Mobs.All(mobs => cases.Any(test => test.Class == mobs.Class)), "every group is tried");
        foreach (var (name, boss, type) in cases)
        {
            object mobs = InstalledModTests.New(code, "CalamityOverhaul.Content.GameModes.BrutalMobs." + name);
            var bind = mobs.GetType().GetMethod("SetDefaults", Any);
            string Bound(int npc) => Reach(bind, mobs, [InstalledModTests.Npc(npc)], out _) ?? "left out";
            using var watch = Watch(bind);
            try
            {
                Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
                Check.Equal("bound", Bound(type), $"{boss}: without a fight");
                var fight = Fight(boss);
                adapter.SetBlocked(fight, true);
                Check.Equal("left out", Bound(type), $"{boss}: in the fight");
                Check.True(adapter.SetBlocked(fight, true, isReplaced: true), "replaced: " + adapter.Problem);
                Check.Equal("left out", Bound(type), $"{boss}: in the fight with the AI of an add-on");
                Check.Equal("bound", Bound(NPCID.IceSlime), $"{boss}: another enemy");
            }
            finally
            {
                adapter.RestoreAll();
                adapter.RemoveIdleHooks();
            }
            Check.Equal("bound", Bound(type), $"{boss}: given back");
        }
        foreach (var (name, _) in OverhaulMembers.Mobs)
            Check.Equal(0, InstalledModTests.HooksOn(code.GetType("CalamityOverhaul.Content.GameModes.BrutalMobs." + name, true).GetMethod("SetDefaults", Any)), "hooks left on " + name);
    }

    /// <summary>An installed mod in which one class, or one method of it, is gone.</summary>
    sealed class Without(Assembly code, string type, string method = null) : Assembly
    {
        sealed class Cut(Type type, string method) : TypeDelegator(type)
        {
            protected override MethodInfo GetMethodImpl(string name, BindingFlags flags, Binder binder, CallingConventions conventions, Type[] types, ParameterModifier[] modifiers) =>
                name == method ? null : base.GetMethodImpl(name, flags, binder, conventions, types, modifiers);
        }

        public override Type GetType(string name) => name != type ? code.GetType(name) : method == null ? null : new Cut(code.GetType(name, true), method);

        public override Type[] GetTypes() => code.GetTypes();

        public override AssemblyName GetName() => code.GetName();
    }

    public static void What_is_gone_from_a_mod_stops_only_whom_it_concerns()
    {
        const string Npcs = "CalamityMod.NPCs.CalamityGlobalNPC", Edits = "InfernumMode.Core.ILEditingStuff.", Systems = "InfernumMode.Core.GlobalInstances.Systems.", Mobs = "CalamityOverhaul.Content.GameModes.BrutalMobs.";
        var (calamity, infernum, overhaul) = (InstalledModTests.CodeOf("CalamityMod"), InstalledModTests.CodeOf("InfernumMode"), InstalledModTests.CodeOf("CalamityOverhaul"));
        InstalledModTests.FillInfernum(infernum);
        static string Stopped(ModAdapter adapter)
        {
            Check.Equal(null, adapter.Problem, "the mod as a whole");
            return $"{string.Join(" ", adapter.Facts.ProblemWith?.Keys.Order() ?? Enumerable.Empty<string>())}, {adapter.TakeNotes().Length} notes";
        }
        string OfCalamity(string type, string method = null) => Stopped(new CalamityAdapter(new Without(calamity, type, method)));
        ModAdapter Infernum(string type, string method = null) => new InfernumAdapter(new Without(infernum, type, method), InstalledModTests.CodeOf("Luminance"), calamity);
        string OfInfernum(string type, string method = null) => Stopped(Infernum(type, method));
        string InfernumWithout(string typeOfCalamity, string method = null) => Stopped(new InfernumAdapter(infernum, InstalledModTests.CodeOf("Luminance"), new Without(calamity, typeOfCalamity, method)));
        string OfOverhaul(string type) => Stopped(new OverhaulAdapter(new Without(overhaul, type)));

        Check.Equal(", 0 notes", OfCalamity("nothing"), "nothing");
        Check.Equal("Destroyer EaterOfWorlds, 0 notes", OfCalamity(Npcs, "ModifyIncomingHit"), "less damage to worms");
        Check.Equal("Golem, 0 notes", OfCalamity(Npcs, "SetDefaults"), "the floating Golem");
        Check.Equal(", 1 notes", OfCalamity(Npcs, "OnHitPlayer"), "debuffs by touch");
        Check.Equal("LunaticCultist, 1 notes", OfCalamity("CalamityMod.CalPlayer.CalamityPlayer"), "hits by projectiles");
        foreach (string draws in new[] { "GlobalPreDraw", "GlobalPostDraw" })
            Check.Equal(", 1 notes", OfCalamity("CalamityMod.NPCs.CalamityVanillaAIOverrideNPC", draws), draws);
        Check.Equal("Golem, 0 notes", InfernumWithout(Npcs, "PreDraw"), "Golem's free head");
        Check.Equal(", 1 notes", InfernumWithout("CalamityMod.NPCs.CalamityVanillaAIOverrideNPC"), "the Cultist's shield");
        foreach (string sky in new[] { "SCal", "CalamitasClone", "Yharon" })
            Check.Equal(", 1 notes", InfernumWithout($"CalamityMod.Systems.{sky}BackgroundScene"), "Calamity's sky of " + sky);
        foreach (string sky in new[] { "SCal", "Yharon" })
            Check.Equal(", 1 notes", OfInfernum($"InfernumMode.Content.Skies.{sky}SkyScene"), "Infernum's sky of " + sky);
        Check.Equal(", 1 notes", OfInfernum("InfernumMode.Core.GlobalInstances.Players.InfernumPlayer"), "the Wyrm's debuff");
        Check.Equal("CeaselessVoid, 0 notes", OfInfernum(Systems + "CeaselessVoidArchivesSpawnSystem"), "the Void in the archives");
        Check.Equal("Signus, 0 notes", OfInfernum(Systems + "SignusGardenSpawnSystem"), "Signus in the garden");
        Check.Equal("Signus StormWeaver, 1 notes", OfInfernum("InfernumMode.Core.GlobalInstances.GlobalNPCOverrides", "EditSpawnPool"), "who spawns in the world");
        Check.Equal("CeaselessVoid, 0 notes", InfernumWithout("CalamityMod.Items.SummonItems.MarkofProvidence"), "the sound of the rune");
        Check.Equal("CeaselessVoid, 0 notes", InfernumWithout("CalamityMod.DataStructures.ExactPositionBossSpawnContext"), "calling the Void");
        Check.Equal(", 1 notes", InfernumWithout("CalamityMod.Events.BossRushEvent"), "the Boss Rush");
        Check.Equal("Golem, 1 notes", InfernumWithout(Npcs), "Calamity's places");
        Check.Equal(", 1 notes", InfernumWithout("CalamityMod.CalPlayer.CalamityPlayer"), "the poison of the sea");
        Check.Equal(", 1 notes", InfernumWithout("CalamityMod.Items.SummonItems.ProfanedShard", "UseItem"), "the Profaned Shard");
        Check.Equal("Providence, 1 notes", OfInfernum("InfernumMode.Core.GlobalInstances.GlobalItems.UseRestrictionGlobalItem"), "teleporting and the Profaned Core");
        Check.Equal("Providence, 0 notes", OfInfernum("InfernumMode.Common.Graphics.Drawers.NPCDrawers.ProvidenceDrawSystem"), "Infernum's Providence over the real one");
        foreach (string projectiles in new[] { "CanHitPlayer", "OnTileCollide" })
            Check.Equal("MoonLord, 0 notes", OfInfernum("InfernumMode.Core.GlobalInstances.GlobalProjectileOverrides", projectiles), "projectiles of the Moon Lord: " + projectiles);
        Check.Equal("ExoMechs, 0 notes", OfInfernum(Systems + "CustomExoMechSelectionSystem"), "the choice of the Exo Mechs");
        Check.Equal("ExoMechs, 0 notes", OfInfernum("InfernumMode.Content.Achievements.InfernumAchievements.ExoPathAchievement"), "the death of the last mech");
        Check.Equal(", 1 notes", Stopped(new InfernumAdapter(infernum, InstalledModTests.CodeOf("Luminance"), calamity, new Without(overhaul, "CalamityOverhaul.Content.Scenarios.Draedon.ExoMechdusaSums.ExoMechdusaSum"))), "Overhaul's Draedon");
        Check.Equal(", 1 notes", OfOverhaul("CalamityOverhaul.Content.NPCs.BrutalNPCs.BrutalMoonLord.Rendering.MLordEclipse"), "Overhaul's darkness");
        foreach (string looks in new[] { "Common.Graphics.Drawers.NPCDrawers.StormWeaverDrawSystem", "Common.Graphics.ScreenEffects.CeaselessDimensionDrawSystem", "Core.GlobalInstances.InfernumGlobalBuff",
            "Content.BehaviorOverrides.BossAIs.Signus.SignusMusicSceneInfernum", "Content.BehaviorOverrides.BossAIs.Providence.ProvidenceBehaviorOverride",
            "Content.Skies.DoGSkyScene", "Content.Skies.MLSky", "Core.ILEditingStuff.DeleteStupidScreenShadersHook", "Content.Skies.ProfanedGuardiansSky", "Content.BossIntroScreens.InfernumScreens.TwinsIntroScreen", "Content.BossBars.BossBarManager",
            "Core.ILEditingStuff.ManipulateSunPositionHook", "Core.ILEditingStuff.ReplaceGoresHook", "Core.GlobalInstances.Systems.ScreenOverlaysSystem+<>c", "Core.GlobalInstances.GlobalItems.TooltipChangeGlobalItem" })
            Check.Equal(", 1 notes", OfInfernum("InfernumMode." + looks), looks);
        foreach (string rune in new[] { "ChangeRuneOfKosCanUseHook+<>c", "ChangeRuneOfKosUseItemHook+<>c" })
        {
            Check.Equal("CeaselessVoid Signus StormWeaver, 0 notes", OfInfernum(Edits + rune), "the Rune of Kos");
            // Which choices that stops, with all modes on.
            var on = new ModFacts(Present: true, Problem: null, ModeActive: true);
            var world = new WorldFacts(false, on, on with { ProblemWith = Infernum(Edits + rune).Facts.ProblemWith }, on);
            var stopped = Bosses.Single.SelectMany(group => group.Offered.Where(choice => ChoicePolicy.Decide(Bosses.Resolved(group.Key), choice, world).Reason != ChoiceReason.None).Select(choice => $"{group.Key} {choice}"));
            Check.Equal("CeaselessVoid Calamity, StormWeaver Calamity, Signus Calamity", string.Join(", ", stopped), "choices without the Rune of Kos");
        }
        Check.Equal("KingSlime, 0 notes", OfOverhaul(Mobs + "SlimeKin.SlimeKinNPC"), "slimes");
        Check.Equal("QueenBee, 0 notes", OfOverhaul(Mobs + "JungleHell.JungleHellNPC"), "hornets");
        Check.Equal("HiveMind Perforators, 0 notes", OfOverhaul(Mobs + "EvilBiome.EvilBiomeMobsNPC"), "eaters");
        Check.Equal(", 1 notes", OfOverhaul(Mobs + "DungeonDeep.DungeonDeepNPC"), "casters");
    }

    public static void Several_hooks_that_belong_together_are_all_there_or_none()
    {
        var fits = typeof(InstalledHookTests).GetMethod(nameof(Arrive), Any);
        var other = typeof(InstalledHookTests).GetMethod(nameof(Hit), Any);
        Action<Action> hook = original => original();
        foreach (var (second, count) in new[] { (typeof(InstalledHookTests).GetMethod(nameof(Leave), Any), 1), (other, 0), (null, 0) })
        {
            var adapter = new Together((fits, () => new Hook(fits, hook)), (second, () => new Hook(second, hook)));
            Check.True(adapter.SetBlocked(Bosses.Eye, true) && adapter.Problem == null, "blocked: " + adapter.Problem);
            Check.Equal(count, InstalledModTests.HooksOn(fits), $"hooks with {second?.Name ?? "nothing"}");
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            Check.Equal(0, InstalledModTests.HooksOn(fits), "hooks left");
        }
    }

    static void Leave() => _reached = null;

    sealed class Together(params (MethodInfo, Func<IDisposable>)[] pairs) : ModAdapter(AiOwner.Infernum, present: true)
    {
        protected override bool IsModeActive() => true;

        protected override IEnumerable<IDisposable> Install() => OptionalTogether(pairs);

        protected override void Block(BossGroup group) { }

        protected override void Unblock(BossGroup group) { }
    }

    public static void A_type_of_two_blocked_bosses_stays_blocked_until_the_second_is_given_back()
    {
        const int Common = NPCID.EyeofCthulhu;
        BossGroup one = new("One", [Common, NPCID.PrimeSaw], [], []), two = new("Two", [Common, NPCID.PrimeVice], [], []);

        var infernum = InstalledModTests.CodeOf("InfernumMode");
        var overrides = InstalledModTests.FillInfernum(infernum)[0];
        object entry = overrides.GetValue(Common);
        Try(new InfernumAdapter(infernum, InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod")), type => overrides.GetValue(type) == null);
        Check.True(ReferenceEquals(entry, overrides.GetValue(Common)), "the same AI again");

        var calamity = InstalledModTests.CodeOf("CalamityMod");
        Try(new CalamityAdapter(calamity), type => !InstalledModTests.KeepsCalamitysAI(calamity, type));

        var overhaul = InstalledModTests.CodeOf("CalamityOverhaul");
        Try(new OverhaulAdapter(overhaul), ((HashSet<int>)InstalledModTests.Read(overhaul, "CalamityOverhaul.Content.NPCs.BrutalNPCOverride", "DisabledReworkTypes")).Contains);

        void Try(ModAdapter adapter, Func<int, bool> isBlocked)
        {
            string Blocked() => string.Join(" ", new int[] { Common, NPCID.PrimeSaw, NPCID.PrimeVice }.Where(isBlocked));
            Check.True(adapter.SetBlocked(one, true) && adapter.SetBlocked(two, true), "blocked: " + adapter.Problem);
            Check.Equal("4 129 130", Blocked(), adapter.Owner + " with both");
            adapter.SetBlocked(one, false);
            Check.Equal("4 130", Blocked(), adapter.Owner + " with the second");
            adapter.SetBlocked(two, false);
            Check.Equal("", Blocked(), adapter.Owner + " with none");
            adapter.SetBlocked(one, true);
            adapter.SetBlocked(two, true);
            adapter.RestoreAll();
            Check.Equal("", Blocked(), adapter.Owner + " after leaving the world");
            adapter.RemoveIdleHooks();
        }
    }

    static void HastenOnly(ILContext il)
    {
        var start = new ILCursor(il);
        start.Emit(OpCodes.Ldarg_1);
        start.EmitDelegate((Projectile projectile) => { projectile.velocity *= 2; });
        start.Emit(OpCodes.Ret);
    }

    public static void An_optional_method_that_is_gone_stops_nothing()
    {
        var adapter = new Careless(typeof(InstalledHookTests).GetMethod(nameof(Hit), Any));
        Check.True(adapter.SetBlocked(Bosses.Eye, true) && adapter.Problem == null, "blocked: " + adapter.Problem);
        string[] notes = adapter.TakeNotes();
        Check.True(notes.Length == 2 && notes[0] == "a missing one" && notes[1].Contains(nameof(Hit)), string.Join("; ", notes));
        Check.Equal(0, adapter.TakeNotes().Length, "said once");
        adapter.RestoreAll();
        adapter.RemoveIdleHooks();
    }

    sealed class Careless : ModAdapter
    {
        readonly MethodInfo _other;

        public Careless(MethodInfo other) : base(AiOwner.Infernum, present: true)
        {
            _other = other;
            Note("a missing one");
        }

        protected override bool IsModeActive() => true;

        protected override IEnumerable<IDisposable> Install()
        {
            yield return Optional(null, (Action)(() => { }));
            yield return Optional(_other, (Action)(() => { }));
        }

        protected override void Block(BossGroup group) { }

        protected override void Unblock(BossGroup group) { }
    }
}
