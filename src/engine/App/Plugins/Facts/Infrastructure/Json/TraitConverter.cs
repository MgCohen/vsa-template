namespace Facts.Infrastructure.Json;

using System.Text.Json;
using Umpire.CheckModel;

public sealed class TraitConverter : TextConverter<Trait> {
    protected override Trait Parse(string text) {
        try {
            return Trait.Parse(text);
        } catch (FormatException e) {
            throw new JsonException(e.Message, e);
        }
    }

    protected override string Format(Trait value) => value.Text;
}
