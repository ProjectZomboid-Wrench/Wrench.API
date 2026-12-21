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

    IDisposable RegisterLuaEventBatch(ModInstance mod, string eventName, Action<LuaEventBatch> handler);

    void Log(ModInstance mod, LogLevel level, string message, Exception? exception);
}

internal interface ILuaHost
{
    /// <summary>The mod whose code is running in the current Lua call or event handler, if any.</summary>
    ModInstance? CurrentMod { get; }

    object? GetGlobal(string name);

    void SetGlobal(ModInstance? mod, string name, object? value);

    object? Index(GameObject target, object key);

    void SetIndex(ModInstance? mod, GameObject target, object key, object? value);

    bool IsTable(GameObject target);

    object?[] Call(ModInstance? mod, object function, object?[] args);

    object?[] CallMethod(ModInstance? mod, GameObject target, string method, object?[] args);

    /// <summary>
    /// <c>table.function(args...)</c> on a global table, looked up and called in one host call. When
    /// <paramref name="optional"/>, a nil function returns no results instead of throwing.
    /// </summary>
    object?[] CallStatic(ModInstance? mod, string table, string function, object?[] args, bool optional = false);

    /// <summary><c>table:method(args...)</c> on a global table, looked up and called in one host call.</summary>
    object?[] CallStaticMethod(ModInstance? mod, string table, string method, object?[] args);

    /// <summary><c>name(args...)</c> for a global function, looked up and called in one host call.</summary>
    object?[] CallGlobal(ModInstance? mod, string name, object?[] args);

    /// <summary><c>table.field</c> on a global table.</summary>
    object? GetStatic(string table, string field);

    /// <summary>The length of a Java <c>Object[]</c>, such as a batch's events or a <see cref="GameObjectBatch"/>.</summary>
    int ArrayLength(GameObject array);

    /// <summary>Element <paramref name="index"/> of a Java <c>Object[]</c> holding only game objects or nil.</summary>
    GameObject? ArrayObject(GameObject array, int index);

    /// <summary>The arguments of firing <paramref name="index"/> of an event batch.</summary>
    object?[] BatchEventArgs(GameObject events, int index);

    /// <summary>Argument <paramref name="position"/> of every firing of an event batch, as a Java <c>Object[]</c>.</summary>
    GameObject BatchColumn(GameObject events, int position);

    /// <summary>The targets for which <c>target:method(args...)</c> is truthy, as a Java <c>Object[]</c>, in one host call.</summary>
    GameObject Filter(ModInstance? mod, GameObject targets, string method, object?[] args);

    GameObject NewTable();

    GameObject CreateFunction(ModInstance? mod, Delegate function);

    GameObject Keep(GameObject target);

    GameObject KeepWrapped(GameObject target);

    bool SameObject(GameObject a, GameObject b);

    int IdentityHash(GameObject target);
}

internal static class LuaHost
{
    public static ILuaHost? Instance { get; set; }

    public static ILuaHost Required => Instance ?? throw new InvalidOperationException("Wrench.Host isn't running");
}

/// <summary>A typed view of a game object (wrappers, Lua sequences); passed to Lua as the object itself.</summary>
internal interface IGameObjectView
{
    GameObject View { get; }
}

/// <summary>Marks the scope of <see cref="GameObject.Keep"/> copies, which expire by being disposed.</summary>
internal interface IKeptScope : IGameObjectScope;

internal interface IGameObjectScope
{
    bool IsActive { get; }

    int ThreadId { get; }

    /// <summary>Where the scope's objects came from, for error messages: "the OnGameStart handler".</summary>
    string Origin { get; }

    string GetTypeName(nint handle);

    string Describe(nint handle);

    void Release(nint handle);
}
