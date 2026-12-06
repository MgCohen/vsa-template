namespace Umpire.CheckModel.Arch;

using Umpire.Architecture;

public sealed record Instance(TypeRef Type, Part Part, string Path, IReadOnlyList<string> Files) {
    public string Where => $"{Part.Name} ({Path})";
}
