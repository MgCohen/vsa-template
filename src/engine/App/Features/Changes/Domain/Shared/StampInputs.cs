namespace Changes.Domain.Shared;

using Umpire.CheckModel;
using System.Text;

public sealed record StampInputs(
    string Engine, string Definition, IReadOnlyList<StampText> Facts, IReadOnlyList<StampText> Configs, string Target) {
    const string CarriageReturn = "\r\n";
    const string LineFeed = "\n";

    public static StampInputs Of(StampState state, string engine, string target) =>
        new(engine, state.Definition, state.Facts, state.Configs, target);

    public string Value() {
        var lines = new List<string> { "engine|" + Engine, "target|" + Target, "definition|" + Lines(Definition) };
        lines.AddRange(Named("facts", Facts));
        lines.AddRange(Named("config", Configs));
        return PlatformPolyfills.Sha256Hex(Encoding.UTF8.GetBytes(string.Join(LineFeed, lines)));
    }

    static IEnumerable<string> Named(string kind, IReadOnlyList<StampText> texts) =>
        texts.OrderBy(t => t.Name, StringComparer.Ordinal).Select(t => $"{kind}|{t.Name}|{Lines(t.Text)}");

    static string Lines(string text) => text.Replace(CarriageReturn, LineFeed);
}
