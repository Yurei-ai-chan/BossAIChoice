using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using BossAIChoice.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoice.Adapters;

/// <summary>What we need of Calamity. Read in version 2.2.4.</summary>
internal sealed class CalamityMembers
{
    public Func<bool> Revengeance { get; private init; }

    public Func<bool> BossRush { get; private init; }

    /// <summary>Asks other mods at each spawn whether Calamity's AI may be used.</summary>
    public EventInfo ModifyAIOverride { get; private init; }

    /// <summary>The NPC type in the event's argument.</summary>
    public Func<object, int> NpcType { get; private init; }

    /// <summary>Tells the event's argument that there is no AI of Calamity.</summary>
    public Action<object> ClearOverride { get; private init; }

    public MethodInfo RevDeathStatChanges { get; private init; }

    /// <summary>The field behind <see cref="Revengeance"/>.</summary>
    public FieldInfo RevengeanceField { get; private init; }

    // The next three are each for some bosses only. Null when the text after it says what is missing.

    /// <summary>
    /// In Revengeance, the Eater of Worlds and the Destroyer take almost no damage until Calamity's AI has counted to 600.
    /// </summary>
    public MethodInfo ModifyIncomingHit { get; private init; }

    public string MissingForWorms { get; private init; }

    /// <summary>In Revengeance, Golem floats.</summary>
    public MethodInfo SetDefaults { get; private init; }

    public string MissingForGolem { get; private init; }

    /// <summary>In Revengeance, the ice mist of the Lunatic Cultist does no damage and freezes the player.</summary>
    public MethodInfo ModifyHitByProjectile { get; private init; }

    public string MissingForCultist { get; private init; }

    // A choice can do without the rest.

    /// <summary>More debuffs from some projectiles.</summary>
    public MethodInfo OnHitByProjectile { get; private init; }

    /// <summary>More debuffs from touching some enemies.</summary>
    public MethodInfo OnHitPlayer { get; private init; }

    public MethodInfo CanFallThroughPlatforms { get; private init; }

    public MethodInfo HitEffect { get; private init; }

    public MethodInfo ProjectilePreAI { get; private init; }

    public MethodInfo ProjectileAI { get; private init; }

    public MethodInfo ProjectileCanDamage { get; private init; }

    public MethodInfo ProjectilePreDraw { get; private init; }

    /// <summary>Draws the Destroyer in every world. In Revengeance, its lights have another color near the end.</summary>
    public MethodInfo DrawsDestroyer { get; private init; }

    /// <summary>Also in every world: the shield of the Lunatic Cultist, and a light before a Probe shoots. That one asks for the mode.</summary>
    public MethodInfo DrawsOver { get; private init; }

    public string MissingExtras { get; private init; }

