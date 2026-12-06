namespace Facts.Infrastructure.Json;

using System.Text.Json;
using Umpire.Architecture;

public sealed class TagConverter(TagTypes tags) : TextConverter<ITag> {
    protected override ITag Parse(string text) {
        try {
            return tags.Parse(text);
        } catch (FormatException e) {
            throw new JsonException(e.Message, e);
        }
    }

    protected override string Format(ITag value) => tags.Name(value);
}
