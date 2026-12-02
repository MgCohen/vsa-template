namespace Umpire.Messages.Handlers;

readonly record struct HandlerKey(Type Handler, Type Message);

readonly record struct OwnedHandler(Pipeline Pipeline, RouteHandler Handler);

readonly record struct PipelineMessage(Pipeline Pipeline, Type Message);

readonly record struct IndexedPipeline(Pipeline Pipeline, int Index);
