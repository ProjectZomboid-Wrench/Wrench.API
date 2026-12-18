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
    private readonly ModInstance? _mod;

    internal LuaApi(ModInstance? mod) => _mod = mod;

    internal static LuaApi ForHost { get; } = new(null);

    /// <summary>The value of a Lua global, e.g. <c>SandboxVars</c>; null if unset.</summary>
    public dynamic GetGlobal(string name) => Host.GetGlobal(name)!;

    public void SetGlobal(string name, object? value) => Host.SetGlobal(_mod, name, value);

    /// <summary>Calls the global function <paramref name="function"/> and returns its first result (null for nil).</summary>
    public dynamic Call(string function, params object?[] args) =>
        First(Host.Call(_mod, Host.GetGlobal(function) ?? throw new LuaException($"global '{function}' is nil"), args))!;

    public GameObject NewTable() => Host.NewTable();

    /// <summary>
    /// Wraps a delegate as a Lua function. Lua arguments bind to its parameters by position, converting numbers as
    /// needed (missing ones become null/default); its return value, if any, goes back to Lua. A single
    /// <c>object?[]</c> parameter receives all arguments.
    /// </summary>
    /// <remarks>
    /// The result is a Java-implemented Lua function, not a Lua closure. Lua and most PZ code call it like any other
    /// function, but PZ's <c>Events.*.Add</c> silently ignores non-closures: use
    /// <see cref="ModInstance.RegisterLuaEvent(string, Action)"/> for events instead.
    /// </remarks>
    public GameObject Function(Delegate function)
    {
        ArgumentNullException.ThrowIfNull(function);
        return Host.CreateFunction(_mod, function);
    }

    /// <summary>Replaces <c>table[name]</c> with <paramref name="replacement"/>; Lua code calling it now runs .NET.</summary>
    public void Replace(GameObject table, string name, Delegate replacement)
    {
        ArgumentNullException.ThrowIfNull(table);
        Host.SetIndex(_mod, table, name, Function(replacement));
    }

    /// <summary>
    /// Wraps the function at <c>table[name]</c>: <paramref name="wrapper"/> runs instead, with the call's arguments and
    /// the original function (<see cref="LuaCall.CallOriginal()"/>), and its return value goes back to the caller.
    /// </summary>
    public void Wrap(GameObject table, string name, Func<LuaCall, object?> wrapper)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(wrapper);
        // The host releases the original on the next Lua boot, even if this wrapper never runs.
        var original = Host.Index(table, name) is GameObject function
            ? Host.KeepWrapped(function)
            : null;

        Host.SetIndex(_mod, table, name, Function((object?[] args) => wrapper(new LuaCall(args, original))));
    }

    /// <summary>Replaces a global or a table field such as <c>Tutorial1.lockDoor</c>.</summary>
    public void Replace(string path, Delegate replacement)
    {
        var (table, field) = Resolve(path);
        Replace(table, field, replacement);
    }

    /// <summary>
    /// Sets a function at a dotted path such as <c>"MyMod.OnCreate.MakePlate"</c>, creating any missing tables on the
    /// way. Script callbacks (a craftRecipe's <c>OnCreate = MyMod.OnCreate.MakePlate</c>, <c>OnTest</c> and the like)
    /// look functions up by this path, so this is how a mod implements them in .NET. Call it from
    /// <see cref="ModInstance.PatchLua"/>: a Lua reload discards it.
    /// </summary>
    public void Define(string path, Delegate function)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var segments = path.Split('.');
        if (segments.Length < 2)
            throw new ArgumentException($"'{path}' must name a table field, e.g. \"MyMod.function\"", nameof(path));

        if (Host.GetGlobal(segments[0]) is not GameObject current)
        {
            current = NewTable();
            Host.SetGlobal(_mod, segments[0], current);
        }
        foreach (var segment in segments[1..^1])
        {
            if (Host.Index(current, segment) is not GameObject next)
            {
                next = NewTable();
                Host.SetIndex(_mod, current, segment, next);
            }
            current = next;
        }
        Host.SetIndex(_mod, current, segments[^1], Function(function));
    }

    /// <summary>Wraps a global or a function at a dotted path such as <c>"ISWorldObjectContextMenu.createMenu"</c>.</summary>
    public void Wrap(string path, Func<LuaCall, object?> wrapper)
    {
        var (table, field) = Resolve(path);
        Wrap(table, field, wrapper);
    }

    /// <summary>Lua truthiness: everything except nil and false.</summary>
    public bool Truthy(object? value) => value is not (null or false);

    internal static object? First(object?[] results) => results.Length > 0 ? results[0] : null;

    private static (GameObject Table, string Field) Resolve(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var segments = path.Split('.');

        if (segments.Length == 1)
        {
            var global = Host.GetGlobal("_G") as GameObject ??
                         throw new LuaException("Global environment variable undefined");
            return (global, path);
        }

        var current = Host.GetGlobal(segments[0]) as GameObject
                      ?? throw new LuaException($"global '{segments[0]}' is not a table");
        foreach (var segment in segments[1..^1])
            current = Host.Index(current, segment) as GameObject
                      ?? throw new LuaException($"'{segment}' in '{path}' is not a table");
        return (current, segments[^1]);
    }

    private static ILuaHost Host => LuaHost.Required;
}
