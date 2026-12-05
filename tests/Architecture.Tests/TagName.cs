namespace EngineCore.Tests;

internal static class TagName {
    public static T Of<T>(string name) where T : struct =>
        (T)(typeof(T).GetProperty(name) ?? throw new ArgumentException($"{typeof(T).Name} has no value {name}")).GetValue(null)!;

    public static T? OrNull<T>(string? name) where T : struct => name is null ? null : Of<T>(name);
}
