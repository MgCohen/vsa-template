using System.Text.RegularExpressions;
using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class SeverityBuildTests : ShopBuildTests {
    static readonly Regex RuleFinding =
        new(@"(?<file>[^\s(:]+\.cs)(?:\(\d+,\d+\))?: (?:warning|error) (?<finding>UMP02\d+: [^\[\r\n]*)", RegexOptions.Compiled);

    string Engine => Path.Combine(Workspace.Env["NUGET_PACKAGES"], "umpire.engine", LocalFeed.Version, "tools", "net8.0", "umpire-engine.dll");

    [Test]
    public void A_finding_is_a_warning_by_default_also_with_TreatWarningsAsErrors() {
        Write("Definition/ShopDefinition.cs", Failing);

        Passes(BuildWithNoRestore("-p:TreatWarningsAsErrors=true"), "warning UMP020303");

        Write(".umpireconfig", "umpire.check.mode = \"Error\"\n");

        Fails(BuildWithNoRestore(), "error UMP020303");
    }

    [Test]
    public void An_analyzer_finding_is_a_warning_by_default_also_with_TreatWarningsAsErrors() {
        const string request = """
            namespace Shop.Features.Orders.Slices.Peek;

            using Umpire.Messages.Contracts;

            public sealed class PeekRequest : IRequest<PeekResponse> {
                public static string Route => "x";
            }

            public sealed record PeekResponse : IResponse;
            """;
        Write("App/Features/Orders/Slices/Peek/PeekRequest.cs", request);

        Passes(BuildWithNoRestore("-p:UmpireCheck=false", "--no-incremental", "-p:TreatWarningsAsErrors=true"), "warning UMP010201");

        Write(".umpireconfig", "umpire.UMP010201.severity = \"error\"\n");

        Fails(BuildWithNoRestore("-p:UmpireCheck=false", "--no-incremental", "-p:TreatWarningsAsErrors=true"), "error UMP010201");
    }

    [Test]
    public void The_type_check_of_the_compile_and_the_check_of_the_job_give_the_same_findings() {
        Write("App/Features/Orders/Domain/Shared/Order.cs", "namespace Shop.Features.Orders.Domain.Shared;\n\n"
            + "public sealed class Order {\n    public int Count { get; set; }\n}\n");

        var compile = BuildWithNoRestore("-p:UmpireEngine=false", "--no-incremental");
        var entries = Workspace.Dotnet(DefinitionEntries.Arguments("Shop.csproj")).EnsureSuccess();
        var job = Workspace.Dotnet("exec", "--roll-forward", "LatestMajor", Engine, "jobs", "check", "--project", Workspace.Src,
            "--bin", Path.Combine(Workspace.Src, "artifacts", "bin", "Shop", "debug"),
            "--definitions", DefinitionEntries.Joined(entries));

        Assert.Multiple(() => {
            Assert.That(Findings(compile), Has.Some.StartsWith("Order.cs UMP020303"), compile.Output);
            Assert.That(Findings(job), Is.EqualTo(Findings(compile)), job.Output);
        });
    }

    static IReadOnlyList<string> Findings(DotnetResult result) =>
        [.. RuleFinding.Matches(result.Output)
            .Select(match => $"{Path.GetFileName(match.Groups["file"].Value)} {match.Groups["finding"].Value.Trim()}")
            .Distinct().Order(StringComparer.Ordinal)];
}
