namespace Umpire.CheckModel.Export;

using Api = Umpire.Architecture;

public static class TraitExport {
    public static Trait Of(Api.Trait trait) => trait switch {
        Api.Traits.Static => TagTrait.Of<Api.TypeTag.Static>(),
        Api.Traits.Abstract => OfAClass(TagTrait.Of<Api.TypeTag.Abstract>()),
        Api.Traits.Sealed => OfAClass(TagTrait.Of<Api.TypeTag.Sealed>()),
        Api.Traits.Record => TagTrait.Of<Api.TypeTag.Record>(),
        Api.Traits.Struct => TagTrait.Of(Api.TypeTag.Kind.Struct),
        Api.Traits.Interface => TagTrait.Of(Api.TypeTag.Kind.Interface),
        Api.Traits.Enum => TagTrait.Of(Api.TypeTag.Kind.Enum),
        Api.Traits.Delegate => TagTrait.Of(Api.TypeTag.Kind.Delegate),
        Api.Traits.Immutable => new NotTrait(TagTrait.Of<Api.TypeTag.Mutable>()),
        Api.AnyOf any => new AnyOfTrait([Of(any.Left), Of(any.Right)]),
        Api.AllOf all => new AllOfTrait([Of(all.Left), Of(all.Right)]),
        Api.Not not => new NotTrait(Of(not.Trait)),
        _ => throw new NotSupportedException(
            $"The trait {trait.GetType().FullName} has no form as data. Add it to TraitExport."),
    };

    static AllOfTrait OfAClass(TagTrait kind) => new([kind, TagTrait.Of(Api.TypeTag.Kind.Class)]);
}
