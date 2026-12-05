namespace Umpire.Architecture;

public sealed record TagRead<T>(TagSet<T> Tags, IReadOnlyList<TagReadError> Errors) where T : ITag;