    public static CalamityMembers Find(Assembly calamity, out string missing)
    {
        var find = new MemberFinder(calamity);
        var extras = new MemberFinder(calamity);
        var (worms, golem, cultist) = (new MemberFinder(calamity), new MemberFinder(calamity), new MemberFinder(calamity));
        const string GlobalNpc = "CalamityMod.NPCs.CalamityGlobalNPC", CalamityPlayer = "CalamityMod.CalPlayer.CalamityPlayer";
        var world = find.Type("CalamityMod.World.CalamityWorld");
        var revengeance = world?.GetField("revenge", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var overrides = find.Type("CalamityMod.NPCs.CalamityVanillaAIOverrideNPC");
        var context = find.Type("CalamityMod.NPCs.VanillaNPCAIOverrides.VanillaAIOverrideContext");
        var type = find.InstanceProperty(context, "NPCType", settable: false);
        var toApply = find.InstanceProperty(context, "OverrideToApply", settable: true);
        var argument = Expression.Parameter(typeof(object));
        var npcs = extras.Type(GlobalNpc);
        var player = extras.Type(CalamityPlayer);
        var projectiles = extras.Type("CalamityMod.Projectiles.CalamityGlobalProjectile");
        Type[] drawing = [typeof(NPC), typeof(SpriteBatch), typeof(Vector2), typeof(Color)];
        var members = new CalamityMembers
        {
            Revengeance = find.StaticField<bool>(world, "revenge"),
            RevengeanceField = revengeance,
            BossRush = find.StaticField<bool>(find.Type("CalamityMod.Events.BossRushEvent"), "BossRushActive"),
            ModifyAIOverride = find.StaticEvent(overrides, "ModifyAIOverride", context),
            NpcType = type == null ? null : Expression.Lambda<Func<object, int>>(
                Expression.Property(Expression.Convert(argument, context), type), argument).Compile(),
            ClearOverride = toApply == null ? null : Expression.Lambda<Action<object>>(
                Expression.Assign(Expression.Property(Expression.Convert(argument, context), toApply), Expression.Constant(null, toApply.PropertyType)), argument).Compile(),
            RevDeathStatChanges = find.Method(find.Type(GlobalNpc), "RevDeathStatChanges", false, typeof(void), typeof(NPC), typeof(Mod)),
            ModifyIncomingHit = worms.MethodThatReads(revengeance, worms.Type(GlobalNpc), "ModifyIncomingHit", false, typeof(void), typeof(NPC), typeof(NPC.HitModifiers).MakeByRefType()),
            MissingForWorms = worms.Missing,
            SetDefaults = golem.Method(golem.Type(GlobalNpc), "SetDefaults", false, typeof(void), typeof(NPC)),
            MissingForGolem = golem.Missing,
            ModifyHitByProjectile = cultist.MethodThatReads(revengeance, cultist.Type(CalamityPlayer), "ModifyHitByProjectile", false, typeof(void), typeof(Projectile), typeof(Player.HurtModifiers).MakeByRefType()),
            MissingForCultist = cultist.Missing,
            OnHitByProjectile = extras.MethodThatReads(revengeance, player, "OnHitByProjectile", false, typeof(void), typeof(Projectile), typeof(Player.HurtInfo)),
            OnHitPlayer = extras.MethodThatReads(revengeance, npcs, "OnHitPlayer", false, typeof(void), typeof(NPC), typeof(Player), typeof(Player.HurtInfo)),
            CanFallThroughPlatforms = extras.Method(npcs, "CanFallThroughPlatforms", false, typeof(bool?), typeof(NPC)),
            HitEffect = extras.Method(npcs, "HitEffect", false, typeof(void), typeof(NPC), typeof(NPC.HitInfo)),
            ProjectilePreAI = extras.Method(projectiles, "PreAI", false, typeof(bool), typeof(Projectile)),
            ProjectileAI = extras.Method(projectiles, "AI", false, typeof(void), typeof(Projectile)),
            ProjectileCanDamage = extras.Method(projectiles, "CanDamage", false, typeof(bool?), typeof(Projectile)),
            ProjectilePreDraw = extras.Method(projectiles, "PreDraw", false, typeof(bool), typeof(Projectile), typeof(Color).MakeByRefType()),
            DrawsDestroyer = extras.MethodThatReads(revengeance, overrides, "GlobalPreDraw", true, typeof(bool), drawing),
            DrawsOver = extras.MethodThatReads(revengeance, overrides, "GlobalPostDraw", true, typeof(void), drawing),
            MissingExtras = extras.Missing,
        };
        missing = find.Missing;
        return missing == null ? members : null;
    }
}

internal sealed class CalamityAdapter : ModAdapter
{
    CalamityMembers _members;

    /// <param name="calamity">The code of the mod, or null when it is not loaded.</param>
    public CalamityAdapter(Assembly calamity) : base(AiOwner.Calamity, calamity != null) => Look(() =>
    {
        _members = CalamityMembers.Find(calamity, out string missing);
        SetProblemWith("EaterOfWorlds", _members?.MissingForWorms);
        SetProblemWith("Destroyer", _members?.MissingForWorms);
        SetProblemWith("Golem", _members?.MissingForGolem);
        SetProblemWith("LunaticCultist", _members?.MissingForCultist);
        Note(_members?.MissingExtras);
        return missing;
    });

