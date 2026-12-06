namespace Umpire.CheckModel;

using Umpire.Architecture;

static class DataIndexCheck {
    public static DefinitionData Run(DefinitionData data) {
        var count = data.Types.Count;
        Index(count, data.Name, "name");
        if (data.Kernel is { } kernel) {
            Index(count, kernel, "kernel");
        }
        Tags(count, data.Tags, "tags");
        for (var i = 0; i < count; i++) {
            Tags(count, data.Types[i].Tags, $"types[{i}]");
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < data.Parts.Count; i++) {
            Part(count, data.Parts[i], $"parts[{i}]", ids);
        }
        for (var i = 0; i < data.Rules.Count; i++) {
            Rule(count, data.Rules[i], $"rules[{i}]");
        }
        return data;
    }

    static void Part(int count, DataPart part, string at, HashSet<string> ids) {
        var cut = part.Id.LastIndexOf(DataPart.Separator);
        if (cut >= 0 && !ids.Contains(part.Id.Substring(0, cut))) {
            throw new FormatException($"{at} has the id {part.Id}, and no earlier part has its parent id {part.Id.Substring(0, cut)}.");
        }
        if (!ids.Add(part.Id)) {
            throw new FormatException($"{at} has the id {part.Id}, and an earlier part has the same id.");
        }
        Index(count, part.Concept, $"{at}.concept");
        Tags(count, part.Tags, $"{at}.tags");
        foreach (var type in part.Types) {
            Index(count, type, $"{at}.types");
        }
        foreach (var match in part.Matches) {
            Verb(count, match, $"{at}.matches");
        }
        if (part.TakenBy is { } takenBy) {
            Index(count, takenBy, $"{at}.takenBy");
        }
        if (part.NamePattern?.Group is { } group) {
            Index(count, group, $"{at}.namePattern.group");
        }
    }

    static void Rule(int count, DataRule rule, string at) {
        Selection(count, rule.Selection, $"{at}.selection");
        Verb(count, rule.Verb, $"{at}.verb");
    }

    static void Selection(int count, Selection selection, string at) {
        foreach (var entry in selection.Entries) {
            Index(count, entry.Concept, $"{at}.entries");
            Tags(count, entry.Tags, $"{at}.entries");
            Filters(count, entry.Filters, $"{at}.entries");
        }
        Filters(count, selection.Filters, $"{at}.filters");
    }

    static void Verb(int count, IVerb verb, string at) {
        switch (verb) {
            case UseVerb use:
                Selection(count, use.Selection, $"{at}.selection");
                Tags(count, use.Tags, at);
                break;
            case CountVerb counted:
                Index(count, counted.Concept, $"{at}.concept");
                Tags(count, counted.Tags, at);
                break;
            case CountTypesVerb types:
                Index(count, types.Of, $"{at}.of");
                Tags(count, types.Tags, at);
                break;
            case MatchVerb match:
                Index(count, match.Concept, $"{at}.concept");
                Tags(count, match.Tags, at);
                Filters(count, match.Filters, at);
                break;
        }
    }

    static void Filters(int count, IReadOnlyList<IFilter> filters, string at) {
        foreach (var filter in filters) {
            Index(count, filter.Concept, $"{at}.filters");
            if (filter is InFilter pair) {
                Tags(count, pair.Tags, $"{at}.filters");
            }
        }
    }

    static void Tags(int count, IReadOnlyTagSet<Tag> tags, string at) {
        var keyed = new TagSet<Tag>(OptionTags.Keys);
        foreach (var tag in tags) {
            keyed.Add(tag is DataTag or PartOption
                ? tag
                : throw new FormatException(
                    $"{at} has the tag {tag}, but a data tag set takes only data tags and part options."));
        }
        var errors = keyed.Validate();
        if (errors.Count > 0) {
            throw new FormatException($"{at} has more than one {errors[0].Key.Name} tag.");
        }
        foreach (var required in tags.All<DataTag.RequiredType>()) {
            Index(count, required.Of, $"{at}.required-type");
        }
        foreach (var required in tags.All<DataTag.NotRequiredType>()) {
            Index(count, required.Of, $"{at}.not-required-type");
        }
    }

    static void Index(int count, int index, string at) {
        if (index < 0 || index >= count) {
            throw new FormatException($"{at} has the type index {index}, and the file has {count} types.");
        }
    }
}
