using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using BossAIChoice.Core;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using Terraria;

namespace BossAIChoice.Adapters;

/// <summary>
/// A mod that changes bosses. Takes its hands off some of them and lets it have them back. While it may have all of them,
/// nothing of the mod is changed and no hook is in place.
/// </summary>
internal abstract class ModAdapter(AiOwner owner, bool present)
{
    readonly List<BossGroup> _blocked = [];

    /// <summary>Those of <see cref="_blocked"/> where only the mod's AI stays away.</summary>
    readonly List<BossGroup> _replaced = [];

    readonly List<IDisposable> _hooks = [];

    readonly Dictionary<string, string> _problemWith = [];
    readonly List<string> _notes = [];

    /// <summary>Not all members were found, so we cannot even ask for the mode. When only a hook fails later, we still can.</summary>
    bool _isUnknown;

    // Never changed, only replaced: a world is left on another thread than the one that runs the hooks.
    volatile Handed _handed = new([], []);

    /// <summary>What the mod has handed over, for quick questions.</summary>
    sealed class Handed(IEnumerable<BossGroup> groups, IEnumerable<BossGroup> replaced)
    {
        public readonly HashSet<int> Npcs = groups.SelectMany(group => group.FollowingTypes).ToHashSet();
        public readonly HashSet<int> Replaced = replaced.SelectMany(group => group.FollowingTypes).Except(groups.Except(replaced).SelectMany(group => group.FollowingTypes)).ToHashSet();
        public readonly HashSet<int> Projectiles = groups.SelectMany(group => group.CalmedProjectiles).ToHashSet();
        public readonly HashSet<int> Hits = groups.SelectMany(group => group.HitProjectiles).ToHashSet();
        public readonly Dictionary<string, int> Heads = groups.Where(group => group.NpcTypes.Length > 0).ToDictionary(group => group.Key, group => group.NpcTypes[0]);
    }

    public AiOwner Owner { get; } = owner;

    public bool Present { get; } = present;

    /// <summary>Why this mod cannot be controlled, or null.</summary>
    public string Problem { get; private set; }

    public ModFacts Facts => new(Present, Problem, Present && !_isUnknown && IsModeActive(), _problemWith.Count > 0 ? _problemWith : null);

    /// <summary>Small things that we have to do without, for the log. Each one only once.</summary>
    public string[] TakeNotes()
    {
        string[] notes = [.. _notes];
        _notes.Clear();
        return notes;
    }

    /// <summary>Hands the group over or takes it back. Only on the main thread, because it can add hooks.</summary>
    /// <param name="isReplaced">Only the mod's AI stays away, see <see cref="ChoicePolicy.Replaces"/>. Counts when it is blocked.</param>
    /// <returns>False when it did not work. Then the mod has the group as before, and <see cref="Problem"/> says why.</returns>
    public bool SetBlocked(BossGroup group, bool blocked, bool isReplaced = false)
    {
        isReplaced &= blocked;
        if (!Present || blocked == _blocked.Contains(group) && isReplaced == _replaced.Contains(group))
            return true;
        // From blocked to replaced or back, it starts anew.
        if (_blocked.Contains(group))
            Release(group);
        if (!blocked)
            return true;
        if (Problem != null)
            return false;
        try
        {
            // The hooks first. They let everything through until the group is on the list.
            if (_hooks.Count == 0)
            {
                // A server draws and plays nothing, and some of what these methods use is not even there.
                foreach (var hook in Main.dedServ ? Install() : Install().Concat(InstallLooks()))
                {
                    if (hook != null)
                        _hooks.Add(hook);
                }
            }
            Block(group);
            _blocked.Add(group);
            if (isReplaced)
                _replaced.Add(group);
            RefreshTypes();
            return true;
        }
        catch (Exception e)
        {
            Problem = $"{Owner}: {e.GetType().Name}: {e.Message}";
            Release(group);
            return false;
        }
    }

