using System.Diagnostics.CodeAnalysis;
using System.Dynamic;

namespace Wrench;

/// <summary>
/// A Java object or Lua value (table, function) from the game. It is only valid during the handler or Lua call that
/// produced it, and on that thread, unless <see cref="Keep"/> makes a persistent copy.
/// </summary>
/// <remarks>
/// Usable through <c>dynamic</c> the way Lua uses it. Member calls are colon calls, passing the object as self:
/// <c>player.getStats()</c> is Lua's <c>player:getStats()</c> and <c>LuaList.@new()</c> is <c>LuaList:new()</c>. For
/// dot calls (namespaces, static functions) go through <see cref="Dot"/>: <c>ArrayList.Dot.@new()</c> is
/// <c>ArrayList.new()</c>. <c>sandbox.Zombies = 1</c> sets a field, and <c>==</c> compares identity like Lua.
/// Real members such as <see cref="Call"/> take precedence over dynamic ones; use the indexer for names that clash.
/// Lua values come back as <c>dynamic</c> without a nullable annotation; nil is null. Test for nil with <c>is null</c>,
/// which the compiler understands, rather than <c>== null</c>, which on <c>dynamic</c> is a runtime operator call.
/// </remarks>
public sealed class GameObject : DynamicObject, IDisposable
{
    private readonly IGameObjectScope _scope;
    private readonly nint _handle;

    internal GameObject(IGameObjectScope scope, nint handle)
    {
        _scope = scope;
        _handle = handle;
    }

    /// <summary>False once the handler that received this object has returned, or a kept copy is disposed.</summary>
    public bool IsValid => _scope.IsActive;

    /// <summary>The Java class name, e.g. <c>zombie.characters.IsoPlayer</c>.</summary>
    public string TypeName
    {
        get
        {
            EnsureUsable();
            return _scope.GetTypeName(_handle);
        }
    }

    /// <summary>True for Lua tables.</summary>
    public bool IsTable => Host.IsTable(this);

    /// <summary>A view whose member calls are Lua dot calls, without self: <c>ArrayList.Dot.@new()</c>.</summary>
    public dynamic Dot => new DotView(this);

    /// <summary>Lua indexing, <c>obj[key]</c>, including metatables; null for nil.</summary>
    [AllowNull]
    public dynamic this[object key]
    {
        get => Host.Index(this, key)!;
        set => Host.SetIndex(null, this, key, value);
    }

    /// <summary>Calls a method with this object as self, like Lua's <c>obj:method(args)</c>; returns the first result.</summary>
    public dynamic Call(string method, params object?[] args) => LuaApi.First(Host.CallMethod(null, this, method, args))!;

    /// <summary>Calls this object as a function; returns the first result.</summary>
    public dynamic Invoke(params object?[] args) => LuaApi.First(Host.Call(null, this, args))!;

    /// <summary>The values at <c>self[1]</c>, <c>self[2]</c>, … up to the first nil, like Lua's <c>ipairs</c>.</summary>
    public IEnumerable<dynamic> Sequence()
    {
        for (var i = 1; ; i++)
        {
            var value = this[i];
            if (value is null)
                yield break;
            yield return value;
        }
    }

    /// <summary>
    /// A copy that stays valid beyond the current call, until disposed. Still only usable on the game thread from
    /// inside a handler or Lua call.
    /// </summary>
    public GameObject Keep() => Host.Keep(this);

    /// <summary>Releases a <see cref="Keep"/>-ed copy; does nothing for scoped objects.</summary>
    public void Dispose() => _scope.Release(_handle);

    public override bool Equals(object? obj) =>
        obj is GameObject other && (ReferenceEquals(this, other) || Host.SameObject(this, other));

    public override int GetHashCode() => Host.IdentityHash(this);

    public static bool operator ==(GameObject? a, GameObject? b) => a is null ? b is null : a.Equals(b);

    public static bool operator !=(GameObject? a, GameObject? b) => !(a == b);

    /// <summary>The object's Java <c>toString()</c>, or a placeholder once it is no longer valid.</summary>
    public override string ToString()
    {
        if (!_scope.IsActive || Environment.CurrentManagedThreadId != _scope.ThreadId)
            return "<expired GameObject>";
        return _scope.Describe(_handle);
    }

    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        result = this[binder.Name];
        return true;
    }

    public override bool TrySetMember(SetMemberBinder binder, object? value)
    {
        this[binder.Name] = value;
        return true;
    }

    public override bool TryInvokeMember(InvokeMemberBinder binder, object?[]? args, out object? result)
    {
        result = Call(binder.Name, args ?? []);
        return true;
    }

    public override bool TryInvoke(InvokeBinder binder, object?[]? args, out object? result)
    {
        result = Invoke(args ?? []);
        return true;
    }

    public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object? result)
    {
        result = this[indexes[0]];
        return true;
    }

    public override bool TrySetIndex(SetIndexBinder binder, object[] indexes, object? value)
    {
        this[indexes[0]] = value;
        return true;
    }

    internal nint Handle
    {
        get
        {
            EnsureUsable();
            return _handle;
        }
    }

    private void EnsureUsable()
    {
        if (!_scope.IsActive)
            throw Expired(nameof(GameObject));
        if (Environment.CurrentManagedThreadId != _scope.ThreadId)
            throw new InvalidOperationException("Game objects can only be used on the thread that received them.");
    }

    /// <summary>The error for using this object, or a typed view of it named <paramref name="what"/>, after it expired.</summary>
    internal ObjectDisposedException Expired(string what) =>
        new(what, _scope is IKeptScope
            ? $"This {what} is a kept copy that was disposed."
            : $"This {what} came from {_scope.Origin}, which has returned. Game objects and their typed wrappers only live " +
              "for the call that produced them, so one kept in a field or static fails later. Fetch it again where it's " +
              "needed, or hold a Keep() copy and Dispose() it when done.");

    private static ILuaHost Host => LuaHost.Required;

    private sealed class DotView(GameObject target) : DynamicObject
    {
        public override bool TryGetMember(GetMemberBinder binder, out object? result)
        {
            result = target[binder.Name];
            return true;
        }

        public override bool TryInvokeMember(InvokeMemberBinder binder, object?[]? args, out object? result)
        {
            object function = target[binder.Name]
                              ?? throw new LuaException($"attempted to call field '{binder.Name}' (a nil value)");
            result = LuaApi.First(Host.Call(null, function, args ?? []));
            return true;
        }
    }
}
