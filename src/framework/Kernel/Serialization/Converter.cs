namespace Umpire.Serialization;

using System.Text.Json;
using System.Text.Json.Nodes;
using Umpire.Messages.Contracts;

abstract class Converter {
    internal abstract Type Base { get; }

    internal abstract Result<Type> TypeOf(SerializerContext context);

    internal abstract Result<object> Make(Type type, SerializerContext context);
}

class Converter<TBase> : Converter {
    internal override Type Base => typeof(TBase);

    internal override Result<Type> TypeOf(SerializerContext context) => GetType(context);

    internal override Result<object> Make(Type type, SerializerContext context) {
        var values = GetValues(type, context);
        if (values.Error is { } notRead) {
            return notRead;
        }
        var bound = Bind(type, values.Value);
        return bound.Error is { } notBound ? notBound : bound.Value!;
    }

    protected virtual Result<Type> GetType(SerializerContext context) =>
        context.Base is { IsAbstract: false, IsInterface: false } ? context.Base : Find(context);

    protected virtual Result<JsonNode> GetValues(Type type, SerializerContext context) {
        try {
            return context.Format.Read(context.Content);
        } catch (Exception e) when (e is JsonException or ArgumentException or FormatException) {
            return SerializerErrors.NotValid(e.Message);
        }
    }

    protected virtual Result<TBase> Bind(Type type, JsonNode values) {
        var bound = SerializerJson.Bind(type, values);
        return bound.Error is { } error ? error : (TBase)bound.Value;
    }

    static Result<Type> Find(SerializerContext context) {
        var types = context.Types.Declared().Where(context.Base.IsAssignableFrom).ToList();
        if (context.Key is null && types.Count == 1) {
            return types[0];
        }
        var keyed = types
            .SelectMany(type => TypeKeys.Of(type, context.Base, context.Types)
                .Distinct()
                .Select(key => new KeyedType(key, type)))
            .ToList();
        var found = keyed.Where(k => string.Equals(k.Key, context.Key, StringComparison.OrdinalIgnoreCase))
            .Select(k => k.Type)
            .Distinct()
            .ToList();
        return found.Count switch {
            1 => found[0],
            0 => SerializerErrors.NotFound(context.Base, context.Key, keyed.Select(k => k.Key).Distinct()),
            _ => SerializerErrors.Ambiguous(context.Base, context.Key!, found),
        };
    }

    sealed record KeyedType(string Key, Type Type);
}
