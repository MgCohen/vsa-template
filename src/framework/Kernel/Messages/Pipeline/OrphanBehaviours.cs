namespace Umpire.Messages.Handlers;

using Umpire.Kernels;
using Umpire.Messages.Contracts;

sealed class OrphanBehaviours(AppTypes types, IReadOnlyList<Pipeline> pipelines, IReadOnlyList<Type> known) {
    const string KeepDefault = "- To keep the default pipeline: remove services.WithoutDefaultPipeline().";

    internal IEnumerable<string> Hooks() =>
        [.. Kinds().SelectMany(kind => types.Implementations(kind.Base)
            .Where(found => MessageScan.InModule(types, found.Implementation) && !IsAccepted(kind, found))
            .Select(found => HookText(kind, found)))];

    internal static string HandlerText(Type handler, Type message) {
        var name = TypeText.Of(message);
        return $"{handler.FullName} is a handler of {name}, and no pipeline takes it, "
            + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
            + "Do one of these:" + Environment.NewLine
            + $"- To give {name} its own pipeline: add new PipelineBuilder<{name}>()." + Environment.NewLine
            + KeepDefault;
    }

    static IEnumerable<BehaviourKind> Kinds() => [
        new(typeof(Validator<>), typeof(IValidation), "a validator", null),
        new(typeof(BeforeHook<>), typeof(IBeforeCall), "a before hook", "BeforeStep"),
        new(typeof(AfterHook<>), typeof(IAfterCall), "an after hook", "AfterStep"),
    ];

    bool IsAccepted(BehaviourKind kind, ServiceImplementation found) {
        var message = found.Service.GetGenericArguments()[0];
        return pipelines.Any(p => Uses(p.Definition, kind.Base)
            && p.Definition.Accepts(kind.Kind, found.Implementation) != Acceptance.Refuse
            && Meets(message, p.Message));
    }

    static bool Uses(PipelineDefinition definition, Type kindBase) =>
        definition.HookBases.Contains(kindBase) || definition.ValidatorBases.Contains(kindBase);

    bool Meets(Type message, Type pipelineMessage) =>
        MessageTypes.Reaches(message, pipelineMessage)
        || MessageTypes.Reaches(pipelineMessage, message)
        || known.Any(m => MessageTypes.Reaches(m, message) && MessageTypes.Reaches(m, pipelineMessage));

    static string HookText(BehaviourKind kind, ServiceImplementation found) {
        var name = TypeText.Of(found.Service.GetGenericArguments()[0]);
        var text = $"{found.Implementation.FullName} is {kind.Text} of {name}, and no pipeline accepts it, "
            + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
            + "Do one of these:" + Environment.NewLine
            + $"- To give {name} its own pipeline: add new PipelineBuilder<{name}>(), "
            + "and handle the message with a handler." + Environment.NewLine;
        if (kind.Step is { } step) {
            text += $"- To run it for each message that is a {name}: derive it from {step}<{name}>, "
                + $"and call services.AddPipelineStep<{found.Implementation.Name}>()." + Environment.NewLine;
        }
        return text + KeepDefault;
    }

    sealed record BehaviourKind(Type Base, Type Kind, string Text, string? Step);
}
