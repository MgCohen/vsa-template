namespace Facts.Infrastructure.Json;

using System.Text.Json;
using Umpire.Architecture;

public sealed class AccessConverter : TextConverter<Access> {
    static readonly IReadOnlyList<Access> values = [Access.Internal, Access.Public];

    protected override Access Parse(string text) =>
        values.FirstOrDefault(value => value.ToString() == text)
        ?? throw new JsonException($"{text} is not an access. The values are {string.Join(" and ", values)}.");

    protected override string Format(Access value) => value.ToString();
}
