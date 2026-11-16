namespace Wrench;

// Implemented by Wrench.Host; kept internal so mods only see ModInstance and friends.

internal enum LogLevel
{
    Trace,
    Debug,
    Info,
    Warn,
    Error,
}

internal interface IModHost
{
    IDisposable RegisterLuaEvent(ModInstance mod, string eventName, Action<LuaEventArgs> handler);

    void Log(ModInstance mod, LogLevel level, string message, Exception? exception);
}

internal interface ILuaHost
{
    object? GetGlobal(string name);

    void SetGlobal(ModInstance mod, string name, object? value);

    object? Index(GameObject target, object key);

    void SetIndex(ModInstance? mod, GameObject target, object key, object? value);

    bool IsTable(GameObject target);

    object?[] Call(ModInstance? mod, object function, object?[] args);

    object?[] CallMethod(ModInstance? mod, GameObject target, string method, object?[] args);

    GameObject NewTable();

    GameObject CreateFunction(ModInstance mod, Delegate function);
}

internal static class LuaHost
{
    public static ILuaHost? Instance { get; set; }
}

internal interface IGameObjectScope
{
    bool IsActive { get; }

    int ThreadId { get; }

    string GetTypeName(nint handle);

    string Describe(nint handle);
}
