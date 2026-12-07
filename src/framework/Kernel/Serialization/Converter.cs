namespace Umpire.Serialization;

using System.Text.Json;
using System.Text.Json.Nodes;
using Umpire.Messages.Contracts;

abstract class Converter {
    internal abstract Type Base { get; }

    internal abstract Result<object> Run(SerializerContext context);
}

class Converter<TBase> : Converter {
    internal override Type Base => typeof(TBase);

    internal override Result<object> Run(SerializerContext context) {
        var type = GetType(context);
        if (type.Error is { } notFound) {
            return notFound;
        }
        var values = GetValues(type.Value, context);
        if (values.Error is { } notRead) {
            return notRead;
        }
        var bound = Bind(type.Value, values.Value);
        return bound.Error is { } notBound ? notBound : bound.Value!;
    }

    protected virtual Result<Type> GetType(SerializerContext context) =>
        typeof(TBase) is { IsAbstract: false, IsInterface: false } ? typeof(TBase) : Find(context);

    protected virtual IEnumerable<string> KeysOf(Type type, SerializerContext context) =>
        TypeKeys.Of(type, typeof(TBase), context.Types);

    protected virtual Result<JsonNode> GetValues(Type type, SerializerContext context) {
        try {
            return context.Format.Read(context.Content);
        } catch (JsonException e) {
            return SerializerErrors.NotValid(e.Message);
        }
    }

    protected virtual Result<TBase> Bind(Type type, JsonNode values) {
        var bound = SerializerJson.Bind(type, values);
        return bound.Error is { } error ? error : (TBase)bound.Value;
    }

    Result<Type> Find(SerializerContext context) {
        var keyed = context.Types.Declared()
            .Where(typeof(TBase).IsAssignableFrom)
            .SelectMany(type => KeysOf(type, context).Distinct().Select(key => new KeyedType(key, type)))
            .ToList();
        var found = keyed.Where(k => string.Equals(k.Key, context.Key, StringComparison.OrdinalIgnoreCase))
            .Select(k => k.Type)
            .Distinct()
            .ToList();
        return found.Count switch {
            1 => found[0],
            0 => SerializerErrors.NotFound(typeof(TBase), context.Key, keyed.Select(k => k.Key).Distinct()),
            _ => SerializerErrors.Ambiguous(typeof(TBase), context.Key!, found),
        };
    }

    sealed record KeyedType(string Key, Type Type);
}
