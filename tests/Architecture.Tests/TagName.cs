namespace EngineCore.Tests;

using Umpire.Architecture;

internal static class TagName {
    public static T Of<T>(string name) where T : struct => (T)typeof(T).GetProperty(name)!.GetValue(null)!;

    public static T? OrNull<T>(string? name) where T : struct => name is null ? null : Of<T>(name);
}
