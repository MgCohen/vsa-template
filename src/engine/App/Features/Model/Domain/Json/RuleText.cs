namespace Umpire.CheckModel;

using System.Globalization;
using System.Text;
using Umpire.Architecture;

public static class RuleText {
    const char Space = ' ';
    const char Colon = ':';
    const char GroupStart = '(';
    const char GroupEnd = ')';
    const char Quote = '\'';
    const char Escape = '\\';

    public static string Selection(Selection selection, DataNames names, TagTypes tags) => Join(
        [.. selection.Entries.Select(entry => Entry(entry, names, tags)), .. Filters(selection.Filters, names, tags)]);

    public static string Verb(IVerb verb, DataNames names, TagTypes tags) => verb switch {
        UseVerb use => Join([Head(use.Type, use.Tags, tags), Selection(use.Selection, names, tags)]),
        CountVerb count => Join([Head(count.Type, count.Tags, tags), names.Of(count.Concept), .. Limits(count.Limits)]),
        CountTypesVerb types => Join([Head(types.Type, types.Tags, tags), names.Of(types.Of), .. Limits(types.Limits)]),
        MatchVerb match => Join(
            [Head(match.Type, match.Tags, tags), names.Of(match.Concept), .. Filters(match.Filters, names, tags)]),
        AreVerb are => are.Type,
        _ => throw new FormatException($"The verb {verb.GetType().Name} has no text form."),
    };

    public static Selection SelectionOf(string text, DataNames names, TagTypes tags) {
        var reading = Reading.Of(Words(text), names, tags);
        return reading.VerbTags.Count == 0 && reading.Limits.Count == 0
            ? reading.Selection()
            : throw new FormatException($"The selection {text} has a verb tag or a limit.");
    }

    public static IVerb VerbOf(string text, TraitTerm? trait, DataNames names, TagTypes tags) {
        var words = Words(text);
        var word = words.Count > 0 ? words[0] : string.Empty;
        if (trait is not null && word != AreVerb.Are) {
            throw new FormatException($"The verb {text} has a trait, and only the verb {AreVerb.Are} takes one.");
        }
        var read = Reading.Of(words.Skip(1), names, tags);
        var set = OptionTags.Set(read.VerbTags);
        var limits = read.Limits;
        return word switch {
            UseVerb.Use when limits.Count == 0 => new UseVerb(word, read.Selection(), set),
            CountVerb.Count => new CountVerb(word, read.One(text, filters: false), set, limits),
            CountTypesVerb.CountTypes => new CountTypesVerb(word, read.One(text, filters: false), set, limits),
            MatchVerb.Match when limits.Count == 0 =>
                new MatchVerb(word, read.One(text, filters: true), set, read.SharedFilters()),
            AreVerb.Are when words.Count == 1 && trait is not null => new AreVerb(word, trait),
            _ => throw new FormatException($"The verb text {text} is not valid."),
        };
    }

