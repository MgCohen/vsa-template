namespace Facts.Domain.Shared.Dll;

public sealed record DllMember(string Name, DllMemberKind Kind, DllAccess Access, bool IsImplicit, DllShape? Type) {
    public IReadOnlyList<DllParameter> Parameters { get; init; } = [];
    public IReadOnlyList<TypeName> Implements { get; init; } = [];
}
