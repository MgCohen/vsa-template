namespace Umpire.CheckModel;

public abstract record DataTag : Umpire.Architecture.Tag {
    public sealed record Group : DataTag;

    public sealed record Block : DataTag;

    public sealed record BlockPlace : DataTag;

    public sealed record KernelRoot : DataTag;

    public sealed record Other : DataTag;

    public sealed record Reverse : DataTag;

    public sealed record OneKind : DataTag;

    public sealed record RequiredType(int Of) : DataTag;

    public sealed record NotRequiredType(int Of) : DataTag;
}
