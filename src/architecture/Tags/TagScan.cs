namespace Umpire.Architecture;

using System.Reflection;

internal sealed class TagScan {
    const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

    readonly Dictionary<string, Type> names = new(StringComparer.Ordinal);

    readonly Dictionary<Type, string> types = [];

    public Dictionary<string, TagEntry> Entries { get; } = new(StringComparer.Ordinal);

    public List<string> Problems { get; } = [];

    public void Read(IReadOnlyList<Type> types) {
        foreach (var type in types.Where(IsOtherTag)) {
            Problems.Add($"{type.FullName} is an ITag, but it is not a Tag record");
        }
        var tags = types.Where(IsTagType).ToList();
        foreach (var type in tags.Where(t => !t.IsAbstract && IsVisible(t))) {
            AddType(type);
        }
        foreach (var owner in tags) {
            AddInstances(owner);
        }
        foreach (var type in tags.Where(t => !t.IsAbstract && !IsVisible(t) && !this.types.ContainsKey(t))) {
            Problems.Add($"{type.FullName} is not public and is not a static value, so it has no name");
        }
    }

    static bool IsOtherTag(Type type) =>
        typeof(ITag).IsAssignableFrom(type) && !type.IsInterface && !typeof(Tag).IsAssignableFrom(type);

    static bool IsTagType(Type type) =>
        typeof(Tag).IsAssignableFrom(type) && type != typeof(Tag) && !type.ContainsGenericParameters;

    static bool IsVisible(Type type) => type.IsPublic || (type.IsNestedPublic && IsVisible(type.DeclaringType!));

    static IEnumerable<(string Name, object? Value)> ValuesOf(Type type) => [
        .. type.GetProperties(Statics).Where(p => typeof(ITag).IsAssignableFrom(p.PropertyType))
            .Select(p => (p.Name, p.GetValue(null))),
        .. type.GetFields(Statics).Where(f => typeof(ITag).IsAssignableFrom(f.FieldType))
            .Select(f => (f.Name, f.GetValue(null))),
    ];

    static IEnumerable<string> HiddenData(Type type, IReadOnlyList<TagField> fields) {
        var flags = BindingFlags.Public | BindingFlags.Instance;
        var names = new HashSet<string>(fields.Select(f => f.Parameter.Name!), StringComparer.OrdinalIgnoreCase);
        var properties = type.GetProperties(flags)
            .Where(p => p.GetIndexParameters().Length == 0 && (p.SetMethod is not null || IsAuto(p)))
            .Select(p => p.Name);
        return properties.Concat(type.GetFields(flags).Select(f => f.Name)).Where(name => !names.Contains(name));
    }

    static bool IsAuto(PropertyInfo property) {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        return property.DeclaringType!.GetField($"<{property.Name}>k__BackingField", flags) is not null;
    }

    void AddType(Type type) {
        if (type.BaseType is { IsAbstract: false } parent && parent != typeof(Tag)) {
            Problems.Add($"{type.FullName} has the tag {parent.FullName} as its base, but a tag base must be abstract");
            return;
        }
        var name = TagNames.Of(type.Name);
        var constructor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();
        IReadOnlyList<TagField> fields = constructor is null
            ? []
            : [.. constructor.GetParameters().Select(p => TagField.Of(type, p))];
        foreach (var field in fields.Where(f => !f.HasForm)) {
            Problems.Add($"the field {field.Name} of {type.FullName} has no file form");
        }
        foreach (var field in fields.Where(f => f.IsNullable)) {
            Problems.Add($"the field {field.Name} of {type.FullName} can be null, but null has no file form");
        }
        foreach (var data in HiddenData(type, fields)) {
            Problems.Add($"{type.FullName} has the data {data} out of its widest constructor, so a file loses it");
        }
        if (constructor is null) {
            Problems.Add($"{type.FullName} has no public constructor");
            return;
        }
        Add(new TagEntry(name, type, null, fields.Count == 0 ? null : constructor, fields));
    }

    void AddInstances(Type owner) {
        foreach (var (member, value) in ValuesOf(owner)) {
            if (value is ITag tag && owner.IsInstanceOfType(tag)) {
                var name = $"{TagNames.Of(owner.Name)}:{TagNames.Of(member)}";
                Add(new TagEntry(name, tag.GetType(), tag, null, []));
            } else {
                Problems.Add($"the static value {member} of {owner.FullName} is null or is not a {owner.Name}");
            }
        }
    }

    void Add(TagEntry entry) {
        if (types.TryGetValue(entry.Type, out var other)) {
            var text = $"{entry.Name} and {other} have one type, {entry.Type.FullName}";
            Problems.Add($"{text}, but each name needs its own type");
            return;
        }
        if (Claim(entry.Name, entry.Type)) {
            types[entry.Type] = entry.Name;
            Entries[entry.Name] = entry;
        }
    }

    bool Claim(string name, Type type) {
        if (names.TryGetValue(name, out var other)) {
            Problems.Add($"{type.FullName} and {other.FullName} have one name, {name}");
            return false;
        }
        names[name] = type;
        return true;
    }
}
