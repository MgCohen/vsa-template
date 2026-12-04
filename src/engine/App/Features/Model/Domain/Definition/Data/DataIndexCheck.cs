namespace Umpire.CheckModel;

static class DataIndexCheck {
    public static DefinitionData Run(DefinitionData data) {
        var count = data.Types.Count;
        Index(count, data.Name, "name");
        if (data.Kernel is { } kernel) {
            Index(count, kernel, "kernel");
        }
        Modifiers(count, data.Modifiers, "modifiers");
        for (var i = 0; i < count; i++) {
            Modifiers(count, data.Types[i].Modifiers, $"types[{i}]");
        }
        var paths = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < data.Parts.Count; i++) {
            Part(count, data.Parts[i], $"parts[{i}]", paths);
        }
        for (var i = 0; i < data.Rules.Count; i++) {
            Rule(count, data.Rules[i], $"rules[{i}]");
        }
        return data;
    }

    static void Part(int count, DataPart part, string at, HashSet<string> paths) {
        var cut = part.Path.LastIndexOf(DataPart.Separator);
        if (cut >= 0 && !paths.Contains(part.Path.Substring(0, cut))) {
            throw new FormatException($"{at} has the path {part.Path}, and no earlier part has its parent path {part.Path.Substring(0, cut)}.");
        }
        if (!paths.Add(part.Path)) {
            throw new FormatException($"{at} has the path {part.Path}, and an earlier part has the same path.");
        }
        Index(count, part.Concept, $"{at}.concept");
        Modifiers(count, part.Modifiers, $"{at}.modifiers");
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
            Modifiers(count, entry.Modifiers, $"{at}.entries");
            Filters(count, entry.Filters, $"{at}.entries");
        }
        Filters(count, selection.Filters, $"{at}.filters");
    }

    static void Verb(int count, IVerb verb, string at) {
        switch (verb) {
            case UseVerb use:
                Selection(count, use.Selection, $"{at}.selection");
                Modifiers(count, use.Modifiers, at);
                break;
            case CountVerb counted:
                Index(count, counted.Concept, $"{at}.concept");
                Modifiers(count, counted.Modifiers, at);
                break;
            case CountTypesVerb types:
                Index(count, types.Of, $"{at}.of");
                Modifiers(count, types.Modifiers, at);
                break;
            case MatchVerb match:
                Index(count, match.Concept, $"{at}.concept");
                Modifiers(count, match.Modifiers, at);
                Filters(count, match.Filters, at);
                break;
        }
    }

    static void Filters(int count, IReadOnlyList<IFilter> filters, string at) {
        foreach (var filter in filters) {
            Index(count, filter.Concept, $"{at}.filters");
            if (filter is InFilter pair) {
                Modifiers(count, pair.Modifiers, $"{at}.filters");
            }
        }
    }

    static void Modifiers(int count, IReadOnlyList<IModifier> modifiers, string at) {
        foreach (var required in modifiers.OfType<TypeRequired>()) {
            Index(count, required.Of, $"{at}.{required.Type}");
        }
    }

    static void Index(int count, int index, string at) {
        if (index < 0 || index >= count) {
            throw new FormatException($"{at} has the type index {index}, and the file has {count} types.");
        }
    }
}
