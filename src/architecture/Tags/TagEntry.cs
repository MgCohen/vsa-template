namespace Umpire.Architecture;

using System.Reflection;

internal sealed record TagEntry(
    string Name, Type Type, ITag? Instance, ConstructorInfo? Constructor, IReadOnlyList<TagField> Fields) {
    public ITag Make(IReadOnlyList<TagText.Token> rest) {
        if (Instance is not null || Fields.Count == 0) {
            return rest.Count == 0
                ? Instance ?? (ITag)Activator.CreateInstance(Type)!
                : throw new FormatException("the tag has no fields");
        }
        var values = Values(rest);
        var arguments = Fields.Select(field => values.TryGetValue(field.Name, out var tokens)
            ? field.Read(tokens)
            : throw new FormatException($"the field {field.Name} is missing")).ToArray();
        return (ITag)Constructor!.Invoke(arguments);
    }

    public string Write(ITag tag) =>
        string.Join(":", new[] { Name }.Concat(Fields.SelectMany(field => field.Write(tag).Prepend(field.Name))));

    Dictionary<string, List<TagText.Token>> Values(IReadOnlyList<TagText.Token> rest) {
        var values = new Dictionary<string, List<TagText.Token>>(StringComparer.Ordinal);
        List<TagText.Token>? current = null;
        foreach (var token in rest) {
            if (!token.IsQuoted && Fields.Any(field => field.Name == token.Text)) {
                if (values.ContainsKey(token.Text)) {
                    throw new FormatException($"the field {token.Text} is two times in the tag");
                }
                current = [];
                values[token.Text] = current;
            } else if (current is null) {
                throw new FormatException($"{token.Text} is not a field of the tag");
            } else {
                current.Add(token);
            }
        }
        return values;
    }
}
