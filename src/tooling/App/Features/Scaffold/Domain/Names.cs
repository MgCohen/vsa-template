namespace Umpire.Cli.Features.Scaffold.Domain;

using System.Text.RegularExpressions;
using Umpire.Cli.Plugins.Commands.Domain.Shared;

static partial class Names {
    static readonly string[] namesThatBreakTheBuild =
        ["App", "Views", "Pages", "Home", "Features", "Plugins", "Pack", "Packs", "System", "Microsoft"];

    static readonly string[] templateSampleNames =
        [Templates.App, Templates.Module, Templates.Request, Templates.Command, Templates.Plugin, Templates.Pack];

    public static string Check(string name, string kind, IReadOnlyList<string>? forbiddenSuffixes = null) {
        if (!PascalCase().IsMatch(name)) {
            throw new UmpireException(
                $"The {kind} name '{name}' is not valid. Use a PascalCase C# identifier, for example CreateInvoice.");
        }
        if (name.StartsWith("Umpire", StringComparison.Ordinal) || namesThatBreakTheBuild.Contains(name)) {
            throw new UmpireException(
                $"The {kind} name '{name}' is reserved. "
                + $"Names cannot start with Umpire or be one of: {string.Join(", ", namesThatBreakTheBuild)}.");
        }
        foreach (var sample in templateSampleNames) {
            if (name.Contains(sample, StringComparison.Ordinal)) {
                throw new UmpireException(
                    $"The {kind} name '{name}' contains the template name {sample}. Use a different name.");
            }
        }
        foreach (var suffix in forbiddenSuffixes ?? []) {
            if (name.EndsWith(suffix, StringComparison.Ordinal)) {
                throw new UmpireException(
                    $"The {kind} name '{name}' ends with {suffix}. "
                    + $"Give the name without the suffix, for example {name[..^suffix.Length]}.");
            }
        }
        return name;
    }

    [GeneratedRegex("^[A-Z][A-Za-z0-9]*$")]
    private static partial Regex PascalCase();
}
