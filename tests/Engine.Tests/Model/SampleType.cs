namespace CheckModel.Tests;

using Umpire.CheckModel;

sealed record SampleType(TypeName Name, IReadOnlyList<TypeName> Uses) {
    public TypeName? Base { get; init; }

    public IReadOnlyList<string> Mutable { get; init; } = [];
}
