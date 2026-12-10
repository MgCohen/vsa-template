namespace Umpire.Architecture;

public sealed record Binding(
    SourceType Type, Part Part, IReadOnlyDictionary<string, string> Values, bool FollowsUser = false) {
    public bool FromDll { get; init; }
    public bool External => Part.IsExternal || FromDll;
    public string Path => Values.Aggregate(Part.Path, (path, value) => path.Replace($"{{{value.Key.ToLowerInvariant()}}}", value.Value));
    public string Where => External ? $"{Part.Name} ({Type.Ref.Assembly}.dll)" : $"{Part.Name} ({Path})";
}
