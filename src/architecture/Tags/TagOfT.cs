namespace Umpire.Architecture;

public abstract record Tag<TFamily> : Tag where TFamily : Tag<TFamily> {
    public static TagSet<TFamily> operator &(Tag<TFamily> a, Tag<TFamily> b) =>
        new TagSet<TFamily>().Add((TFamily)a).Add((TFamily)b);
}
