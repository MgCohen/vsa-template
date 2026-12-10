namespace Umpire.CheckModel;

using Umpire.Architecture;

public static class RelationText {
    const char Space = ' ';
    const char Quote = '\'';
    const char Escape = '\\';
    const char ArgsStart = '<';
    const char ArgsEnd = '>';
    const char ArgsSeparator = ',';
    const char At = '@';

    static readonly Dictionary<string, Access> accesses =
        new[] { Access.Internal, Access.Public }.ToDictionary(AccessText, access => access, StringComparer.Ordinal);

    static readonly Dictionary<string, RelationKind> kinds =
        Enum.GetValues(typeof(RelationKind)).Cast<RelationKind>()
            .Where(kind => kind != RelationKind.Mention)
            .ToDictionary(KindText, kind => kind, StringComparer.Ordinal);

    public static IReadOnlyList<string> Write(IEnumerable<Relation> relations, string project) {
        var lines = new List<string>();
        var grouped = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var relation in relations) {
            var head = Head(relation);
            var target = TargetText(relation.Target, relation.Args, project);
            var groups = relation.Kind == RelationKind.Expose && relation.Args.Count == 0;
            if (groups && grouped.TryGetValue(head, out var line)) {
                lines[line] += Space + target;
                continue;
            }
            if (groups) {
                grouped[head] = lines.Count;
            }
            lines.Add(head + Space + target);
        }
        return lines;
    }

    public static IReadOnlyList<Relation> Read(string line, string project) {
        var end = HeadEnd(line);
        if (end <= 0 || end + 1 >= line.Length) {
            throw new FormatException($"The relation \"{line}\" is not a head and a target.");
        }
        var tokens = TagText.Split(line.Substring(0, end));
        if (tokens[0].IsQuoted || !kinds.TryGetValue(tokens[0].Text, out var kind)) {
            throw new FormatException($"The relation \"{line}\" has no known kind.");
        }
        Access? access = null;
        string? member = null;
        foreach (var token in tokens.Skip(1)) {
            if (token.IsQuoted && member is null) {
                member = token.Text;
            } else if (!token.IsQuoted && access is null && accesses.TryGetValue(token.Text, out var found)) {
                access = found;
            } else {
                throw new FormatException($"The relation \"{line}\" has the unknown part \"{token.Text}\".");
            }
        }
        var targets = line.Substring(end + 1).Split(Space);
        if (targets.Length > 1 && kind != RelationKind.Expose) {
            throw new FormatException($"The relation \"{line}\" has more than one target.");
        }
        return [.. targets.Select(target => Relation(kind, target, project, access, member))];
    }

    public static string RefText(TypeRef type, string project) =>
        type.Assembly == project ? type.FullName : type.FullName + At + type.Assembly;

    public static TypeRef RefOf(string text, string project) {
        var at = text.LastIndexOf(At);
        var name = at < 0 ? text : text.Substring(0, at);
        var assembly = at < 0 ? project : text.Substring(at + 1);
        if (name.Length == 0 || assembly.Length == 0) {
            throw new FormatException($"\"{text}\" is not a type name.");
        }
        return new TypeRef(name, assembly);
    }

    static Relation Relation(RelationKind kind, string target, string project, Access? access, string? member) {
        var start = target.IndexOf(ArgsStart);
        if (start < 0) {
            return new Relation(kind, RefOf(target, project), [], access, member);
        }
        if (target[target.Length - 1] != ArgsEnd) {
            throw new FormatException($"The target \"{target}\" has no end of its type arguments.");
        }
        var args = target.Substring(start + 1, target.Length - start - 2).Split(ArgsSeparator);
        var type = RefOf(target.Substring(0, start), project);
        return new Relation(kind, type, [.. args.Select(arg => RefOf(arg, project))], access, member);
    }

    static string Head(Relation relation) {
        var head = KindText(relation.Kind);
        if (!kinds.ContainsKey(head)) {
            throw new ArgumentException($"The relation kind {relation.Kind} is not in the facts file.", nameof(relation));
        }
        if (relation.Access is { } access) {
            head += ":" + AccessText(access);
        }
        if (relation.Member is { } member) {
            head += ":" + TagText.Write(member);
        }
        return head;
    }

    static string TargetText(TypeRef target, IReadOnlyList<TypeRef> args, string project) =>
        args.Count == 0
            ? RefText(target, project)
            : RefText(target, project) + ArgsStart
                + string.Join(ArgsSeparator.ToString(), args.Select(arg => RefText(arg, project))) + ArgsEnd;

    static string KindText(RelationKind kind) {
        var name = kind.ToString();
        return char.ToLowerInvariant(name[0]) + name.Substring(1);
    }

    static string AccessText(Access access) => access.ToString().ToLowerInvariant();

    static int HeadEnd(string line) {
        var inQuote = false;
        for (var i = 0; i < line.Length; i++) {
            if (inQuote && line[i] == Escape) {
                i++;
            } else if (line[i] == Quote) {
                inQuote = !inQuote;
            } else if (line[i] == Space && !inQuote) {
                return i;
            }
        }
        return -1;
    }
}
