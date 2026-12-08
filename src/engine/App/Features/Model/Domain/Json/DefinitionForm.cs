namespace Umpire.CheckModel;

using Umpire.Architecture;

public static class DefinitionForm {
    const char At = '@';
    const char Space = ' ';
    const char Quote = '\'';

    public static StoredDefinition Stored(DefinitionData data, TagTypes tags) {
        var names = Names(data.Types, tags);
        return new StoredDefinition(
            data.Version,
            names.Of(data.Name),
            data.Kernel is { } kernel ? names.Of(kernel) : null,
            Listed(data.Tags),
            Listed([.. data.Types.Select(type => TypeText(type, tags))]),
            Listed(data.FolderAliases),
            Listed([.. data.Parts.Select(part => Stored(part, names, tags))]),
            Listed([.. data.Rules.Select(rule => Stored(rule, names, tags))]));
    }

    public static DefinitionData Data(StoredDefinition stored, TagTypes tags) {
        var types = (stored.Types ?? []).Select(text => TypeOf(text, tags)).ToList();
        var names = Names(types, tags);
        return new DefinitionData(
            stored.Version,
            names.IndexOf(stored.Name),
            stored.Kernel is { } kernel ? names.IndexOf(kernel) : null,
            stored.Tags ?? OptionTags.Set(),
            types,
            stored.FolderAliases ?? [],
            [.. (stored.Parts ?? []).Select(part => Part(part, names, tags))],
            [.. (stored.Rules ?? []).Select(rule => Rule(rule, names, tags))]);
    }

    static DataNames Names(IReadOnlyList<DataType> types, TagTypes tags) =>
        new(types, name => tags.TypeOf(name) is not null);

    static string TypeText(DataType type, TagTypes tags) {
        var text = type.Name + At + type.Assembly;
        return text.IndexOf(Space) < 0 && text.IndexOf(Quote) < 0
            ? string.Join(Space.ToString(), [text, .. type.Tags.Select(tags.Name)])
            : throw new FormatException($"The type {text} has a space or a quote, so it has no text form.");
    }

    static DataType TypeOf(string text, TagTypes tags) {
        var words = RuleText.Words(text);
        var at = words.Count > 0 ? words[0].LastIndexOf(At) : -1;
        if (at <= 0 || at == words[0].Length - 1) {
            throw new FormatException($"The type {text} is not Name@Assembly.");
        }
        var typeTags = words.Skip(1).Select(word => RuleText.DataTagOf(word, tags));
        return new DataType(words[0].Substring(0, at), words[0].Substring(at + 1), OptionTags.Set(typeTags));
    }

    static StoredPart Stored(DataPart part, DataNames names, TagTypes tags) => new(
        names.Of(part.Concept),
        part.Id,
        Listed(part.Tags),
        Listed([.. part.Types.Select(names.Of)]),
        Listed([.. part.Matches.Select(match => RuleText.Verb(match, names, tags))]),
        part.Folder,
        part.Type,
        part.Assembly,
        part.NamePattern is { } pattern
            ? new StoredNamePattern(
                pattern.Start, pattern.End, pattern.AfterGroup ? true : null,
                pattern.Group is { } group ? names.Of(group) : null)
            : null,
        part.TakenBy is { } takenBy ? names.Of(takenBy) : null);

    static DataPart Part(StoredPart part, DataNames names, TagTypes tags) => new(
        names.IndexOf(part.Concept),
        part.Id,
        part.Tags ?? OptionTags.Set(),
        [.. (part.Types ?? []).Select(names.IndexOf)],
        [.. (part.Matches ?? []).Select(text => RuleText.VerbOf(text, null, names, tags) as MatchVerb
            ?? throw new FormatException($"The match {text} is not a match verb."))],
        part.Folder,
        part.Type,
        part.Assembly,
        part.NamePattern is { } pattern
            ? new NamePattern(
                pattern.Start, pattern.End, pattern.AfterGroup ?? false,
                pattern.Group is { } group ? names.IndexOf(group) : null)
            : null,
        part.TakenBy is { } takenBy ? names.IndexOf(takenBy) : null);

    static StoredRule Stored(DataRule rule, DataNames names, TagTypes tags) => new(
        RuleText.Selection(rule.Selection, names, tags),
        RuleText.Verb(rule.Verb, names, tags),
        rule.Verb is AreVerb are ? are.Trait : null);

    static DataRule Rule(StoredRule rule, DataNames names, TagTypes tags) => new(
        RuleText.SelectionOf(rule.Selection, names, tags),
        RuleText.VerbOf(rule.Verb, rule.Trait, names, tags));

    static IReadOnlyList<T>? Listed<T>(IReadOnlyList<T> values) => values.Count > 0 ? values : null;

    static IReadOnlyTagSet<Tag>? Listed(IReadOnlyTagSet<Tag> tags) => tags.Count > 0 ? tags : null;
}
