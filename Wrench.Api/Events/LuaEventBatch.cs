namespace Wrench;

/// <summary>
/// Every firing of a Lua event inside one batch boundary (for <c>LoadGridsquare</c>, one chunk's squares), delivered
/// in one call after the events' Lua callbacks. Like a <see cref="GameObject"/>, it is only valid during the handler.
/// </summary>
public sealed class LuaEventBatch
{
    private readonly GameObject _events;

    internal LuaEventBatch(string name, GameObject events)
    {
        Name = name;
        _events = events;
        Count = Host.ArrayLength(events);
    }

    public string Name { get; }

    /// <summary>How many times the event fired.</summary>
    public int Count { get; }

    /// <summary>The arguments of firing <paramref name="index"/>; prefer <see cref="Argument"/> for work over every firing.</summary>
    public LuaEventArgs this[int index] => new(Name, Host.BatchEventArgs(_events, index));

    /// <summary>Argument <paramref name="position"/> of every firing, in order, for bulk calls that run in Java.</summary>
    public GameObjectBatch Argument(int position) => new(Host.BatchColumn(_events, position));

    private static ILuaHost Host => LuaHost.Required;
}
