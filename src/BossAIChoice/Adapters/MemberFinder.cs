using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;

namespace BossAIChoice.Adapters;

/// <summary>Looks up members of another mod, and remembers everything that is not there or is not what we expect.</summary>
internal sealed class MemberFinder(Assembly code)
{
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    readonly List<string> _missing = [];

    /// <summary>Null when everything was found.</summary>
    public string Missing => _missing.Count == 0 ? null : $"{code.GetName().Name}: {string.Join(", ", _missing)}";

    public Type Type(string name) => code.GetType(name) ?? Miss<Type>(name);

    // In the methods below, a class that is null is already on the list.

    public MethodInfo Method(Type owner, string name, bool isStatic, Type returns, params Type[] parameters)
    {
        if (owner == null || returns == null)
            return null;
        var method = owner.GetMethod(name, Any, parameters);
        return method != null && method.IsStatic == isStatic && method.ReturnType == returns ? method : Miss<MethodInfo>(owner, name);
    }

    /// <summary>The same, and it must read this static field itself.</summary>
    public MethodInfo MethodThatReads(FieldInfo field, Type owner, string name, bool isStatic, Type returns, params Type[] parameters) =>
        field == null ? null : ThatReads(field, Method(owner, name, isStatic, returns, parameters));

    /// <summary>A method that was found, if it reads this itself.</summary>
    /// <param name="mode">As in <see cref="Reads"/>. When it is null, it is already on the list.</param>
    public MethodInfo ThatReads(MemberInfo mode, MethodInfo method)
    {
        if (mode == null || method == null)
            return null;
        return Reads(mode, method) ? method : Miss<MethodInfo>(method.DeclaringType, $"{method.Name} ({mode.Name})");
    }

    /// <param name="mode">A static field, or the getter of a property. In the same assembly as the method, so its number is what stands in the code.</param>
    public static bool Reads(MemberInfo mode, MethodInfo method)
    {
        byte[] read = [(byte)(mode is FieldInfo ? OpCodes.Ldsfld : mode is MethodInfo { IsStatic: false } ? OpCodes.Callvirt : OpCodes.Call).Value, .. BitConverter.GetBytes(mode.MetadataToken)];
        return method.GetMethodBody()?.GetILAsByteArray().AsSpan().IndexOf(read) >= 0;
    }

    /// <summary>
    /// The mod's own detour of another mod's method. First it gets the original and the object, whose types we cannot name.
    /// </summary>
    /// <param name="parameters">Those after the first two.</param>
    public MethodInfo Detour(Type owner, string name, bool isStatic, Type returns, params Type[] parameters) => OnlyMethod(owner, name, method =>
        method.Name == name && method.IsStatic == isStatic && method.ReturnType == returns
        && method.GetParameters() is { Length: >= 2 } all && all.Skip(2).Select(parameter => parameter.ParameterType).SequenceEqual(parameters));

    /// <summary>For a method with parameters that we cannot name.</summary>
    public MethodInfo OnlyMethod(Type owner, string what, Func<MethodInfo, bool> isIt)
    {
        if (owner == null)
            return null;
        var found = Array.FindAll(owner.GetMethods(Any), method => isIt(method));
        return found.Length == 1 ? found[0] : Miss<MethodInfo>(owner, what);
    }

    /// <summary>Makes a new object with the constructor that takes nothing.</summary>
    public Func<object> New(Type type)
    {
        if (type == null)
            return null;
        return !type.IsAbstract && type.GetConstructor(System.Type.EmptyTypes) is { } constructor
            ? Expression.Lambda<Func<object>>(Expression.New(constructor)).Compile()
            : Miss<Func<object>>(type, "new");
    }

    /// <summary>Reads a static field. It is read anew each time, because the mod can put another object there.</summary>
    public Func<T> StaticField<T>(Type owner, string name)
    {
        if (owner == null)
            return null;
        return owner.GetField(name, Any) is { IsStatic: true } field && field.FieldType.IsAssignableTo(typeof(T))
            ? Expression.Lambda<Func<T>>(Expression.Convert(Expression.Field(null, field), typeof(T))).Compile()
            : Miss<Func<T>>(owner, name);
    }

    public Action<T> StaticFieldSetter<T>(Type owner, string name)
    {
        if (owner == null)
            return null;
        if (owner.GetField(name, Any) is not { IsStatic: true, IsInitOnly: false } field || field.FieldType != typeof(T))
            return Miss<Action<T>>(owner, name);
        var value = Expression.Parameter(typeof(T));
        return Expression.Lambda<Action<T>>(Expression.Assign(Expression.Field(null, field), value), value).Compile();
    }

    /// <summary>Reads a static property, anew each time.</summary>
    public Func<T> StaticProperty<T>(Type owner, string name)
    {
        if (owner == null)
            return null;
        return owner.GetProperty(name, Any)?.GetMethod is { IsStatic: true } getter && getter.ReturnType == typeof(T)
            ? getter.CreateDelegate<Func<T>>()
            : Miss<Func<T>>(owner, name);
    }

    public PropertyInfo InstanceProperty(Type owner, string name, bool settable)
    {
        if (owner == null)
            return null;
        return owner.GetProperty(name, Any) is { GetMethod.IsStatic: false } property && (!settable || property.SetMethod != null)
            ? property
            : Miss<PropertyInfo>(owner, name);
    }

    /// <param name="argument">The class that a handler gets.</param>
    public EventInfo StaticEvent(Type owner, string name, Type argument)
    {
        if (owner == null || argument == null)
            return null;
        return owner.GetEvent(name, Any) is { AddMethod.IsStatic: true, RemoveMethod: not null } found && found.EventHandlerType == typeof(Action<>).MakeGenericType(argument)
            ? found
            : Miss<EventInfo>(owner, name);
    }

    T Miss<T>(Type owner, string name) where T : class => Miss<T>($"{owner.Name}.{name}");

    T Miss<T>(string what) where T : class
    {
        _missing.Add(what);
        return null;
    }
}
