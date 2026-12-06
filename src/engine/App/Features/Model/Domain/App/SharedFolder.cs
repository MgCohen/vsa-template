namespace Umpire.CheckModel;

using Umpire.Architecture;

// A type that fits two or more parts in one folder. The definition must give each part a different type.
public sealed record SharedFolder(TypeRef Type, string File, IReadOnlyList<Part> Parts) {
    public string Text => $"{Type.FullName} matches {string.Join(" and ", Parts.Select(p => p.Name))}, which share one folder. "
        + "Give each part a different type.";
}
