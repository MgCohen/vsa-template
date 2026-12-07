namespace Umpire.Serialization;

using Umpire.Messages.Contracts;

static class SerializerErrors {
    public const string NotValidCode = "value.not_valid";

    public static Error NotFound(Type baseType, string? key, IEnumerable<string> keys) => new(
        CodeOf(baseType, "not_found"),
        $"No {baseType.Name} has the key '{key}'. The keys are: {string.Join(", ", keys.OrderBy(k => k, StringComparer.Ordinal))}.");

    public static Error Ambiguous(Type baseType, string key, IEnumerable<Type> types) => new(
        CodeOf(baseType, "ambiguous"),
        $"Two {baseType.Name} types have the key '{key}': {string.Join(", ", types.Select(t => t.FullName))}.");

    public static Error NotValid(string message) => new(NotValidCode, message);

    static string CodeOf(Type baseType, string kind) => $"{TypeKeys.BaseNameOf(baseType).ToLowerInvariant()}.{kind}";
}