    protected override bool IsModeActive() => _members.Revengeance() || _members.BossRush();

    protected override IEnumerable<IDisposable> Install()
    {
        yield return new Hook(_members.RevDeathStatChanges, (Action<Action<object, NPC, Mod>, object, NPC, Mod>)RevDeathStatChanges);
        yield return new Subscription(_members.ModifyAIOverride, ((Action<object>)ModifyAIOverride).Method, this);
        if (_members.ModifyIncomingHit != null)
            yield return WithoutRevengeance<NPC>(_members.ModifyIncomingHit, npc => IsLeftAlone(npc.type));
        yield return IfFound(_members.SetDefaults, (Action<Action<object, NPC>, object, NPC>)SetDefaults);
        if (_members.ModifyHitByProjectile != null)
            yield return WithoutRevengeance<Projectile>(_members.ModifyHitByProjectile, projectile => IsBlockedHit(projectile.type));
        yield return Attempt(_members.OnHitByProjectile, () => WithoutRevengeance<Projectile>(_members.OnHitByProjectile, projectile => IsBlockedHit(projectile.type)));
        yield return Attempt(_members.OnHitPlayer, () => WithoutRevengeance<NPC>(_members.OnHitPlayer, npc => IsLeftAlone(npc.type)));
        yield return Optional(_members.CanFallThroughPlatforms, (Func<Func<object, NPC, bool?>, object, NPC, bool?>)CanFallThroughPlatforms);
        yield return Optional(_members.HitEffect, (Action<Action<object, NPC, NPC.HitInfo>, object, NPC, NPC.HitInfo>)HitEffect);
        yield return Optional(_members.ProjectilePreAI, (Func<Func<object, Projectile, bool>, object, Projectile, bool>)ProjectilePreAI);
        yield return Optional(_members.ProjectileAI, (Action<Action<object, Projectile>, object, Projectile>)ProjectileAI);
        yield return Optional(_members.ProjectileCanDamage, (Func<Func<object, Projectile, bool?>, object, Projectile, bool?>)ProjectileCanDamage);
    }

    protected override IEnumerable<IDisposable> InstallLooks()
    {
        yield return Optional(_members.ProjectilePreDraw, (PreDrawHook)ProjectilePreDraw);
        yield return Attempt(_members.DrawsDestroyer, () => WithoutRevengeance<NPC>(_members.DrawsDestroyer, npc => IsLeftAlone(npc.type)));
        yield return Attempt(_members.DrawsOver, () => WithoutRevengeance<NPC>(_members.DrawsOver, npc => IsLeftAlone(npc.type)));
    }

    // The hooks do it all. Calamity also has a list of enemies whose small changes it leaves out, but it makes those changes in
    // every world: it draws the Destroyer, gives the Lunatic Cultist a shield and lets blue slimes on the ground do no damage.
    // A blocked boss stays as it is without Revengeance, so it is not for that list.

    protected override void Block(BossGroup group) { }

    protected override void Unblock(BossGroup group) { }

    /// <summary>Not only its AI has to stay away, as with <see cref="BossGroup.ClearsCalamityForOverhaul"/>.</summary>
    bool IsLeftAlone(int npcType) => IsBlocked(npcType) && !IsReplaced(npcType);

    void ModifyAIOverride(object context)
    {
        if (IsBlocked(_members.NpcType(context)))
            _members.ClearOverride(context);
    }

    // More life in Revengeance and Death, made for Calamity's AI.
    void RevDeathStatChanges(Action<object, NPC, Mod> original, object self, NPC npc, Mod mod)
    {
        if (!IsLeftAlone(npc.type))
            original(self, npc, mod);
    }

