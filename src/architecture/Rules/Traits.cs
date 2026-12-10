namespace Umpire.Architecture.Traits;

public sealed record Static : Trait {
    internal override string Text => "static";

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => tags.Has<TypeTag.Static>();
}

public sealed record Abstract : Trait {
    internal override string Text => "abstract";

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => tags.Has<TypeTag.Abstract>() && !tags.Has(TypeTag.Kind.Interface);
}

public sealed record Sealed : Trait {
    internal override string Text => "sealed";

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => tags.Has<TypeTag.Sealed>();
}

public sealed record Record : Trait {
    internal override string Text => "record";

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => tags.Has<TypeTag.Record>();
}

public sealed record Struct : Trait {
    internal override string Text => "struct";

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => tags.Has(TypeTag.Kind.Struct);
}

public sealed record Interface : Trait {
    internal override string Text => "interface";

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => tags.Has(TypeTag.Kind.Interface);
}

public sealed record Enum : Trait {
    internal override string Text => "enum";

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => tags.Has(TypeTag.Kind.Enum);
}

public sealed record Delegate : Trait {
    internal override string Text => "delegate";

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => tags.Has(TypeTag.Kind.Delegate);
}

public sealed record Immutable : Trait {
    internal override string Text => "immutable";

    internal override bool ReadsNestedTypes => true;

    internal override bool Fits(IReadOnlyTagSet<TypeTag> tags) => MutableMembers(tags).Count == 0;

    internal override string Miss(IReadOnlyTagSet<TypeTag> tags) => $"it is not immutable ({string.Join(", ", MutableMembers(tags))} can change)";

    static IReadOnlyList<string> MutableMembers(IReadOnlyTagSet<TypeTag> tags) => tags.Find<TypeTag.Mutable>()?.Members ?? [];
}