    /// <summary>The mod gets everything back. Works on any thread. The hooks stay until <see cref="RemoveIdleHooks"/>, but do nothing.</summary>
    public void RestoreAll()
    {
        foreach (var group in _blocked.ToArray())
            Release(group);
    }

    /// <summary>
    /// Only when no other thread can be in a hooked method: on the main thread, or while mods are unloaded. Otherwise MonoMod
    /// can crash the process.
    /// </summary>
    public void RemoveIdleHooks()
    {
        if (_blocked.Count > 0)
            return;
        foreach (var hook in _hooks)
            hook.Dispose();
        _hooks.Clear();
    }

    void Release(BossGroup group)
    {
        _blocked.Remove(group);
        _replaced.Remove(group);
        RefreshTypes();
        // Two groups can have a type in common. Then it stays until the second one is given back.
        Unblock(group with { NpcTypes = [.. group.FollowingTypes.Where(type => !IsBlocked(type))], Callers = [] });
    }

    void RefreshTypes() => _handed = new Handed(_blocked, _replaced);

    protected bool IsBlocked(int npcType) => _handed.Npcs.Contains(npcType);

    /// <summary>It is blocked, but only the mod's AI has to stay away.</summary>
    protected bool IsReplaced(int npcType) => _handed.Replaced.Contains(npcType);

    /// <summary>One of <see cref="BossGroup.CalmedProjectiles"/> of a blocked boss.</summary>
    protected bool IsBlockedProjectile(int type) => _handed.Projectiles.Contains(type);

    /// <summary>One of <see cref="BossGroup.HitProjectiles"/> of a blocked boss.</summary>
    protected bool IsBlockedHit(int type) => _handed.Hits.Contains(type);

    /// <summary>The boss with this key is blocked, whether it is here or not.</summary>
    /// <param name="head">The type of the boss itself.</param>
    protected bool IsBlocked(string key, out int head) => _handed.Heads.TryGetValue(key, out head);

    /// <summary>The boss with this key is blocked, and it is here.</summary>
    protected bool IsInBlockedFight(string key) => IsBlocked(key, out int head) && NPC.AnyNPCs(head);

    /// <summary>Hooks a method that only some bosses need. When it is null, <see cref="SetProblemWith"/> has kept them on Auto.</summary>
    protected static IDisposable IfFound(MethodInfo method, Delegate hook) => method == null ? null : new Hook(method, hook);

    /// <summary>Hooks a method that a choice can do without.</summary>
    /// <param name="method">Null when the mod no longer has it.</param>
    protected IDisposable Optional(MethodInfo method, Delegate hook) => Attempt(method, () => new Hook(method, hook));

    /// <param name="hook">Adds the hook. When it throws, the choice does without.</param>
    protected IDisposable Attempt(MethodInfo method, Func<IDisposable> hook)
    {
        if (method == null)
            return null;
        try
        {
            return hook();
        }
        catch (Exception e)
        {
            Note($"{method.DeclaringType?.Name}.{method.Name}: {e.Message}");
            return null;
        }
    }

    /// <summary>The same for methods that only make sense together: all of them or none.</summary>
    protected IDisposable[] OptionalTogether(params (MethodInfo Method, Func<IDisposable> Hook)[] pairs)
    {
        if (Array.Exists(pairs, pair => pair.Method == null))
            return [];
        var hooks = Array.ConvertAll(pairs, pair => Attempt(pair.Method, pair.Hook));
        if (!Array.Exists(hooks, hook => hook == null))
            return hooks;
        foreach (var hook in hooks)
            hook?.Dispose();
        return [];
    }

    /// <summary>
    /// Wherever this method asks for the mode, it now hears no for what is blocked. The rest of it stays as it is, and so does
    /// the mode itself.
    /// </summary>
    /// <param name="mode">A static field, or the getter of a static property.</param>
    /// <param name="argument">The number of the argument that tells what it is about. 0 is the object itself, or the first of a static method.</param>
    protected static ILHook WithoutMode<T>(MethodInfo method, MemberInfo mode, int argument, Func<T, bool> isBlocked) => AfterMode(method, mode, cursor =>
    {
        cursor.Emit(OpCodes.Ldarg, argument);
        cursor.EmitDelegate((bool on, T subject) => on && !isBlocked(subject));
    });

