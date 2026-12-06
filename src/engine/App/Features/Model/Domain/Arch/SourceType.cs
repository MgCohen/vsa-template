namespace Umpire.CheckModel.Arch;

using Umpire.Architecture;

public sealed record SourceType(ArchType Type, IReadOnlyList<string> Files) {
    public TypeRef Ref => Type.Ref;

    public string File => Files.Count > 0 ? Files[0] : "";

    public bool Mentions(TypeRef target) => Type.Relations.Any(r => r.Target == target);
}
