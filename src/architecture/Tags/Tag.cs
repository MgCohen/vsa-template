namespace Umpire.Architecture;

public abstract record Tag : ITag {
    public static TagSet<Tag> operator &(Tag a, Tag b) => new TagSet<Tag>().Add(a).Add(b);
}
