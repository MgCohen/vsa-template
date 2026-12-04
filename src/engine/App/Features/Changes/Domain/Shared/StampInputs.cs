namespace Changes.Domain.Shared;

using Umpire.CheckModel;
using System.Text;

public sealed record StampInputs(
    string Engine, string Run, string Target, string Definition, IReadOnlyList<StampInput> Facts,
    IReadOnlyList<StampInput> Configs, IReadOnlyList<StampInput> Bin) {
    const string LineFeed = "\n";

    public static StampInputs Of(StampState state, string engine, string run, string target, IReadOnlyList<StampInput> bin) =>
        new(engine, run, target, state.Definition, state.Facts, state.Configs, bin);

    public string Value() {
        var lines = new List<string> { "engine|" + Engine, "run|" + Run, "target|" + Target, "definition|" + Definition };
        lines.AddRange(Named("facts", Facts));
        lines.AddRange(Named("config", Configs));
        lines.AddRange(Named("bin", Bin));
        return PlatformPolyfills.Sha256Hex(Encoding.UTF8.GetBytes(string.Join(LineFeed, lines)));
    }

    static IEnumerable<string> Named(string kind, IReadOnlyList<StampInput> inputs) =>
        inputs.OrderBy(t => t.Name, StringComparer.Ordinal).Select(t => $"{kind}|{t.Name}|{t.Hash}");
}
