using System.Collections;

namespace Wrench;

/// <summary>
/// Game objects held together on the Java side, so a call can run over all of them in one host call instead of one
/// each. Nil, and values that aren't game objects, read as null. Only valid during the handler or call that made it.
/// </summary>
public sealed class GameObjectBatch : IReadOnlyList<GameObject?>
{
    private readonly GameObject _array;

    internal GameObjectBatch(GameObject array)
    {
        _array = array;
        Count = Host.ArrayLength(array);
    }

    public int Count { get; }

    public GameObject? this[int index] => (uint)index < (uint)Count
        ? Host.ArrayObject(_array, index)
        : throw new ArgumentOutOfRangeException(nameof(index));

    /// <summary>
    /// The objects for which <c>obj:method(args...)</c> returns a truthy value, in order: one call that runs every
    /// check in Java. <paramref name="method"/> is the Java (Lua) method name, as in <c>dynamic</c> calls.
    /// </summary>
    public GameObjectBatch Where(string method, params object?[] args)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        return new GameObjectBatch(Host.Filter(Host.CurrentMod, _array, method, args));
    }

    public IEnumerator<GameObject?> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
            yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static ILuaHost Host => LuaHost.Required;
}
