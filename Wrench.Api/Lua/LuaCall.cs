namespace Wrench;

/// <summary>A call into a function wrapped with <see cref="LuaApi.Wrap(string, Func{LuaCall, object})"/>.</summary>
public sealed class LuaCall
{
    private readonly object?[] _args;
    private readonly GameObject? _original;

    internal LuaCall(object?[] args, GameObject? original)
    {
        _args = args;
        _original = original;
    }

    /// <summary>The arguments Lua passed, converted as for event arguments.</summary>
    public IReadOnlyList<object?> Args => _args;

    /// <summary>Calls the wrapped function with the same arguments and returns its first result.</summary>
    public dynamic CallOriginal() => CallOriginal(_args);

    /// <summary>Calls the wrapped function with <paramref name="args"/> and returns its first result.</summary>
    public dynamic CallOriginal(params object?[] args)
    {
        if (_original is null)
            throw new LuaException("the wrapped function was nil");
        return LuaApi.First(LuaHost.Required.Call(null, _original, args))!;
    }
}
