namespace Umpire.Architecture;

using System.Collections;
using System.Reflection;

internal static class TagEquality {
    public static bool Same(ITag a, ITag b) =>
        a.Equals(b) || (a.GetType() == b.GetType() && Fields(a.GetType()).All(p => Same(p.GetValue(a), p.GetValue(b))));

    static IEnumerable<PropertyInfo> Fields(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0);

    static bool Same(object? a, object? b) => a is IEnumerable left && a is not string && b is IEnumerable right
        ? left.Cast<object?>().SequenceEqual(right.Cast<object?>())
        : Equals(a, b);
}
