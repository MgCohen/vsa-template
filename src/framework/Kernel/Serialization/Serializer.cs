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
        Format<TFormat>().Write(JsonSerializer.SerializeToNode(value, SerializerJson.Options)!);

    public Result<Type> Find<T>(string? key) =>
        ConverterOf(typeof(T)).TypeOf(new SerializerContext(typeof(T), types, Format<JsonFormat>()) { Key = key });

    Converter ConverterOf(Type type) =>
        converters.Where(converter => converter.Base.IsAssignableFrom(type))
            .OrderBy(converter => Distance(type, converter.Base))
            .FirstOrDefault()
        ?? (Converter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(type))!;

    IFormat Format<TFormat>() where TFormat : IFormat => formats.OfType<TFormat>().First();

    static int Distance(Type type, Type baseType) {
        var distance = 0;
        for (var current = type; current is not null && current != baseType; current = current.BaseType) {
            distance++;
        }
        return distance;
    }
}
