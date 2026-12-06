namespace Jobs.Slices.CompileJob;

using CodeCheck.Slices.CheckCode;
using Facts.Domain.Shared.Compile;
using Model.Slices.CheckCompilation;
using Model.Slices.SaveFacts;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;

sealed class CompileJobHandler(IBus bus, OperationLog log)
    : RequestHandler<CompileJobRequest, CompileJobReport> {
    public override async Task<Result<CompileJobReport>> HandleAsync(IEnvelope<CompileJobRequest> envelope) {
        var job = envelope.Message;
        var ct = envelope.Cancellation;
        if (job.Stage == CompileStage.Load) {
            return await CodesOf(job, ct);
        }
        var checksTypes = job.Stage != CompileStage.End
            && await bus.Publish(new CheckCodeCommand(job.Project, job.Stage, job.File, job.Type), ct) is { IsSuccess: true } code
            && code.Value.ChecksTypes;
        var inModel = job.Stage != CompileStage.File
            && await bus.Publish(new CheckCompilationCommand(job.Project, job.Stage, job.Type), ct)
                is { IsSuccess: true } types
            && types.Value.InModel;
        if (job.Stage == CompileStage.End) {
            await bus.Publish(new SaveFactsCommand(job.Project, job.HasErrors), ct);
        }
        return new CompileJobReport(ReportMode.Warn, [.. log.Findings], inModel, checksTypes || inModel);
    }

    async Task<Result<CompileJobReport>> CodesOf(CompileJobRequest job, CancellationToken ct) {
        var code = await bus.Publish(new CheckCodeCommand(job.Project, job.Stage), ct);
        var types = await bus.Publish(new CheckCompilationCommand(job.Project, job.Stage), ct);
        if (!code.IsSuccess || !types.IsSuccess) {
            return (code.Error ?? types.Error)!;
        }
        return new CompileJobReport(ReportMode.Warn, [.. log.Findings], false, false) {
            Codes = [.. code.Value.Codes, .. types.Value.Codes],
        };
    }
}
