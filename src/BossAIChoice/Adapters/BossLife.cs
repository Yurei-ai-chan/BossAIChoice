using System;
using System.Linq.Expressions;
using System.Reflection;
using BossAIChoice.Core;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossAIChoice.Adapters;

/// <summary>Calamity's setting for the life of bosses, and what goes with it. Read in version 2.2.4.</summary>
internal sealed class LifeMembers
{
    /// <summary>How many percent more life. 0 without Calamity.</summary>
    public Func<float> Boost { get; init; } = () => 0;

    public Action<float> SetBoost { get; init; } = _ => { };

    /// <summary>What the setting counts for although it is no boss: arms, segments and the like.</summary>
    public Func<int, bool> IsScaledToo { get; init; } = type => type is >= NPCID.EaterofWorldsHead and <= NPCID.EaterofWorldsTail or NPCID.SkeletronHand
        or NPCID.WallofFleshEye or NPCID.TheDestroyerBody or NPCID.TheDestroyerTail or >= NPCID.PrimeCannon and <= NPCID.PrimeLaser
        or >= NPCID.GolemHead and <= NPCID.GolemHeadFree or NPCID.Sharkron or NPCID.Sharkron2 or NPCID.MoonLordHead or NPCID.MoonLordHand;

    /// <summary>
    /// Reads the setting in the middle of the fight, to know when enough of the Dark Energies is gone. Null without Calamity, and
    /// when <see cref="MissingForCeaselessVoid"/> says what is missing.
    /// </summary>
    public MethodInfo CeaselessVoidAI { get; init; }

    public string MissingForCeaselessVoid { get; init; }

    /// <param name="calamity">The code of the mod, or null when it is not loaded. Then there is no setting, but ours work as well.</param>
    public static LifeMembers Find(Assembly calamity, out string missing)
    {
        missing = null;
        if (calamity == null)
            return new LifeMembers();
        var (find, ofVoid) = (new MemberFinder(calamity), new MemberFinder(calamity));
        const string Settings = "CalamityMod.CalamityServerConfig";
        var settings = find.Type(Settings);
        var instance = find.StaticField<object>(settings, "Instance");
        var boost = find.InstanceProperty(settings, "BossHealthBoost", settable: true);
        var scaled = find.StaticField<bool[]>(find.Type("CalamityMod.Systems.Collections.CalamityNPCSets"), "ScalesHealthLikeBoss");
        if (boost != null && boost.PropertyType != typeof(float))
            missing = $"{boost.PropertyType} {boost.Name}";
        missing ??= find.Missing;
        if (missing != null)
            return null;
        var (self, value) = (Expression.Parameter(typeof(object)), Expression.Parameter(typeof(float)));
        var property = Expression.Property(Expression.Convert(self, settings), boost);
        var read = Expression.Lambda<Func<object, float>>(property, self).Compile();
        var write = Expression.Lambda<Action<object, float>>(Expression.Assign(property, value), self, value).Compile();
        return new LifeMembers
        {
            Boost = () => instance() is { } loaded ? read(loaded) : 0,
            SetBoost = percent =>
            {
                if (instance() is { } loaded)
                    write(loaded, percent);
            },
            IsScaledToo = type => scaled() is { } types && (uint)type < (uint)types.Length && types[type],
            CeaselessVoidAI = ofVoid.ThatReads(boost.GetMethod, ofVoid.Method(ofVoid.Type("CalamityMod.NPCs.CeaselessVoid.CeaselessVoid"), "AI", false, typeof(void))),
            MissingForCeaselessVoid = ofVoid.Missing,
        };
    }
}

/// <summary>
/// Gives a boss its life. Calamity's setting is 0 as long as the game and all mods work out what the boss has, and then we multiply.
/// So nobody can write over it, and nothing is multiplied twice.
/// </summary>
/// <param name="factorOf">The factor for this type of NPC, or null when we do not touch it. Only asked on the main thread, and only while <see cref="IsNeeded"/> or <see cref="IsFollowing"/>.</param>
/// <param name="isScaledByUs">Our factor counts for this type, although Calamity's setting does not.</param>
internal sealed class BossLife(LifeMembers members, Func<int, float?> factorOf, Func<int, bool> isScaledByUs) : IDisposable
{
    internal delegate void Defaults(NPC npc, int type, NPCSpawnParams spawnParams);

