namespace Umpire.Architecture;

using System;
using System.Linq;

public sealed record TypeRef(string FullName, string Assembly) {
    const string Separator = ", ";

    readonly string fullName = Checked(FullName, nameof(FullName));
    readonly string assembly = Checked(Assembly, nameof(Assembly));

    public string FullName { get => fullName; init => fullName = Checked(value, nameof(FullName)); }

    public string Assembly { get => assembly; init => assembly = Checked(value, nameof(Assembly)); }

    public string Name => FullName.Split('.').Last().Split('+').Last();

    public string Display => FullName.Split('.').Last().Replace('+', '.');

    public string Namespace => FullName.Substring(0, Math.Max(0, NamespaceEnd(FullName)));

    public static TypeRef Parse(string text) {
        var comma = text.LastIndexOf(Separator, StringComparison.Ordinal);
        if (comma <= 0 || comma + Separator.Length >= text.Length) {
            throw new FormatException($"\"{text}\" is not a type name with an assembly.");
        }
        return new TypeRef(text.Substring(0, comma), text.Substring(comma + Separator.Length));
    }

    public override string ToString() => FullName + Separator + Assembly;

    static string Checked(string value, string name) =>
        string.IsNullOrEmpty(value) ? throw new ArgumentException($"A type ref must have a {name}.", name) : value;

    static int NamespaceEnd(string fullName) {
        var nested = fullName.IndexOf('+');
        return (nested < 0 ? fullName : fullName.Substring(0, nested)).LastIndexOf('.');
    }
}
