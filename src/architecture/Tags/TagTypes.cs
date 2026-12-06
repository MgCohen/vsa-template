namespace Umpire.Architecture;

using System.Reflection;

public sealed class TagTypes {
    readonly Dictionary<string, TagEntry> byName;
    readonly Dictionary<Type, TagEntry> byType;

    TagTypes(Dictionary<string, TagEntry> byName) {
        this.byName = byName;
        byType = byName.Values.ToDictionary(entry => entry.Type);
    }

    public static TagTypes Scan(IEnumerable<Assembly> assemblies) => Of([.. assemblies.Distinct().SelectMany(TypesOf)]);

    public ITag Parse(string text) {
        var (tag, error) = Read(text);
        return tag ?? throw new FormatException(error!.ToString());
    }

    public TagRead<T> Read<T>(IEnumerable<string> texts) where T : ITag {
        var tags = new TagSet<T>();
        var errors = new List<TagReadError>();
        foreach (var text in texts) {
            var (tag, error) = Read(text);
            if (error is not null) {
                errors.Add(error);
            } else if (tag is T own) {
                tags.Add(own);
            } else {
                errors.Add(new TagReadError(TagReadErrorKind.WrongFamily, text, $"not a {typeof(T).Name}"));
            }
        }
        return new TagRead<T>(tags, errors);
    }

    public string Name(ITag tag) => byType.TryGetValue(tag.GetType(), out var entry)
        ? entry.Write(tag)
        : throw new ArgumentException($"{tag.GetType().Name} is not in the scanned assemblies.", nameof(tag));

    public IReadOnlyList<string> Write(IEnumerable<ITag> tags) => [.. tags.Select(Name)];

    public Type? TypeOf(string name) => byName.TryGetValue(name, out var entry) ? entry.Type : null;

    public ITag? ValueOf(string name) => byName.TryGetValue(name, out var entry) ? entry.Instance : null;

    public string NameOf(Type type) => byType.TryGetValue(type, out var entry)
        ? entry.Name
        : throw new ArgumentException($"{type.Name} is not in the scanned assemblies.", nameof(type));

    internal static TagTypes Of(IReadOnlyList<Type> types) {
        var scan = new TagScan();
        scan.Read(types);
        return scan.Problems.Count == 0
            ? new TagTypes(scan.Entries)
            : throw new InvalidOperationException($"The tag types are not valid: {string.Join("; ", scan.Problems)}.");
    }

    static IEnumerable<Type> TypesOf(Assembly assembly) {
        try {
            return assembly.GetTypes();
        } catch (ReflectionTypeLoadException e) {
            return e.Types.OfType<Type>();
        }
    }

    (ITag? Tag, TagReadError? Error) Read(string text) {
        IReadOnlyList<TagText.Token> tokens;
        try {
            tokens = TagText.Split(text);
        } catch (FormatException e) {
            return (null, new TagReadError(TagReadErrorKind.BadData, text, e.Message));
        }
        var length = tokens.Count > 1 && byName.ContainsKey(tokens[0].Text + ":" + tokens[1].Text) ? 2 : 1;
        var name = string.Join(":", tokens.Take(length).Select(t => t.Text));
        if (tokens.Take(length).Any(t => t.IsQuoted) || !byName.TryGetValue(name, out var entry)) {
            return (null, new TagReadError(TagReadErrorKind.Unknown, text));
        }
        try {
            return (entry.Make([.. tokens.Skip(length)]), null);
        } catch (FormatException e) {
            return (null, new TagReadError(TagReadErrorKind.BadData, text, e.Message));
        } catch (TargetInvocationException e) {
            return (null, new TagReadError(TagReadErrorKind.BadData, text, e.InnerException?.Message ?? e.Message));
        }
    }
}
