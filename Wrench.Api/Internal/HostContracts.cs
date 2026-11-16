namespace Wrench;

// Implemented by Wrench.Host; kept internal so mods only see ModInstance and friends.

internal enum ModLogLevel
{
    Info,
    Warn,
    Error,
}

internal interface IModHost
{
    IDisposable RegisterLuaEvent(ModInstance mod, string eventName, Action<LuaEventArgs> handler);

    void Log(ModInstance mod, ModLogLevel level, string message, Exception? exception);
}

internal interface IGameObjectScope
{
    bool IsActive { get; }

    int ThreadId { get; }

    string GetTypeName(nint handle);

    string Describe(nint handle);
}