    public static List<string> Words(string text) {
        var words = new List<string>();
        var word = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++) {
            var c = text[i];
            if (c == Space && !quoted) {
                words.Add(word.Length > 0
                    ? word.ToString()
                    : throw new FormatException($"The text {text} has an empty word."));
                word.Clear();
                continue;
            }
            if (quoted && c == Escape && i + 1 < text.Length) {
                word.Append(c);
                c = text[++i];
            } else if (c == Quote) {
                quoted = !quoted;
            }
            word.Append(c);
        }
        if (word.Length > 0) {
            words.Add(word.ToString());
        }
        return words;
    }

    public static Tag DataTagOf(string text, TagTypes tags) => tags.Parse(text) is Tag tag and (DataTag or PartOption)
        ? tag
        : throw new FormatException($"The tag {text} is not a data tag or a part option.");

    static string Head(string word, IReadOnlyTagSet<Tag> set, TagTypes tags) => Join([word, .. TagTexts(set, tags)]);

    static string Entry(SelectionEntry entry, DataNames names, TagTypes tags) {
        var own = entry.Filters.Count == 0
            ? string.Empty
            : GroupStart + Join(Filters(entry.Filters, names, tags)) + GroupEnd;
        return Join([names.Of(entry.Concept), .. TagTexts(entry.Tags, tags), own]);
    }

    static IEnumerable<string> Filters(IEnumerable<IFilter> filters, DataNames names, TagTypes tags) =>
        filters.Select(filter => Join(
            [FilterWord(filter) + Colon + names.Of(filter.Concept), .. FilterTags(filter, tags)]));

    static IEnumerable<string> FilterTags(IFilter filter, TagTypes tags) =>
        filter is InFilter pair ? TagTexts(pair.Tags, tags) : [];

    static string FilterWord(IFilter filter) => filter switch {
        InFilter pair => pair.Type,
        UnderFilter under => under.Type,
        _ => throw new FormatException($"The filter {filter.GetType().Name} has no text form."),
    };

    static IEnumerable<string> Limits(IEnumerable<ILimit> limits) => limits.Select(limit => limit is Limit known
        ? known.Type + Colon + known.Value.ToString(CultureInfo.InvariantCulture)
        : throw new FormatException($"The limit {limit.GetType().Name} has no text form."));

    static IEnumerable<string> TagTexts(IReadOnlyTagSet<Tag> set, TagTypes tags) => set.Select(tags.Name);

    static string Join(IEnumerable<string> words) =>
        string.Join(Space.ToString(), words.Where(word => word.Length > 0));

    sealed class Reading(DataNames names, TagTypes tags) {
        readonly List<FilterRead> shared = [];
        object? last;
        bool own;

        public List<Tag> VerbTags { get; } = [];

        public List<EntryRead> Entries { get; } = [];

        public List<ILimit> Limits { get; } = [];

        public static Reading Of(IEnumerable<string> words, DataNames names, TagTypes tags) {
            var reading = new Reading(names, tags);
            foreach (var word in words) {
                reading.Add(word);
            }
            return reading.own ? throw new FormatException("A filter group has no end.") : reading;
        }

        public Selection Selection() => new(
            [.. Entries.Select(entry => new SelectionEntry(
                entry.Concept, OptionTags.Set(entry.Tags), [.. entry.Filters.Select(filter => filter.Filter())]))],
            SharedFilters());

        public IReadOnlyList<IFilter> SharedFilters() => [.. shared.Select(filter => filter.Filter())];

        public int One(string text, bool filters) =>
            Entries.Count == 1 && Entries[0].Tags.Count == 0 && Entries[0].Filters.Count == 0
            && (filters || shared.Count == 0)
                ? Entries[0].Concept
                : throw new FormatException($"The verb {text} needs one type with no tag.");

        void Add(string word) {
            var core = word;
            if (core[0] == GroupStart) {
                if (own || Entries.Count == 0 || shared.Count > 0) {
                    throw new FormatException($"The filter group {word} has no entry before it.");
                }
                own = true;
                core = core.Substring(1);
            }
            var ends = own && core.Length > 0 && core[core.Length - 1] == GroupEnd;
            if (ends) {
                core = core.Substring(0, core.Length - 1);
            }
            Read(core, word);
            own = own && !ends;
        }

        void Read(string core, string word) {
            var colon = core.IndexOf(Colon);
            var head = colon > 0 ? core.Substring(0, colon) : string.Empty;
            var rest = colon > 0 ? core.Substring(colon + 1) : string.Empty;
            if (head is InFilter.In or UnderFilter.Under) {
                AddFilter(new FilterRead(head, names.IndexOf(rest)), word);
            } else if (Limit.Words.Contains(head)) {
                AddLimit(head, rest, word);
            } else if (names.Has(core)) {
                AddEntry(names.IndexOf(core), word);
            } else {
                AddTag(DataTagOf(core, tags), word);
            }
        }

        void AddEntry(int concept, string word) {
            if (own || shared.Count > 0 || Limits.Count > 0) {
                throw new FormatException($"The type {word} comes after a filter or a limit.");
            }
            var entry = new EntryRead(concept);
            Entries.Add(entry);
            last = entry;
        }

        void AddLimit(string head, string rest, string word) {
            var style = NumberStyles.None;
            if (own || !int.TryParse(rest, style, CultureInfo.InvariantCulture, out var value)) {
                throw new FormatException($"The limit {word} is not valid.");
            }
            Limits.Add(new Limit(head, value));
            last = Limits;
        }

        void AddFilter(FilterRead filter, string word) {
            if (own) {
                Entries[Entries.Count - 1].Filters.Add(filter);
            } else if (Entries.Count > 0 && Limits.Count == 0) {
                shared.Add(filter);
            } else {
                throw new FormatException($"The filter {word} has no type before it.");
            }
            last = filter;
        }

        void AddTag(Tag tag, string word) {
            var list = last switch {
                EntryRead entry => entry.Tags,
                FilterRead { Type: InFilter.In } filter => filter.Tags,
                null => VerbTags,
                _ => throw new FormatException($"The tag {word} has no entry, in filter or verb before it."),
            };
            list.Add(tag);
        }
    }

    sealed class EntryRead(int concept) {
        public int Concept { get; } = concept;

        public List<Tag> Tags { get; } = [];

        public List<FilterRead> Filters { get; } = [];
    }

    sealed class FilterRead(string type, int concept) {
        public string Type { get; } = type;

        public int Concept { get; } = concept;

        public List<Tag> Tags { get; } = [];

        public IFilter Filter() {
            if (Type == InFilter.In) {
                return new InFilter(Type, Concept, OptionTags.Set(Tags));
            }
            return Tags.Count == 0
                ? new UnderFilter(Type, Concept)
                : throw new FormatException("An under filter has no tags.");
        }
    }
}
