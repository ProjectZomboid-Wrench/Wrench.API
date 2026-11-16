namespace Wrench;

/// <summary>A Lua error raised by code called through <see cref="LuaApi"/> or <see cref="GameObject"/>.</summary>
public sealed class LuaException(string message) : Exception(message);
