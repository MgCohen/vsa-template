namespace Facts.Infrastructure.Json;

using System.Text.Json;
using Umpire.Architecture;

public sealed class TypeRefConverter : TextConverter<TypeRef> {
    protected override TypeRef Parse(string text) {
        try {
            return TypeRef.Parse(text);
        } catch (FormatException e) {
            throw new JsonException(e.Message, e);
        }
    }

    protected override string Format(TypeRef value) => value.ToString();
}
