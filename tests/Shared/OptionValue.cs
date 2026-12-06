namespace Tests.Shared;

public static class OptionValue {
    public static T Of<T>(string name) => (T)typeof(T).GetProperty(name)!.GetValue(null)!;

    public static T? OrNull<T>(string? name) where T : class => name is null ? null : Of<T>(name);
}
