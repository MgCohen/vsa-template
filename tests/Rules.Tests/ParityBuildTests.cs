using System.Text.RegularExpressions;
using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class ParityBuildTests : ShopBuildTests {
    static readonly Regex RuleFinding =
        new(@"(?<file>[^\s(:]+\.cs)(?:\(\d+,\d+\))?: (?:warning|error) (?<finding>UMP02\d+: [^\[\r\n]*)", RegexOptions.Compiled);

    string Engine => Path.Combine(Workspace.Env["NUGET_PACKAGES"], "umpire.engine", LocalFeed.Version, "tools", "net8.0", "umpire-engine.dll");

    [Test]
    public void The_type_check_of_the_compile_and_the_check_of_the_job_give_the_same_findings() {
        Write("App/Features/Billing/Domain/Invoice.cs", "namespace Shop.Features.Billing.Domain;\n\npublic sealed class Invoice;\n");
        Write("App/Features/Orders/Domain/Order.cs", "namespace Shop.Features.Orders.Domain;\n\n"
            + "public sealed class Order {\n    public object Bill() => new Shop.Features.Billing.Domain.Invoice();\n}\n");
        Write("App/Features/Orders/Utils/Clock.cs", "namespace Shop.Features.Orders.Utils;\n\npublic sealed class Clock;\n");

        var compile = BuildWithNoRestore("-p:UmpireEngine=false", "--no-incremental");
        var job = Workspace.Dotnet("exec", "--roll-forward", "LatestMajor", Engine, "jobs", "check", "--project", Workspace.Src,
            "--bin", Path.Combine(Workspace.Src, "artifacts", "bin", "Shop", "debug"));

        Assert.Multiple(() => {
            Assert.That(Findings(compile), Has.Some.StartsWith("Order.cs UMP020101").And.Some.StartsWith("Clock.cs UMP020202"), compile.Output);
            Assert.That(Findings(job), Is.EqualTo(Findings(compile)), job.Output);
        });
    }

    static IReadOnlyList<string> Findings(DotnetResult result) =>
        [.. RuleFinding.Matches(result.Output)
            .Select(match => $"{Path.GetFileName(match.Groups["file"].Value)} {match.Groups["finding"].Value.Trim()}")
            .Distinct().Order(StringComparer.Ordinal)];
}
