using System;
using System.Linq;
using System.Reflection;
using BossAIChoice.Adapters;
using BossAIChoice.Core;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static BossChoiceTests.InstalledHookTests;

namespace BossChoiceTests;

/// <summary>The hooks of 0.3.0 for the Devourer of Gods, Providence, the Moon Lord and the Exo Mechs, on the real methods.</summary>
static class InstalledNewBossTests
{
    const BindingFlags Any = InstalledModTests.Any;
    const string Infernum = "InfernumMode.", Skies = Infernum + "Content.Skies.", Edits = Infernum + "Core.ILEditingStuff.", Fights = Infernum + "Content.BehaviorOverrides.BossAIs.", Global = "CalamityMod.NPCs.CalamityGlobalNPC",
        World = Infernum + "Core.GlobalInstances.Systems.WorldSaveSystem";

    // Other NPCs stand in for those whose types only exist in the game.
    static readonly BossGroup Devourer = new("DevourerOfGods", [NPCID.Worm], [], []), Guardians = new("ProfanedGuardians", [NPCID.Bunny], [], []),
        Providence = new("Providence", [NPCID.Bird], [], []), ExoMechs = new("ExoMechs", [NPCID.Goldfish], [], []), MoonLord = Bosses.Of("MoonLord");

    static Assembly Code => InstalledModTests.CodeOf("InfernumMode");

    static MethodInfo Find(string type, string name) => Code.GetType(type, true).GetMethod(name, Any);

    static string Who(MethodInfo method, params object[] arguments) => Reach(method, method.IsStatic ? null : InstalledModTests.New(Code, method.DeclaringType.FullName), arguments, out object result) ?? result?.ToString() ?? "left out";

    /// <summary>With the mode on and all hooks in place, but only for another boss.</summary>
    static void With(MethodInfo[] methods, Action<InfernumAdapter> test, bool watched = true)
    {
        InstalledModTests.FillInfernum(Code);
        var (luminance, calamity, overhaul) = (InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"), InstalledModTests.CodeOf("CalamityOverhaul"));
        var adapter = new InfernumAdapter(Code, luminance, calamity, overhaul);
        var watches = watched ? methods.Select(Watch).ToArray() : [];
        _reachedBy = () => "Infernum";
        InstalledModTests.ClearNpcs();
        InstalledModTests.Write(Code, World, "infernumModeEnabled", true);
        try
        {
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            test(adapter);
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var watch in watches)
                watch.Dispose();
            InstalledModTests.Write(Code, World, "infernumModeEnabled", false);
            InstalledModTests.Write(calamity, Global, "DoGHead", -1);
            InstalledModTests.ClearNpcs();
        }
        foreach (var method in methods)
            Check.Equal(0, InstalledModTests.HooksOn(method) + DetourManager.GetDetourInfo(method).ILHooks.Count(), "hooks left on " + method.Name);
    }

    static void Put(int slot, int type, bool isHere = true) => (Main.npc[slot].type, Main.npc[slot].active) = (type, isHere);

    public static void Infernums_sky_is_not_for_a_blocked_Devourer()
    {
        const int Slot = 5;
        var (sky, effects, screen, music) = (Find(Skies + "DoGSkyScene", "IsSceneEffectActive"), Find(Skies + "DoGSkyScene", "SpecialVisuals"),
            Find(Edits + "DeleteStupidScreenShadersHook", "NoScreenShader"), Find(Fights + "DoG.DoGMusicSceneInfernum", "IsSceneEffectActive"));
        With([sky, effects, screen, music], adapter =>
        {
            foreach (var method in new[] { sky, effects, screen, music })
                InstalledModTests.CheckHook(method);
            var calamity = InstalledModTests.CodeOf("CalamityMod");
            string Place() => InstalledModTests.Read(calamity, Global, "DoGHead").ToString();
            Player player = new();
            string All()
            {
                _reachedBy = Place;
                string all = $"{Who(sky, player)} {Who(effects, player, false)} {Who(screen, null, null)}, then {Place()}";
                _reachedBy = () => "Infernum";
                return $"{all}, music {Who(music, player)}";
            }
            Put(Slot, NPCID.Worm);
            InstalledModTests.Write(calamity, Global, "DoGHead", Slot);
            Check.Equal("5 5 5, then 5, music Infernum", All(), "another boss is blocked");
            adapter.SetBlocked(Devourer, true);
            Check.Equal("-1 -1 -1, then 5, music False", All(), "blocked");
            Main.npc[Slot].active = false;
            InstalledModTests.Write(calamity, Global, "DoGHead", -1);
            Check.Equal("-1 -1 -1, then -1, music False", All(), "after the fight, Infernum still looks for its monolith");
            Main.npc[Slot].active = true;
            InstalledModTests.Write(calamity, Global, "DoGHead", Slot);
            adapter.SetBlocked(Devourer, false);
            Check.Equal("5 5 5, then 5, music Infernum", All(), "given back");
        });
    }

