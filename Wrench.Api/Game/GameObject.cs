namespace Wrench;

/// <summary>
/// A game object passed to an event handler. It is only valid during that handler and on the thread that ran it;
/// copy out what you need instead of storing it.
/// </summary>
public sealed class GameObject
{
    private readonly IGameObjectScope _scope;
    private readonly nint _handle;

    internal GameObject(IGameObjectScope scope, nint handle)
    {
        _scope = scope;
        _handle = handle;
    }

    /// <summary>False once the handler that received this object has returned.</summary>
    public bool IsValid => _scope.IsActive;

    /// <summary>The Java class name, e.g. <c>zombie.characters.IsoPlayer</c>.</summary>
    public string TypeName
    {
        get
        {
            EnsureUsable();
            return _scope.GetTypeName(_handle);
        }
    }

    /// <summary>The object's Java <c>toString()</c>, or a placeholder once it is no longer valid.</summary>
    public override string ToString()
    {
        if (!_scope.IsActive || Environment.CurrentManagedThreadId != _scope.ThreadId)
            return "<expired GameObject>";
        return _scope.Describe(_handle);
    }

    private void EnsureUsable()
    {
        if (!_scope.IsActive)
            throw new ObjectDisposedException(nameof(GameObject),
                "Game objects are only valid during the event handler that received them.");
        if (Environment.CurrentManagedThreadId != _scope.ThreadId)
            throw new InvalidOperationException("Game objects can only be used on the thread that received them.");
    }
}
