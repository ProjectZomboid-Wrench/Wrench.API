namespace Wrench;

/// <summary>
/// Access to PZ's Lua state, as Lua mods see it. Only usable on the game thread inside a Lua event handler or a
/// function called from Lua; values it returns are valid for that call only (see <see cref="GameObject"/>).
/// </summary>
/// <remarks>
/// .NET values passed to Lua are converted: numbers become Lua numbers, lists become sequences, string-keyed
/// dictionaries become tables and delegates become functions (via <see cref="Function"/>).
/// </remarks>
public sealed class LuaApi
{
    private readonly ModInstance _mod;

    internal LuaApi(ModInstance mod) => _mod = mod;

    /// <summary>The value of a Lua global, e.g. <c>SandboxVars</c>; null if unset.</summary>
    public dynamic? GetGlobal(string name) => Host.GetGlobal(name);

    public void SetGlobal(string name, object? value) => Host.SetGlobal(_mod, name, value);

    /// <summary>Calls the global function <paramref name="function"/> and returns its first result.</summary>
    public dynamic? Call(string function, params object?[] args) =>
        First(Host.Call(_mod, Host.GetGlobal(function) ?? throw new LuaException($"global '{function}' is nil"), args));

    public GameObject NewTable() => Host.NewTable();

    /// <summary>
    /// Wraps a delegate as a Lua function. Lua arguments bind to its parameters by position, converting numbers as
    /// needed (missing ones become null/default); its return value, if any, goes back to Lua. A single
    /// <c>object?[]</c> parameter receives all arguments.
    /// </summary>
    public GameObject Function(Delegate function)
    {
        ArgumentNullException.ThrowIfNull(function);
        return Host.CreateFunction(_mod, function);
    }

    internal static object? First(object?[] results) => results.Length > 0 ? results[0] : null;

    private static ILuaHost Host => LuaHost.Instance ?? throw new InvalidOperationException("Wrench.Host isn't running");
}
