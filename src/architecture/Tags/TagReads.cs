namespace Umpire.Architecture;

internal static class TagReads {
    public static bool Has<TKey>(IEnumerable<ITag> tags) where TKey : ITag => tags.Any(tag => tag is TKey);

    public static bool Has(IEnumerable<ITag> tags, ITag tag) => tags.Any(own => TagEquality.Same(own, tag));

    public static IReadOnlyList<TKey> All<TKey>(IEnumerable<ITag> tags) where TKey : ITag => [.. tags.OfType<TKey>()];

    public static TKey? Find<TKey>(IEnumerable<ITag> tags) where TKey : ITag => tags.OfType<TKey>().FirstOrDefault();
}