    // In Revengeance and in the Boss Rush, Golem floats. The game's own AI has to fall.
    void SetDefaults(Action<object, NPC> original, object self, NPC npc)
    {
        bool noGravity = npc.noGravity;
        original(self, npc);
        if (npc.type == NPCID.Golem && IsLeftAlone(npc.type))
            npc.noGravity = noGravity;
    }

    // Golem's free head falls through platforms in Revengeance.
    bool? CanFallThroughPlatforms(Func<object, NPC, bool?> original, object self, NPC npc) =>
        npc.type == NPCID.GolemHeadFree && IsLeftAlone(npc.type) ? null : original(self, npc);

    /// <typeparam name="T">What the method gets first.</typeparam>
    ILHook WithoutRevengeance<T>(MethodInfo method, Func<T, bool> isBlocked) => WithoutMode(method, _members.RevengeanceField, method.IsStatic ? 0 : 1, isBlocked);

    // In Revengeance, each tentacle that Plantera loses comes back as a free one, whoever's AI she has. All this method does
    // besides, for her, is some ash.
    void HitEffect(Action<object, NPC, NPC.HitInfo> original, object self, NPC npc, NPC.HitInfo hit)
    {
        if (npc.type != NPCID.PlanterasTentacle || !IsLeftAlone(npc.type))
            original(self, npc, hit);
    }

    // Some projectiles of vanilla bosses get another AI in Revengeance, whoever has made them. Those of a blocked boss keep the
    // game's own. We do not turn the mode off for that, not even for a moment, because the world can be saved on another
    // thread at any time, and the mode with it.

    bool ProjectilePreAI(Func<object, Projectile, bool> original, object self, Projectile projectile) =>
        projectile.type != ProjectileID.HallowBossLastingRainbow && IsBlockedProjectile(projectile.type) || original(self, projectile);

    // The rainbow only gets faster.
    void ProjectileAI(Action<object, Projectile> original, object self, Projectile projectile)
    {
        var velocity = projectile.velocity;
        original(self, projectile);
        if (projectile.type == ProjectileID.HallowBossLastingRainbow && IsBlockedProjectile(projectile.type))
            projectile.velocity = velocity;
    }

    // Without a type, only what counts for every projectile is left: the player can have weakened it until it does nothing.
    bool? ProjectileCanDamage(Func<object, Projectile, bool?> original, object self, Projectile projectile)
    {
        int type = projectile.type;
        if (type is not (ProjectileID.DeerclopsIceSpike or ProjectileID.DeerclopsRangedProjectile) || !IsBlockedProjectile(type))
            return original(self, projectile);
        projectile.type = ProjectileID.None;
        try
        {
            return original(self, projectile);
        }
        finally
        {
            projectile.type = type;
        }
    }

    delegate bool PreDraw(object self, Projectile projectile, ref Color light);

    delegate bool PreDrawHook(PreDraw original, object self, Projectile projectile, ref Color light);

    bool ProjectilePreDraw(PreDraw original, object self, Projectile projectile, ref Color light) =>
        projectile.type == ProjectileID.DeerclopsIceSpike && IsBlockedProjectile(projectile.type) || original(self, projectile, ref light);

    /// <summary>A handler of an event, until it is disposed.</summary>
    sealed class Subscription : IDisposable
    {
        readonly EventInfo _event;
        readonly Delegate _handler;

        public Subscription(EventInfo target, MethodInfo handler, object owner)
        {
            _event = target;
            // An event only takes handlers of one and the same type. An Action<object> would fit here, but the event could
            // not add it to those of other mods.
            _handler = Delegate.CreateDelegate(target.EventHandlerType, owner, handler);
            _event.AddMethod.Invoke(null, [_handler]);
        }

        public void Dispose() => _event.RemoveMethod.Invoke(null, [_handler]);
    }
}
