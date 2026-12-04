namespace Umpire.CheckModel;

sealed record PairCondition(IReadOnlyList<DataNode> Same, IReadOnlyList<DataNode> Other) {
    public static PairCondition Always { get; } = new([], []);

    public PairCondition AndSame(DataNode group) => Same.Contains(group) ? this : this with { Same = [.. Same, group] };

    public PairCondition AndOther(DataNode group) => this with { Other = [.. Other, group] };
}
