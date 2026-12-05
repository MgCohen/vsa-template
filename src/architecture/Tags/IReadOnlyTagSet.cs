namespace Umpire.Architecture;

public interface IReadOnlyTagSet<out T> : IEnumerable<T> where T : ITag {
    int Count { get; }

    bool Has<TKey>() where TKey : ITag;

    bool Has(ITag tag);

    IReadOnlyList<TKey> All<TKey>() where TKey : ITag;

    TKey? Find<TKey>() where TKey : ITag;
}
