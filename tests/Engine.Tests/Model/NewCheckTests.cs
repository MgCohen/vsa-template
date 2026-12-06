namespace CheckModel.Tests;

using Engine.Tests;
using Jobs.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Operations.Contracts.Requests;
using Operations.Domain.Shared;
using Umpire.Kernels;
using Umpire.CheckModel;
using CheckModel.Tests.Probe;
using UmpireEngine;

// A new rule check is one ArchCheck class. The report flow gives its findings to each output with no change:
// the console lines, the findings file and the code list of the analyzer.
public sealed class NewCheckTests {
    const string ProbeCode = ProbeCheck.ProbeCode;

    [Test]
    public async Task The_findings_of_a_new_check_reach_the_console_and_the_findings_file() {
        using var temp = new TempState();
        ModelJobTests.Save(temp, Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));
        var file = Path.Combine(temp.Block, "out", "probe.sarif");

        var report = await Run(temp.Block, file);

        var line = ConsoleReport.Of(report).Lines
            .Single(l => l.Contains(ProbeCode, StringComparison.Ordinal) && l.Contains("Screen", StringComparison.Ordinal));
        var finding = FindingsFile.Read(file)!.Single(f => f.Code == ProbeCode && f.Subject == Samples.Ref("Screen"));
        Assert.Multiple(() => {
            Assert.That(line, Does.Contain($"error {ProbeCode}: Sample.Screen is a probe."));
            Assert.That(finding.Subject, Is.EqualTo(Samples.Ref("Screen")));
            Assert.That(finding.Rule, Is.EqualTo("probe rule"));
            Assert.That(finding.Kind, Is.EqualTo(FindingKind.Rule));
            Assert.That(finding.Block, Is.EqualTo(Path.GetFullPath(temp.Block)));
            Assert.That(finding.Data, Is.EqualTo(new Dictionary<string, string> { ["probe"] = "yes" }));
        });
    }

    [Test]
    public async Task With_no_findings_option_the_job_writes_findings_sarif_in_the_bin_folder() {
        using var temp = new TempState();
        ModelJobTests.Save(temp, Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));

        await Run(temp.Block, findings: null);

        Assert.That(FindingsFile.Read(Path.Combine(temp.Block, FindingsFile.Name))!.Select(f => f.Code), Does.Contain(ProbeCode));
    }

    static async Task<JobReport> Run(string block, string? findings) {
        using var host = new EngineTestApp([.. RunEngineTests.EngineModules(), new ProbeModule()]).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var values = new Dictionary<string, string?> { ["project"] = block, ["bin"] = block, ["block"] = block, ["model"] = "true" };
        if (findings is not null) {
            values["findings"] = findings;
        }
        var result = await scope.ServiceProvider.SendAsync(new Operation("jobs/check", values));
        Assert.That(result.Error, Is.Null, result.Error?.Message);
        return (JobReport)result.Value!;
    }
}
