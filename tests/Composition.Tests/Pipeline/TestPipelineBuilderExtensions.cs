namespace Composition.Tests.Pipeline;

using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;
using Umpire.Vsa.Events;
using Umpire.Vsa.Requests;

public static class TestPipelineBuilderExtensions {
    public static PipelineBuilder CallsTestHandlers(this PipelineBuilder builder) =>
        builder
            .Calls(typeof(TestHandlerCall<,>))
            .CallsCommandHandlers()
            .CallsRequestHandlers()
            .CallsEventHandlers();
}
