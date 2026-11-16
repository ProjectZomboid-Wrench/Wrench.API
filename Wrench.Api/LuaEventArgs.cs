using System.Globalization;

namespace Wrench;

/// <summary>
/// Arguments of a Lua event. Java strings, numbers and booleans arrive as .NET values (Lua numbers are
/// <see cref="double"/>), <c>nil</c> as null, and anything else as a <see cref="GameObject"/>.
/// </summary>
public sealed class LuaEventArgs
{
    private readonly object?[] _values;

    internal LuaEventArgs(string name, object?[] values)
    {
        Name = name;
        _values = values;
    }

    public string Name { get; }

    public int Count => _values.Length;

    public IReadOnlyList<object?> Values => _values;

    public object? this[int index] => _values[index];

    /// <summary>Returns argument <paramref name="index"/> as <typeparamref name="T"/>, converting between numeric types.</summary>
    public T Get<T>(int index)
    {
        var value = _values[index];
        if (value is T typed)
            return typed;
        var target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        if (value is IConvertible convertible && typeof(IConvertible).IsAssignableFrom(target))
            return (T)convertible.ToType(target, CultureInfo.InvariantCulture);
        throw new InvalidCastException(
            $"Argument {index} of {Name} is {value?.GetType().Name ?? "null"}, not {typeof(T).Name}");
    }
}
