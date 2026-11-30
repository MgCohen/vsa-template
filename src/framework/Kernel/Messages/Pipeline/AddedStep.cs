namespace Umpire.Messages.Handlers;

sealed record AddedStep(PipelineStep Step, bool Before);
