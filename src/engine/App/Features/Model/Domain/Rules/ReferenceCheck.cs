namespace Umpire.CheckModel;

public static class ReferenceCheck {
    const string RootType = "System.Object";

    internal static IEnumerable<IGrouping<TypeName, AppReference>> Uses(AppType type) => type.References
        .Concat(Implied(type.Content).Select(name =>
            new AppReference(type.File, new ReferenceFact(name, ReferenceKind.Interface, type.Line, type.Column))))
        .GroupBy(r => r.Fact.Target);

    public static IEnumerable<TypeName> TargetsOf(AppType type) => type.References.Select(r => r.Fact.Target)
        .Concat(type.Content.BaseArguments)
        .Concat(type.Content.AllInterfaces.SelectMany(i => i.Types))
        .Concat(type.Content.Base?.Types ?? [])
        .Concat(type.Content.Members.SelectMany(m => Exposure.TypesOf(m).Concat(m.Implements)))
        .Distinct();

    internal static IEnumerable<TypeName> Implied(TypeContent content) => content.AllInterfaces.SelectMany(i => i.Types.Take(1))
        .Concat(RootRecord(content))
        .Concat(content.Members.Where(m => m.IsImplicit).SelectMany(Exposure.TypesOf));

    static IEnumerable<TypeName> RootRecord(TypeContent content) => content is { IsRecord: true, Base: not null }
        ? content.Bases.TakeWhile(b => b.FullName != RootType).Skip(1).Reverse().Take(1)
        : [];

    internal static Target? Other(Architecture app, Placement from, TypeName target) =>
        app.TargetOf(target) is { } to && !to.Placement.IsSameInstance(from) ? to : null;
}
