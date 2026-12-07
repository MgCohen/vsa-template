namespace Umpire.Serialization;

using Umpire.Kernels;
using Umpire.Messages.Contracts;

sealed class Serializer(AppTypes types, IEnumerable<Converter> converters) : ISerializer {
    readonly Dictionary<Type, Converter> byBase = converters.ToDictionary(converter => converter.Base);

    public Result<T> From<T>(object? content, IFormat format) {
        var context = new SerializerContext(typeof(T), types, format) { Content = content };
        if (content is Serialized serialized) {
            context.Key = serialized.Key;
            context.Content = serialized.Content;
        }
        var converter = byBase.TryGetValue(typeof(T), out var custom) ? custom : new Converter<T>();
        var result = converter.Run(context);
        return result.Error is { } error ? error : (T)result.Value;
    }
}