    public static void Teleporting_is_only_forbidden_by_a_boss_that_Infernum_has()
    {
        const int DevourerSlot = 5, CommanderSlot = 6;
        const string Items = Infernum + "Core.GlobalInstances.GlobalItems.UseRestrictionGlobalItem";
        var (canUse, inventory) = (Find(Items, "CanUseItem"), Find(Items, "UpdateInventory"));
        var calamity = InstalledModTests.CodeOf("CalamityMod");
        // The game knows the Commander by its name.
        var commander = OfCalamity<ModNPC>("ProfanedGuardianCommander");
        typeof(ModType<NPC, ModNPC>).GetProperty("Entity").SetValue(commander, new NPC { type = NPCID.Bunny });
        ModTypeLookup<ModNPC>.Register(commander);
        try
        {
            With([canUse, inventory], adapter =>
            {
                Player player = new();
                string May() => (Who(canUse, new Item { type = ItemID.RodofDiscord }, player), Who(inventory, new Item(), player)) switch
                {
                    ("Infernum", "Infernum") => "no",
                    ("True", "left out") => "yes",
                    var other => other.ToString(),
                };
                void Expect(bool devourerHere, bool guardiansHere, string expected, string what)
                {
                    Put(DevourerSlot, NPCID.Worm, devourerHere);
                    InstalledModTests.Write(calamity, Global, "DoGHead", devourerHere ? DevourerSlot : -1);
                    Put(CommanderSlot, NPCID.Bunny, guardiansHere);
                    Check.Equal(expected, May(), $"{what}, Devourer here {devourerHere}, Guardians here {guardiansHere}");
                }
                foreach (var (isDevourerBlocked, areGuardiansBlocked) in new[] { (false, false), (true, false), (false, true), (true, true) })
                {
                    string what = $"Devourer blocked {isDevourerBlocked}, Guardians blocked {areGuardiansBlocked}";
                    adapter.SetBlocked(Devourer, isDevourerBlocked);
                    adapter.SetBlocked(Guardians, areGuardiansBlocked);
                    // Without a boss, Infernum's own rules count, whatever they are.
                    Expect(false, false, "no", what);
                    Expect(true, false, isDevourerBlocked ? "yes" : "no", what);
                    Expect(false, true, areGuardiansBlocked ? "yes" : "no", what);
                    Expect(true, true, isDevourerBlocked && areGuardiansBlocked ? "yes" : "no", what);
                }
            });
        }
        finally
        {
            foreach (string names in new[] { "dict", "tieredDict" })
                ((System.Collections.IDictionary)typeof(ModTypeLookup<ModNPC>).GetField(names, Any).GetValue(null)).Clear();
        }
    }

    static Projectile Shot(string name)
    {
        var shot = new Projectile { type = 6000 };
        typeof(Projectile).GetProperty("ModProjectile", Any).SetValue(shot, OfCalamity<ModProjectile>(name));
        return shot;
    }

