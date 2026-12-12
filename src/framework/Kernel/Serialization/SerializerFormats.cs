namespace Umpire.Serialization;

using Umpire.Messages.Contracts;

static class SerializerFormats {
    public static Result<T> FromJson<T>(
        this ISerializer serializer, object? content, Func<Type, bool>? accepts = null) =>
        serializer.From<T, JsonFormat>(content, accepts);

    public static string ToJson<T>(this ISerializer serializer, T value) =>
        (string)serializer.To<T, JsonFormat>(value);

    public static Result<T> FromToml<T>(this ISerializer serializer, object? content) =>
        serializer.From<T, TomlFormat>(content);
}