    /// <summary>The same for a method that is about one boss only. It may have no argument at all.</summary>
    protected static ILHook WithoutMode(MethodInfo method, MemberInfo mode, Func<bool> isBlocked) => AfterMode(method, mode, cursor => cursor.EmitDelegate((bool on) => on && !isBlocked()));

    static ILHook AfterMode(MethodInfo method, MemberInfo mode, Action<ILCursor> change) => new(method, il =>
    {
        var cursor = new ILCursor(il);
        while (cursor.TryGotoNext(MoveType.After, code => mode is FieldInfo ? code.MatchLdsfld(mode.DeclaringType, mode.Name) : code.MatchCall(mode.DeclaringType, mode.Name)))
            change(cursor);
    });

    /// <summary>
    /// What the method does without anybody's detours and edits: a copy of the code in its mod. For a blocked boss, a hook on
    /// the method itself calls this in place of another mod's detour. A hook on that detour is not enough: the runtime builds a
    /// short one into its caller, and then nothing goes through the detour's own code any more.
    /// </summary>
    /// <typeparam name="T">Takes what the method takes, with object for a class that we cannot name.</typeparam>
    protected static T OwnCode<T>(MethodInfo method) where T : Delegate
    {
        Type[] types = [.. method.IsStatic ? Type.EmptyTypes : [method.DeclaringType], .. method.GetParameters().Select(parameter => parameter.ParameterType)];
        using var copy = new DynamicMethodDefinition(method);
        var code = copy.Generate().CreateDelegate(Expression.GetDelegateType([.. types, method.ReturnType]));
        var parameters = typeof(T).GetMethod("Invoke").GetParameters().Select(parameter => Expression.Parameter(parameter.ParameterType)).ToArray();
        return Expression.Lambda<T>(Expression.Invoke(Expression.Constant(code), types.Select((type, i) => Expression.Convert(parameters[i], type))), parameters).Compile();
    }

    /// <summary>For constructors: something that a choice can do without is missing.</summary>
    /// <param name="missing">Null is nothing.</param>
    protected void Note(string missing)
    {
        if (missing != null)
            _notes.Add(missing);
    }

    /// <summary>For constructors: something is missing that only matters for one boss.</summary>
    /// <param name="missing">Null is nothing.</param>
    protected void SetProblemWith(string key, string missing)
    {
        if (missing != null)
            _problemWith[key] = missing;
    }

    /// <summary>For constructors: looks for everything the mod must have.</summary>
    /// <param name="find">Returns what is missing, or null.</param>
    protected void Look(Func<string> find)
    {
        if (!Present)
            return;
        try
        {
            Problem = find();
        }
        catch (Exception e)
        {
            Problem = $"{Owner}: {e.GetType().Name}: {e.Message}";
        }
        _isUnknown = Problem != null;
    }

    /// <summary>The mod has an AI for this type of NPC now. Only Infernum is asked.</summary>
    public virtual bool HasAI(int npcType) => false;

    /// <summary>Its AI is in use, and a boss that only waits in the world may be taken out of it. Only Infernum has such bosses.</summary>
    public virtual bool LetsWaitingLeave => false;

    /// <summary>We have just taken this one out of the world.</summary>
    public virtual void HasLeft(NPC npc) { }

    /// <summary>The mode that brings the mod's AI is on in this world.</summary>
    protected abstract bool IsModeActive();

    /// <summary>Adds the hooks, one with each step.</summary>
    protected abstract IEnumerable<IDisposable> Install();

    /// <summary>The same for what only draws, plays or writes something for the player at this computer.</summary>
    protected virtual IEnumerable<IDisposable> InstallLooks() => [];

    protected abstract void Block(BossGroup group);

    /// <summary>Also has to work when <see cref="Block"/> stopped halfway or never ran.</summary>
    protected abstract void Unblock(BossGroup group);
}
