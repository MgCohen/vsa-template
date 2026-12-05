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
        var keys = tags.Where(IsKey).ToList();
        foreach (var key in keys) {
            Claim(TagNames.Of(key.Name), key);
        }
        foreach (var type in tags.Where(t => !t.IsAbstract && IsVisible(t))) {
            AddType(type);
        }
        foreach (var key in keys) {
            AddInstances(key);
        }
        foreach (var type in tags.Where(t => !IsKey(t) && ValuesOf(t).Any())) {
            Problems.Add($"{type.FullName} has static tag values, but only a key can hold values");
        }
        foreach (var type in tags.Where(t => !t.IsAbstract && !IsVisible(t) && !this.types.ContainsKey(t))) {
            Problems.Add($"{type.FullName} is not public and is not a value of a key, so it has no name");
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

    static bool IsFamily(Type type) => type.IsAbstract && (IsTagOf(type.BaseType, type) || HasOwnAnd(type));

    static bool IsTagOf(Type? parent, Type type) =>
        parent is { IsGenericType: true } && IsTagOfT(parent) && parent.GetGenericArguments()[0] == type;

    static bool HasOwnAnd(Type type) =>
        type.GetMethods(Statics).Any(m => m.Name == "op_BitwiseAnd" && m.ReturnType == SetOf(type));

    static Type SetOf(Type type) => typeof(TagSet<>).MakeGenericType(type);

    static bool IsKey(Type type) => type.IsAbstract && !IsFamily(type) && !IsTagOfT(type);

    static bool IsTagOfT(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Tag<>);

    static IReadOnlyList<Type> KeysOf(Type type) {
        var keys = new List<Type>();
        for (var parent = type.BaseType; parent is not null && IsKey(parent); parent = parent.BaseType) {
            keys.Add(parent);
        }
        return keys;
    }

    void AddType(Type type) {
        if (type.BaseType is { IsAbstract: false } parent && parent != typeof(Tag)) {
            Problems.Add($"{type.FullName} has the tag {parent.FullName} as its base, but a tag base must be abstract");
            return;
        }
        var keys = KeysOf(type);
        if (keys.Count > 1) {
            var names = string.Join(", ", keys.Select(k => k.Name));
            Problems.Add($"{type.FullName} is under two keys ({names}), but a tag has one level");
            return;
        }
        var own = TagNames.Of(type.Name);
        var name = keys.Count == 0 ? own : $"{TagNames.Of(keys[0].Name)}:{own}";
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

    void AddInstances(Type key) {
        foreach (var (member, value) in ValuesOf(key)) {
            if (value is ITag tag && key.IsInstanceOfType(tag)) {
                var name = $"{TagNames.Of(key.Name)}:{TagNames.Of(member)}";
                Add(new TagEntry(name, tag.GetType(), tag, null, []));
            } else {
                Problems.Add($"the static value {member} of {key.FullName} is null or is not a {key.Name}");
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
