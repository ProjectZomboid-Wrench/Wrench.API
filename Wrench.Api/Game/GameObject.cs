using System.Dynamic;

namespace Wrench;

/// <summary>
/// A Java object or Lua table from the game. It is only valid during the handler or Lua call that produced it, and
/// on that thread; copy out what you need instead of storing it.
/// </summary>
/// <remarks>
/// Usable through <c>dynamic</c> the way Lua uses it: <c>player.getStats()</c> calls a method on a Java object
/// (Lua's <c>player:getStats()</c>), <c>ArrayList.@new()</c> calls a function stored in a table (Lua's
/// <c>ArrayList.new()</c>), and <c>sandbox.Zombies = 1</c> sets a field. Real members such as <see cref="Call"/>
/// take precedence over dynamic ones, so use <see cref="Call"/> or the indexer for names that clash.
/// </remarks>
public sealed class GameObject : DynamicObject
{
    private readonly IGameObjectScope _scope;
    private readonly nint _handle;

    internal GameObject(IGameObjectScope scope, nint handle)
    {
        _scope = scope;
        _handle = handle;
    }

    /// <summary>False once the handler that received this object has returned.</summary>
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

    /// <summary>True for Lua tables, whose function fields are called without a self argument.</summary>
    public bool IsTable => Host.IsTable(this);

    /// <summary>Lua indexing, <c>obj[key]</c>, including metatables.</summary>
    public dynamic? this[object key]
    {
        get => Host.Index(this, key);
        set => Host.SetIndex(null, this, key, value);
    }

    /// <summary>Calls a method with this object as self, like Lua's <c>obj:method(args)</c>; returns the first result.</summary>
    public dynamic? Call(string method, params object?[] args) => LuaApi.First(Host.CallMethod(null, this, method, args));

    /// <summary>Calls this object as a function; returns the first result.</summary>
    public dynamic? Invoke(params object?[] args) => LuaApi.First(Host.Call(null, this, args));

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
        args ??= [];
        if (IsTable)
        {
            var function = this[binder.Name] ?? throw new LuaException($"attempted to call field '{binder.Name}' (a nil value)");
            result = LuaApi.First(Host.Call(null, function, args));
        }
        else
        {
            result = Call(binder.Name, args);
        }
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
            throw new ObjectDisposedException(nameof(GameObject),
                "Game objects are only valid during the event handler that received them.");
        if (Environment.CurrentManagedThreadId != _scope.ThreadId)
            throw new InvalidOperationException("Game objects can only be used on the thread that received them.");
    }

    private static ILuaHost Host => LuaHost.Instance ?? throw new InvalidOperationException("Wrench.Host isn't running");
}
