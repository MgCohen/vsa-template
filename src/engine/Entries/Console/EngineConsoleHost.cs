namespace UmpireEngine;

using Facts.Infrastructure;
using Operations.Contracts.Requests;
using Operations.Domain.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umpire.Hosts.Console;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Composition;

public sealed class EngineConsoleHost : ConsoleHost {
    static readonly string[] JobWords = ["jobs", "build"];
    ReportMode? mismatch;

    public EngineConsoleHost(string[] args) : base(args) {
    }

    protected override IServiceCollection CreateServices() {
        if (HookMismatch.HasNoJobWord(Args)) {
            mismatch = HookMismatch.Mode(HostArguments.Read(Args));
            Args = [.. JobWords];
        }
        return base.CreateServices();
    }

    protected override void Start(IServiceProvider services, AppStop stop) {
        if (mismatch is { } mode) {
            stop.Request(ConsoleReport.Write(mode, [HookMismatch.Finding]));
            return;
        }
        base.Start(services, stop);
    }

    protected override void Configure(IServiceCollection services, AppTypes types) {
        base.Configure(services, types);
        services.AddSingleton<IFactSource<DefinitionQuery, IDefinitionLoader>, DefinitionSource>();
        services.Replace(ServiceDescriptor.Singleton<IOperationConverter>(
            RequestConverter.Of(types, IsJobRequest)));
    }

    static bool IsJobRequest(Type request) {
        for (var type = request; type is not null; type = type.BaseType) {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(JobRequest<>)) {
                return true;
            }
        }
        return false;
    }

    protected override int ExitCodeOf(IMessageResult result) =>
        result.Value is JobReport report ? ConsoleReport.Write(report) : base.ExitCodeOf(result);
}
