namespace Umpire.Architecture;

using System.Collections;

internal sealed class ReadOnlyTagSet<T>(IReadOnlyList<T> tags) : IReadOnlyTagSet<T> where T : ITag {
    public int Count => tags.Count;

    public bool Has<TKey>() where TKey : ITag => TagReads.Has<TKey>((IEnumerable<ITag>)tags);

    public bool Has(ITag tag) => TagReads.Has((IEnumerable<ITag>)tags, tag);

    public IReadOnlyList<TKey> All<TKey>() where TKey : ITag => TagReads.All<TKey>((IEnumerable<ITag>)tags);

    public TKey? Find<TKey>() where TKey : ITag => TagReads.Find<TKey>((IEnumerable<ITag>)tags);

    public IEnumerator<T> GetEnumerator() => tags.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
