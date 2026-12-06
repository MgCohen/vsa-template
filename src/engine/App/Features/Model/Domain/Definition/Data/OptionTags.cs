namespace Umpire.CheckModel;

using Umpire.Architecture;
using Api = Umpire.Architecture;

public static class OptionTags {
    public static TagSetOptions<DataTag> Keys { get; } = new TagSetOptions<DataTag>()
        .One<DataTag.Use>().One<DataTag.Boundary>().One<DataTag.SameConcept>()
        .One<DataTag.Depth>().One<DataTag.Access>().One<DataTag.Required>();

    public static IReadOnlyTagSet<DataTag> Set(params IEnumerable<DataTag?>[] groups) {
        var tags = new TagSet<DataTag>();
        foreach (var tag in groups.SelectMany(group => group).OfType<DataTag>()) {
            tags.Add(tag);
        }
        return tags;
    }

    public static IEnumerable<DataTag?> Of(Api.PartOptions options) => [
        Pick(options.DefaultPermission, Api.Permission.Allow, DataTag.Use.Allow, DataTag.Use.Deny),
        Pick(options.Boundary, Api.Boundary.Open, DataTag.Boundary.Open, DataTag.Boundary.Closed),
        Pick(options.UseSameConcept, true, DataTag.SameConcept.Yes, DataTag.SameConcept.No),
        Pick(options.Depth, Api.Depth.Self, DataTag.Depth.Self, DataTag.Depth.WithChildren),
        Pick(options.Access, Api.Access.Internal, DataTag.Access.Internal, DataTag.Access.Public),
        Pick(options.Required, true, DataTag.Required.Yes, DataTag.Required.No),
    ];

    public static IEnumerable<DataTag?> Of(Api.Depth? depth, Api.Access? access, Api.Boundary? boundary) =>
        Of(new Api.PartOptions { Depth = depth, Access = access, Boundary = boundary });

    public static Api.PartOptions Read(IReadOnlyTagSet<DataTag> tags) => new() {
        DefaultPermission = Read(tags, DataTag.Use.Allow, Api.Permission.Allow, DataTag.Use.Deny, Api.Permission.Deny),
        Boundary = Read(tags, DataTag.Boundary.Open, Api.Boundary.Open, DataTag.Boundary.Closed, Api.Boundary.Closed),
        UseSameConcept = Read(tags, DataTag.SameConcept.Yes, true, DataTag.SameConcept.No, false),
        Depth = Read(tags, DataTag.Depth.Self, Api.Depth.Self, DataTag.Depth.WithChildren, Api.Depth.WithChildren),
        Access = Read(tags, DataTag.Access.Internal, Api.Access.Internal, DataTag.Access.Public, Api.Access.Public),
        Required = Read(tags, DataTag.Required.Yes, true, DataTag.Required.No, false),
    };

    static DataTag? Pick<T>(T? value, T first, DataTag firstTag, DataTag otherTag) where T : struct =>
        value is { } set ? EqualityComparer<T>.Default.Equals(set, first) ? firstTag : otherTag : null;

    static T? Read<T>(IReadOnlyTagSet<DataTag> tags, DataTag first, T firstValue, DataTag second, T secondValue)
        where T : struct => tags.Has(first) ? firstValue : tags.Has(second) ? secondValue : null;
}
