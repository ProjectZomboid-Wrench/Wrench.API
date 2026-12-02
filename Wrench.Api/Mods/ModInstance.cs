namespace Wrench;

/// <summary>
/// Base class for .NET mods. Wrench creates one instance of each non-abstract subclass found in a mod assembly
/// and calls <see cref="OnLoad"/> once.
/// </summary>
public abstract class ModInstance
{
    private IModHost? _host;
    private ModLog? _log;
    private LuaApi? _lua;

    /// <summary>The mod's id: its <c>mod.info</c> id, or for Wrench-local mods the name of its folder.</summary>
    public string Id { get; private set; } = "";

    /// <summary>
    /// False while PZ has the mod disabled. Assemblies can't be unloaded, so a disabled mod stays loaded but its event
    /// handlers and Lua patches don't run until it's enabled again.
    /// </summary>
    public bool IsActive { get; internal set; } = true;

    /// <summary>Log output prefixed with this mod's id.</summary>
    protected ModLog Log => _log ?? throw NotLoaded();

    /// <summary>PZ's Lua state: globals, tables, functions and calls.</summary>
    protected LuaApi Lua => _lua ?? throw NotLoaded();

    /// <summary>Called once after the mod is loaded. Register event handlers here.</summary>
    public abstract void OnLoad();

    /// <summary>Runs <paramref name="handler"/> whenever the Lua event <paramref name="eventName"/> fires.</summary>
    /// <returns>Dispose to stop receiving the event.</returns>
    protected IDisposable RegisterLuaEvent(string eventName, Action handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return RegisterLuaEvent(eventName, _ => handler());
    }

    /// <summary>Runs <paramref name="handler"/> with the event's arguments whenever <paramref name="eventName"/> fires.</summary>
    /// <returns>Dispose to stop receiving the event.</returns>
    protected IDisposable RegisterLuaEvent(string eventName, Action<LuaEventArgs> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);
        ArgumentNullException.ThrowIfNull(handler);
        return (_host ?? throw NotLoaded()).RegisterLuaEvent(this, eventName, handler);
    }

    /// <summary>
    /// Runs <paramref name="handler"/> once per batch of <paramref name="eventName"/>: every firing inside one batch
    /// boundary (for <c>LoadGridsquare</c>, one chunk's squares), after their Lua callbacks and before the boundary
    /// returns. Events without a boundary, or fired outside one, arrive as batches of one. Use it for events that fire
    /// in floods, with <see cref="LuaEventBatch.Argument"/> and <see cref="GameObjectBatch.Where"/> doing the work in Java.
    /// </summary>
    /// <returns>Dispose to stop receiving the event.</returns>
    protected IDisposable RegisterLuaEventBatch(string eventName, Action<LuaEventBatch> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);
        ArgumentNullException.ThrowIfNull(handler);
        return (_host ?? throw NotLoaded()).RegisterLuaEventBatch(this, eventName, handler);
    }

    /// <summary>
    /// Runs <paramref name="patch"/> whenever PZ (re)loads its Lua scripts, which discards earlier changes to Lua
    /// globals. Use it to replace or wrap Lua functions; call it from <see cref="OnLoad"/>.
    /// </summary>
    protected IDisposable PatchLua(Action patch) => RegisterLuaEvent(LuaEvents.OnGameBoot, patch);

    internal IModHost Host => _host ?? throw NotLoaded();

    internal void Initialize(IModHost host, string id)
    {
        _host = host;
        Id = id;
        _log = new ModLog(host, this);
        _lua = new LuaApi(this);
    }

    private static InvalidOperationException NotLoaded() =>
        new("The mod hasn't been loaded by Wrench yet; use OnLoad rather than the constructor.");
}
