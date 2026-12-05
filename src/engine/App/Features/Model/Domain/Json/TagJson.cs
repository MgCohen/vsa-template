namespace Umpire.CheckModel;

static class TagJson {
    const string TypeKey = "type";

    static readonly IReadOnlyList<TagForm> Forms = [
        new(typeof(Modifier), Modifier.Words),
        new(typeof(TypeRequired), TypeRequired.Words),
        new(typeof(PartTag), PartTag.Words),
        new(typeof(UnderFilter), UnderFilter.Words),
        new(typeof(InFilter), InFilter.Words),
        new(typeof(Limit), Limit.Words),
        new(typeof(TraitTag), TraitTag.Words),
        new(typeof(UseVerb), UseVerb.Words),
        new(typeof(CountVerb), CountVerb.Words),
        new(typeof(CountTypesVerb), CountTypesVerb.Words),
        new(typeof(AreVerb), AreVerb.Words),
        new(typeof(MatchVerb), MatchVerb.Words),
        new(typeof(OnlyInVerb), OnlyInVerb.Words),
        new(typeof(TypeTag), TypeTag.Words),
        new(typeof(MutableTag), MutableTag.Words),
    ];

    public static TagData? Of(Type role, object value) {
        var fields = value switch {
            string text => new Dictionary<string, object?>(StringComparer.Ordinal) { [TypeKey] = text },
            Dictionary<string, object?> data => data,
            _ => null,
        };
        if (fields is null || !fields.TryGetValue(TypeKey, out var type) || type is not string word) {
            return null;
        }
        return Forms.FirstOrDefault(form => role.IsAssignableFrom(form.Type) && form.Words.Contains(word)) is { } found
            ? new TagData(found.Type, fields)
            : null;
    }

    sealed record TagForm(Type Type, IReadOnlyList<string> Words);
}
