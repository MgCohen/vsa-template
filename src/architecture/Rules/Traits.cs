namespace Umpire.Architecture.Traits;

public sealed record Static : Trait {
    internal override TraitTerm Terms => TagTerm.Of<TypeTag.Static>();
}

public sealed record Abstract : Trait {
    internal override TraitTerm Terms => AllOfTerm.ClassWith<TypeTag.Abstract>();
}

public sealed record Sealed : Trait {
    internal override TraitTerm Terms => AllOfTerm.ClassWith<TypeTag.Sealed>();
}

public sealed record Record : Trait {
    internal override TraitTerm Terms => TagTerm.Of<TypeTag.Record>();
}

public sealed record Struct : Trait {
    internal override TraitTerm Terms => TagTerm.Of(TypeTag.Kind.Struct);
}

public sealed record Interface : Trait {
    internal override TraitTerm Terms => TagTerm.Of(TypeTag.Kind.Interface);
}

public sealed record Enum : Trait {
    internal override TraitTerm Terms => TagTerm.Of(TypeTag.Kind.Enum);
}

public sealed record Delegate : Trait {
    internal override TraitTerm Terms => TagTerm.Of(TypeTag.Kind.Delegate);
}

public sealed record Immutable : Trait {
    internal override TraitTerm Terms => new NotTerm(TagTerm.Of<TypeTag.Mutable>());
}