    public static void Infernum_neither_draws_nor_notes_a_blocked_Providence()
    {
        const string Drawer = Infernum + "Common.Graphics.Drawers.NPCDrawers.ProvidenceDrawSystem", Projectiles = Infernum + "Core.GlobalInstances.GlobalProjectileOverrides";
        var (draws, shows, music, notes, ends) = (Find(Drawer, "DrawToMainTarget"), Find(Drawer, "DrawMainTargetContents"), Find(Fights + "Providence.ProvidenceMusicSceneInfernum", "IsSceneEffectActive"),
            Find(Fights + "Providence.ProvidenceBehaviorOverride", "DetermineNightDefeatStatus"), Find(Projectiles, "PreKill"));
        With([draws, shows, music, notes, ends], adapter =>
        {
            foreach (var method in new[] { draws, shows, music, notes, ends })
                InstalledModTests.CheckHook(method);
            var (blast, fire) = (Shot("HolyBlast"), Shot("HolyFire2"));
            string All() => $"{Who(draws, [null])}, {Who(shows, [null])}, {Who(music, new Player())}, {Who(notes, InstalledModTests.Npc(NPCID.Bird))}, {Who(notes, InstalledModTests.Npc(NPCID.Squirrel))}, "
                + $"{Who(ends, blast, 0)}, {Who(ends, fire, 0)}, {Who(ends, new Projectile(), 0)}";
            const string Infernums = "Infernum, Infernum, Infernum, Infernum, Infernum, Infernum, Infernum, Infernum";
            Check.Equal(Infernums, All(), "another boss is blocked");
            adapter.SetBlocked(Providence, true);
            Check.Equal("left out, left out, False, left out, Infernum, True, Infernum, Infernum", All(), "blocked");
            adapter.SetBlocked(Providence, false);
            adapter.SetBlocked(Guardians, true);
            Check.Equal("Infernum, Infernum, Infernum, Infernum, Infernum, True, Infernum, Infernum", All(), "the Guardians have Holy Blasts too");
            adapter.SetBlocked(Guardians, false);
            Check.Equal(Infernums, All(), "given back");
        });
    }

    /// <summary>The methods that ask for the mode in the middle. In place of its own code, each one asks once and says what it heard.</summary>
    public static void These_methods_do_not_hear_of_the_mode_for_a_blocked_boss()
    {
        InstalledModTests.FillInfernum(Code);
        var members = InfernumMembers.Find(Code, InstalledModTests.CodeOf("Luminance"), InstalledModTests.CodeOf("CalamityMod"), InstalledModTests.CodeOf("CalamityOverhaul"), out _);
        // Before our own edits, so that those find the question.
        // What Overhaul asks about Infernum needs the game, so it gets an answer.
        using var isOpen = Instead(members.InfernumsModeForOverhaul, "asked", true);
        ILHook[] probes =
        [
            .. AnswerOnly(members.CanUseCustomAIs.Method, [members.CanUseCore, members.ProjectileCanHit, members.ProjectileHitsTile, members.ProjectileDefaults, members.ProjectilePreDraw, members.GetAlpha, members.DrawMechSelection]),
            .. AnswerOnly(members.InfernumsModeForOverhaul, [members.LeavesMechsToOthers]),
        ];
        try
        {
            With([], adapter =>
            {
                var (core, otherItem, aura, otherShot, player) = (OfCalamity("ProfanedCore"), OfCalamity("CosmicWorm"), Shot("HolyAura"), Shot("HolyBlast"), new Player());
                NPC hand = InstalledModTests.Npc(NPCID.MoonLordHand), eye = InstalledModTests.Npc(NPCID.SkeletronPrime);
                (string Name, Func<bool> Hears)[] questions =
                [
                    ("core", () => Hears(members.CanUseCore, core, player)),
                    ("item", () => Hears(members.CanUseCore, otherItem, player)),
                    ("aura", () => Hears(members.ProjectileDefaults, aura)),
                    ("color", () => Hears(members.ProjectilePreDraw, aura, Color.White)),
                    ("shot", () => Hears(members.ProjectileDefaults, otherShot) && Hears(members.ProjectilePreDraw, otherShot, Color.White) && Hears(members.ProjectileDefaults, new Projectile())),
                    ("hit", () => Hears(members.ProjectileCanHit, otherShot, player)),
                    ("bounce", () => Hears(members.ProjectileHitsTile, otherShot, Vector2.One)),
                    ("hand", () => Hears(members.GetAlpha, hand, Color.White)),
                    ("other", () => Hears(members.GetAlpha, eye, Color.White)),
                    ("mechs", () => Hears(members.DrawMechSelection)),
                    ("dialogue", () => Hears(members.LeavesMechsToOthers)),
                ];
                string Deaf() => string.Join(" ", questions.Where(question => !question.Hears()).Select(question => question.Name));
                Check.Equal("", Deaf(), "another boss is blocked");
                foreach (var (boss, deaf) in new[] { (Providence, "core aura color"), (MoonLord, "hit bounce hand"), (ExoMechs, "mechs dialogue"), (Devourer, "") })
                {
                    adapter.SetBlocked(boss, true);
                    Check.Equal(deaf, Deaf(), "blocked " + boss.Key);
                    adapter.SetBlocked(boss, false);
                }
                Check.Equal("", Deaf(), "given back");
            }, watched: false);
        }
        finally
        {
            foreach (var probe in probes)
                probe.Dispose();
        }
    }

