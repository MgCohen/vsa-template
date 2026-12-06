namespace CheckModel.Tests.Probe;

using Microsoft.Extensions.DependencyInjection;
using Operations.Domain.Shared;
using Umpire.CheckModel;
using Umpire.Kernels;

// The module of the probe check. Its namespace gives it its own module name.
public sealed class ProbeModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<ArchCheck, ProbeCheck>();
}

public sealed class ProbeCheck : ArchCheck {
    public const string ProbeCode = "UMP029901";

    static readonly Code probe = new(ProbeCode, "A type is a probe");

    public override IReadOnlyList<Code> Codes => [probe];

    public override void Check(CheckInput input, Report report) {
        foreach (var type in input.Model.Types) {
            report.Add(new Finding(probe.Id, FindingSeverity.Error, $"{type.Ref.FullName} is a probe.", Subject: type.Ref) {
                Rule = "probe rule",
                Data = new Dictionary<string, string> { ["probe"] = "yes" },
            }, isSure: true);
        }
    }
}
