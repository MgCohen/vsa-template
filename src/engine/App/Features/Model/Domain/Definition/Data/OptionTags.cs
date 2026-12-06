namespace Umpire.CheckModel;

using Umpire.Architecture;
using Api = Umpire.Architecture;

public static class OptionTags {
    public static TagSetOptions<Tag> Keys { get; } = new TagSetOptions<Tag>()
        .One<DataTag.Use>().One<Api.Boundary>().One<DataTag.SameConcept>()
        .One<Api.Depth>().One<Api.Access>().One<DataTag.Required>();

    public static IReadOnlyTagSet<Tag> Set(params IEnumerable<Tag?>[] groups) {
        var tags = new TagSet<Tag>();
        foreach (var tag in groups.SelectMany(group => group).OfType<Tag>()) {
            tags.Add(tag);
        }
        return tags;
    }

    public static IEnumerable<Tag?> Of(Api.PartOptions options) => [
        Pick(options.DefaultPermission, Api.Permission.Allow, DataTag.Use.Allow, DataTag.Use.Deny),
        options.Boundary,
        Pick(options.UseSameConcept, true, DataTag.SameConcept.Yes, DataTag.SameConcept.No),
        options.Depth,
        options.Access,
        Pick(options.Required, true, DataTag.Required.Yes, DataTag.Required.No),
    ];

    public static IEnumerable<Tag?> Of(Api.Depth? depth, Api.Access? access, Api.Boundary? boundary) =>
        Of(new Api.PartOptions { Depth = depth, Access = access, Boundary = boundary });

    public static Api.PartOptions Read(IReadOnlyTagSet<Tag> tags) => new() {
        DefaultPermission = Read(tags, DataTag.Use.Allow, Api.Permission.Allow, DataTag.Use.Deny, Api.Permission.Deny),
        Boundary = tags.Find<Api.Boundary>(),
        UseSameConcept = Read(tags, DataTag.SameConcept.Yes, true, DataTag.SameConcept.No, false),
        Depth = tags.Find<Api.Depth>(),
        Access = tags.Find<Api.Access>(),
        Required = Read(tags, DataTag.Required.Yes, true, DataTag.Required.No, false),
    };

    static DataTag? Pick<T>(T? value, T first, DataTag firstTag, DataTag otherTag) where T : struct =>
        value is { } set ? EqualityComparer<T>.Default.Equals(set, first) ? firstTag : otherTag : null;

    static T? Read<T>(IReadOnlyTagSet<Tag> tags, DataTag first, T firstValue, DataTag second, T secondValue)
        where T : struct => tags.Has(first) ? firstValue : tags.Has(second) ? secondValue : null;
}
