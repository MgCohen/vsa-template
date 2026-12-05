namespace Umpire.Architecture;

using System.Collections;

public sealed class TagSet<T> : IReadOnlyTagSet<T> where T : ITag {
    readonly List<T> tags = [];
    readonly TagSetOptions<T> options;

    public TagSet(TagSetOptions<T>? options = null, TagSet<T>? tags = null) {
        this.options = options ?? new TagSetOptions<T>();
        if (tags is null) {
            return;
        }
        foreach (var tag in tags) {
            Add(tag);
        }
    }

    public int Count => tags.Count;

    public static TagSet<T> operator &(TagSet<T> set, T tag) => new TagSet<T>(set.options, set).Add(tag);

    public static implicit operator TagSet<T>(T tag) => new TagSet<T>().Add(tag);

    public static explicit operator TagSet<T>(TagSet<Tag> set) {
        var typed = new TagSet<T>();
        foreach (var tag in set) {
            typed.Add(tag is T own ? own : throw NotOf(tag));
        }
        return typed;
    }

    public TagSet<T> Add(T tag) {
        if (Has(tag)) {
            return this;
        }
        if (options.OnConflict == TagConflict.Replace && options.OneKeyOf(tag) is { } key) {
            tags.RemoveAll(tag => key.IsInstanceOfType(tag));
        }
        tags.Add(tag);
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

    public IReadOnlyList<TagError> Validate() => [
        .. options.Ones.Select(key => new TagError(TagErrorKind.Duplicate, key, Of(key)))
            .Where(error => error.Tags.Count > 1),
        .. options.Lists.Select(list => NotAllowed(list.Key, list.Values))
            .Where(error => error.Tags.Count > 0),
    ];

    public IReadOnlyTagSet<T> ToReadOnly() => new ReadOnlyTagSet<T>([.. tags]);

    public IEnumerator<T> GetEnumerator() => tags.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    static InvalidCastException NotOf(ITag tag) =>
        new($"The tag {tag} is not a {typeof(T).Name}, so a TagSet<{typeof(T).Name}> cannot hold it.");

    IReadOnlyList<ITag> Of(Type key) => [.. tags.Where(tag => key.IsInstanceOfType(tag)).Cast<ITag>()];

    TagError NotAllowed(Type key, IReadOnlyList<ITag> values) =>
        new(TagErrorKind.NotAllowed, key, [.. Of(key).Where(tag => !values.Any(v => TagEquality.Same(tag, v)))]);
}
