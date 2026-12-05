namespace Umpire.Architecture;

public sealed record TagSetOptions<T> where T : ITag {
    public TagConflict OnConflict { get; init; } = TagConflict.Error;

    internal IReadOnlyList<Type> Ones { get; private init; } = [];

    internal IReadOnlyList<TagList> Lists { get; private init; } = [];

    public TagSetOptions<T> One<TKey>() where TKey : T => this with { Ones = [.. Ones, typeof(TKey)] };

    public TagSetOptions<T> Only<TKey>(params TKey[] values) where TKey : T =>
        this with { Lists = [.. Lists, new TagList(typeof(TKey), [.. values.Cast<ITag>()])] };

    internal Type? OneKeyOf(ITag tag) => Ones.FirstOrDefault(key => key.IsInstanceOfType(tag));

    internal sealed record TagList(Type Key, IReadOnlyList<ITag> Values);
}
