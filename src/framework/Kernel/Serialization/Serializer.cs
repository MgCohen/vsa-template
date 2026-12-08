namespace Umpire.Serialization;

using System.Text.Json;
using Umpire.Kernels;
using Umpire.Messages.Contracts;

sealed class Serializer(AppTypes types, IEnumerable<Converter> converters, IEnumerable<IFormat> formats) : ISerializer {
    readonly IReadOnlyList<Converter> converters = [.. converters];
    readonly IReadOnlyList<IFormat> formats = [.. formats];

    public Result<T> From<T, TFormat>(object? content) where TFormat : IFormat {
        var context = new SerializerContext(typeof(T), types, Format<TFormat>()) { Content = content };
        if (content is Serialized serialized) {
            context.Key = serialized.Key;
            context.Content = serialized.Content;
        }
        var type = ConverterOf(typeof(T)).TypeOf(context);
        if (type.Error is { } notFound) {
            return notFound;
        }
        var made = ConverterOf(type.Value).Make(type.Value, context);
        return made.Error is { } error ? error : (T)made.Value;
    }

    public object To<T, TFormat>(T value) where TFormat : IFormat =>
        Format<TFormat>().Write(
            JsonSerializer.SerializeToNode(value, value?.GetType() ?? typeof(T), SerializerJson.WriteOptions));

    public Result<Type> Find<T>(string? key) =>
        ConverterOf(typeof(T)).TypeOf(new SerializerContext(typeof(T), types, Format<JsonFormat>()) { Key = key });

    Converter ConverterOf(Type type) {
        var matches = converters.Where(converter => converter.Base.IsAssignableFrom(type)).ToList();
        return matches
            .OrderByDescending(converter => matches.Count(other => other.Base.IsAssignableFrom(converter.Base)))
            .FirstOrDefault()
            ?? (Converter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(type))!;
    }

    IFormat Format<TFormat>() where TFormat : IFormat => formats.OfType<TFormat>().First();
}
