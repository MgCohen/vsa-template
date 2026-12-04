namespace Umpire.CheckModel;

public sealed record MatchRule(
    IReadOnlyList<RuleEntry> Subjects, IReadOnlyList<int> Parts, TypeName Taken, IReadOnlyList<int> TakenParts,
    IReadOnlyList<int> GroupParts, TypeName? Group = null, bool IsReverse = false) {
    public override string ToString() =>
        $"{RuleEntry.Text(Subjects)} {(IsReverse ? "is taken by" : "takes")} {Taken.Display}{(Group is null ? "" : $" in same {Group.Display}")}";
}