    // Infernum's own code this time.
    public static void Spheres_and_bolts_of_a_blocked_Moon_Lord_hit()
    {
        const string Projectiles = Infernum + "Core.GlobalInstances.GlobalProjectileOverrides";
        var (canHit, hitsTile) = (Find(Projectiles, "CanHitPlayer"), Find(Projectiles, "OnTileCollide"));
        With([canHit, hitsTile], adapter =>
        {
            string Hits(int type)
            {
                try
                {
                    return canHit.Invoke(InstalledModTests.New(Code, Projectiles), [new Projectile { type = type }, new Player()]).ToString();
                }
                catch (TargetInvocationException)
                {
                    return "counts"; // it wants what Infernum's AI has counted, and that is not there
                }
            }
            string Bounces()
            {
                var sphere = new Projectile { type = ProjectileID.PhantasmalSphere, velocity = Vector2.Zero };
                return $"{hitsTile.Invoke(InstalledModTests.New(Code, Projectiles), [sphere, new Vector2(10, 0)])} {sphere.velocity.X}";
            }
            string All() => $"{Hits(ProjectileID.PhantasmalSphere)} {Hits(ProjectileID.PhantasmalBolt)} {Hits(ProjectileID.PhantasmalEye)}, {Bounces()}";
            Check.Equal("counts counts True, False -5.5", All(), "another boss is blocked");
            adapter.SetBlocked(MoonLord, true);
            Check.Equal("True True True, True 0", All(), "blocked");
            adapter.SetBlocked(MoonLord, false);
            Check.Equal("counts counts True, False -5.5", All(), "given back");
        }, watched: false);
    }

    public static void The_last_Exo_Mech_can_die_when_they_are_blocked()
    {
        var note = Find(Infernum + "Content.Achievements.InfernumAchievements.ExoPathAchievement", "ExtraUpdate");
        With([note], adapter =>
        {
            InstalledModTests.CheckHook(note);
            Put(3, NPCID.Goldfish);
            Put(4, NPCID.Bunny);
            string All() => $"{Who(note, new Player(), 3)}, {Who(note, new Player(), 4)}";
            Check.Equal("Infernum, Infernum", All(), "another boss is blocked");
            adapter.SetBlocked(ExoMechs, true);
            Check.Equal("left out, Infernum", All(), "blocked");
            adapter.SetBlocked(ExoMechs, false);
            Check.Equal("Infernum, Infernum", All(), "given back");
        });
    }

    public static void Overhauls_darkness_is_not_for_a_blocked_Moon_Lord()
    {
        var code = InstalledModTests.CodeOf("CalamityOverhaul");
        var members = OverhaulMembers.Find(code, out _);
        var adapter = new OverhaulAdapter(code);
        var brutal = members.BrutalActive.Method.DeclaringType.GetProperty("BrutalActive", Any);
        brutal.SetValue(null, true);
        var probes = AnswerOnly(members.BrutalActive.Method, [members.UpdateEclipse]);
        try
        {
            Check.True(adapter.SetBlocked(Bosses.Eye, true), "blocked: " + adapter.Problem);
            Check.Equal("", string.Join("; ", adapter.TakeNotes()), "left out");
            Check.True(Hears(members.UpdateEclipse), "another boss is blocked");
            adapter.SetBlocked(MoonLord, true);
            Check.True(!Hears(members.UpdateEclipse), "blocked");
            adapter.SetBlocked(MoonLord, false);
            Check.True(Hears(members.UpdateEclipse), "given back");
        }
        finally
        {
            adapter.RestoreAll();
            adapter.RemoveIdleHooks();
            foreach (var probe in probes)
                probe.Dispose();
            brutal.SetValue(null, false);
        }
        Check.Equal(0, DetourManager.GetDetourInfo(members.UpdateEclipse).ILHooks.Count(), "edits left");
    }
}
