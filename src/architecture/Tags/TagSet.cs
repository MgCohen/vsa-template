namespace Umpire.Architecture;

using System.Collections;

public sealed class TagSet<T> : IReadOnlyTagSet<T> where T : ITag {
    readonly List<T> tags = [];

    public TagSet(TagSet<T>? tags = null) {
        if (tags is not null) {
            this.tags.AddRange(tags);
        }
    }

    public int Count => tags.Count;

    public static TagSet<T> operator &(TagSet<T> set, T tag) => new TagSet<T>(set).Add(tag);

    public static implicit operator TagSet<T>(T tag) => new TagSet<T>().Add(tag);

    public static explicit operator TagSet<T>(TagSet<Tag> set) {
        var typed = new TagSet<T>();
        foreach (var tag in set) {
            typed.Add(tag is T own ? own : throw NotOf(tag));
        }
        return typed;
    }

    public TagSet<T> Add(T tag) {
        if (!Has(tag)) {
            tags.Add(tag);
        }
        return this;
    }

    public TagSet<T> Remove<TKey>() where TKey : ITag {
        tags.RemoveAll(tag => tag is TKey);
        return this;
    }

    public bool Has<TKey>() where TKey : ITag => TagReads.Has<TKey>((IEnumerable<ITag>)tags);

    public bool Has(ITag tag) => TagReads.Has((IEnumerable<ITag>)tags, tag);

    public IReadOnlyList<TKey> All<TKey>() where TKey : ITag => TagReads.All<TKey>((IEnumerable<ITag>)tags);

    public TKey? Find<TKey>() where TKey : ITag => TagReads.Find<TKey>((IEnumerable<ITag>)tags);

    public IReadOnlyTagSet<T> ToReadOnly() => new ReadOnlyTagSet<T>([.. tags]);

    public IEnumerator<T> GetEnumerator() => tags.GetEnumerator();

    static InvalidCastException NotOf(ITag tag) =>
        new($"The tag {tag} is not a {typeof(T).Name}, so a TagSet<{typeof(T).Name}> cannot hold it.");

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
