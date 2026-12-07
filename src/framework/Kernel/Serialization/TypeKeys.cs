namespace Umpire.Serialization;

using System.Reflection;
using System.Text;
using Umpire.Kernels;

static class TypeKeys {
    const string GroupMember = "Group";
    const string NameMember = "Name";
    const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    public static IReadOnlyList<string> Of(Type type, Type baseType, AppTypes types) {
        var name = NameOf(type, baseType);
        return [$"{GroupOf(type, types)}/{name}", name];
    }

    public static string NameOf(Type type, Type baseType) {
        if (StaticText(type, NameMember) is { } name) {
            return name;
        }
        var suffix = BaseNameOf(baseType);
        return Kebab(type.Name.Length > suffix.Length && type.Name.EndsWith(suffix, StringComparison.Ordinal)
            ? type.Name.Substring(0, type.Name.Length - suffix.Length)
            : type.Name);
    }

    public static string GroupOf(Type type, AppTypes types) {
        if (StaticText(type, GroupMember) is { } group) {
            return group;
        }
        var space = type.Namespace ?? "";
        var module = types.Modules
            .Select(m => m.GetType())
            .Where(root => root.Namespace is { } name
                && (space == name || space.StartsWith(name + ".", StringComparison.Ordinal)))
            .OrderByDescending(root => root.Namespace!.Length)
            .FirstOrDefault();
        return Kebab(module is null ? AppTypes.NameOf(type) : AppTypes.NameOf(module));
    }

    public static string Kebab(string name) {
        var text = new StringBuilder();
        for (var i = 0; i < name.Length; i++) {
            if (char.IsUpper(name[i]) && i > 0) {
                text.Append('-');
            }
            text.Append(char.ToLowerInvariant(name[i]));
        }
        return text.ToString();
    }

    public static string BaseNameOf(Type baseType) {
        var name = baseType.Name;
        var tick = name.IndexOf('`');
        name = tick < 0 ? name : name.Substring(0, tick);
        return name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1]) ? name.Substring(1) : name;
    }

    static string? StaticText(Type type, string member) =>
        type.GetProperty(member, Statics) is { } property && property.GetValue(null) is string text ? text : null;
}