    delegate void DefaultsHook(Defaults original, NPC npc, int type, NPCSpawnParams spawnParams);

    Hook[] _hooks = [];
    NPC _current;
    bool _isChanged;

    /// <summary>Some boss has a factor of ours, or could get one. Without that the hooks do nothing.</summary>
    public bool IsNeeded { get; set; }

    /// <summary>
    /// The same on a client. There no life is worked out, the server says how much it is. But the Ceaseless Void still reads the
    /// setting itself.
    /// </summary>
    public bool IsFollowing { get; set; }

    /// <summary>Calamity's setting as it was at the beginning of this update. In the middle of a hook it can be another one.</summary>
    public float Boost { get; private set; }

    public string MissingForCeaselessVoid => members.MissingForCeaselessVoid;

    /// <summary>Not in the middle of a hook.</summary>
    public void ReadBoost() => Boost = members.Boost();

    /// <summary>The hooks stay until the mod is unloaded: this has to work with every boss on Auto too.</summary>
    public void Install()
    {
        var defaults = new Hook(typeof(NPC).GetMethod(nameof(NPC.SetDefaults), [typeof(int), typeof(NPCSpawnParams)]), (DefaultsHook)SetDefaults);
        _hooks = members.CeaselessVoidAI == null ? [defaults] : [defaults, new Hook(members.CeaselessVoidAI, (Action<Action<object>, object>)CeaselessVoidAI)];
    }

    public void Dispose()
    {
        IsNeeded = IsFollowing = false;
        foreach (var hook in _hooks)
            hook.Dispose();
        _hooks = [];
    }

    /// <summary>Whether a factor counts for this type: where Calamity's setting does, and where only ours does. The flag of the boss itself is only there after its defaults.</summary>
    public bool IsScaled(int type) => members.IsScaledToo(type) || isScaledByUs(type)
        || type != NPCID.MartianSaucerCore && ContentSamples.NpcsByNetId.TryGetValue(type, out var sample) && sample.boss;

    // The game calls this very often, also in the menu, for every sample and on other threads. So the first test is a quick one.
    internal void SetDefaults(Defaults original, NPC npc, int type, NPCSpawnParams spawnParams)
    {
        // An NPC with a net ID, and one that copies another, calls this again for itself. Only the outer call counts.
        if (!IsNeeded || Main.gameMenu || !Program.IsMainThread || ReferenceEquals(npc, _current))
        {
            original(npc, type, spawnParams);
            return;
        }
        int realType = NPCID.FromNetId(type);
        float? factor = factorOf(realType);
        bool isScaled = factor != null && IsScaled(realType);
        var outer = _current;
        _current = npc;
        try
        {
            // One that is not ours needs nothing, unless it comes in the middle of a call for which we have changed the setting.
            if (factor == null && !_isChanged)
                original(npc, type, spawnParams);
            else
                With(factor == null ? Boost : isScaled ? 0 : AsBoost(factor.Value), () => original(npc, type, spawnParams));
        }
        finally
        {
            _current = outer;
        }
        if (isScaled)
            npc.life = npc.lifeMax = LifePolicy.Scale(npc.lifeMax, factor.Value);
    }

    /// <summary>
    /// The same as a number of Calamity's setting. For those that read the setting themselves: some helpers of Infernum, that are not
    /// scaled by Calamity, do it while they get their life.
    /// </summary>
    static float AsBoost(float factor) => (factor - 1) * 100;

    // Its phase ends when a part of all the life of the Dark Energies is left, and it takes their life from the setting. With our
    // factor in there, it knows what they really have.
    internal void CeaselessVoidAI(Action<object> original, object self)
    {
        if (!IsNeeded && !IsFollowing || factorOf(((ModNPC)self).Type) is not { } factor)
            original(self);
        else
            With(AsBoost(factor), () => original(self));
    }

    /// <summary>Each call puts back what it has found: one can be inside of another.</summary>
    void With(float boost, Action call)
    {
        var (before, wasChanged) = (members.Boost(), _isChanged);
        _isChanged = true;
        members.SetBoost(boost);
        try
        {
            call();
        }
        finally
        {
            members.SetBoost(before);
            _isChanged = wasChanged;
        }
    }
}
