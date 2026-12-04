namespace Umpire.Architecture;

public sealed class Match {
    internal Match(Part part, Type taken, bool isReverse) {
        Part = part;
        Taken = taken;
        IsReverse = isReverse;
    }

    internal Part Part { get; }
    internal Type Taken { get; }
    internal bool IsReverse { get; }
    internal Type? Group { get; set; }

    public override string ToString() =>
        $"{Part.Name} {(IsReverse ? "is taken by" : "takes")} {Concept.Display(Taken)}{(Group is null ? "" : $" in same {Concept.Display(Group)}")}";
}
