using System.Text.RegularExpressions;
using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class ParityBuildTests : ShopBuildTests {
    static readonly Regex RuleFinding =
        new(@"(?<file>[^\s(:]+\.cs)(?:\(\d+,\d+\))?: (?:warning|error) (?<finding>UMP02\d+: [^\[\r\n]*)", RegexOptions.Compiled);

    string Engine => Path.Combine(Workspace.Env["NUGET_PACKAGES"], "umpire.engine", LocalFeed.Version, "tools", "net8.0", "umpire-engine.dll");

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void The_type_check_of_the_compile_and_the_check_of_the_job_give_the_same_findings() {
        Write("App/Features/Orders/Domain/Shared/Order.cs", "namespace Shop.Features.Orders.Domain.Shared;\n\n"
            + "public sealed class Order {\n    public int Count { get; set; }\n}\n");

        var compile = BuildWithNoRestore("-p:UmpireEngine=false", "--no-incremental");
        var job = Workspace.Dotnet("exec", "--roll-forward", "LatestMajor", Engine, "jobs", "check", "--project", Workspace.Src,
            "--bin", Path.Combine(Workspace.Src, "artifacts", "bin", "Shop", "debug"));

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
