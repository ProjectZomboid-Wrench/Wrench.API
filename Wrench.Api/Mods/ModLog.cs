namespace Wrench;

/// <summary>Log output for a mod, prefixed with its id.</summary>
public sealed class ModLog
{
    private readonly IModHost _host;
    private readonly ModInstance _mod;

    internal ModLog(IModHost host, ModInstance mod)
    {
        _host = host;
        _mod = mod;
    }

    public void Debug(string message) => _host.Log(_mod, LogLevel.Debug, message, null);

    public void Info(string message) => _host.Log(_mod, LogLevel.Info, message, null);

    public void Warn(string message, Exception? exception = null) => _host.Log(_mod, LogLevel.Warn, message, exception);

    public void Error(string message, Exception? exception = null) => _host.Log(_mod, LogLevel.Error, message, exception);
}
