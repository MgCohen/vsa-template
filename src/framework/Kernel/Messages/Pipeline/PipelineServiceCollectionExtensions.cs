namespace Umpire.Messages.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umpire.Messages.Contracts;

public static class PipelineServiceCollectionExtensions {
    public static IServiceCollection AddPipeline(this IServiceCollection services, PipelineBuilder builder) {
        if (builder is null) {
            throw new ArgumentNullException(nameof(builder));
        }
        var definition = builder.Definition();
        if (!MessageTypes.IsMessage(definition.Message)) {
            throw new ArgumentException(
                $"{definition.Message.FullName} is not a message, so it has no pipeline on the bus. "
                + "A pipeline type implements IMessage, or it is an open generic message type, for example IRequest<>.",
                nameof(builder));
        }
        if (services.Any(d => d.ImplementationInstance is PipelineDefinition other && other.SameTargetAs(definition))) {
            throw new InvalidOperationException(
                $"Two pipelines are registered for {definition.Message.FullName} with the same filters, "
                + "so each behaviour of one matches the other in the same way. "
                + "Give the second pipeline a narrower message type, or other filters with Where or Filter. "
                + "AcrossScopes() is not a filter.");
        }
        services.AddSingleton(definition);
        services.AddBus();
        return services;
    }

    public static IServiceCollection AddHubStep<TStep>(this IServiceCollection services, int priority = 0) where TStep : HubStep {
        if (services.Any(d => d.ImplementationInstance is HubStepEntry entry && entry.Step == typeof(TStep))) {
            throw new InvalidOperationException($"{typeof(TStep).FullName} is already a hub step. Add each hub step one time.");
        }
        services.AddSingleton(new HubStepEntry(typeof(TStep), priority));
        services.AddBus();
        return services;
    }

    public static IServiceCollection AddPipelineStep<TStep>(this IServiceCollection services, int priority = Pipeline.ValidationPriority)
        where TStep : class {
        var step = typeof(TStep);
        if (!typeof(BeforeStep).IsAssignableFrom(step) && !typeof(AfterStep).IsAssignableFrom(step)) {
            throw new ArgumentException($"{step.FullName} is not a before step or an after step.", nameof(TStep));
        }
        if (services.Any(d => d.ImplementationInstance is AddedStep added && added.Step.Step == step)) {
            throw new InvalidOperationException($"{step.FullName} is already a step of each pipeline. Add each step one time.");
        }
        services.AddSingleton(new AddedStep(new PipelineStep(step, priority), typeof(BeforeStep).IsAssignableFrom(step)));
        services.AddBus();
        return services;
    }

    public static IServiceCollection AddAfterHandled<THandler>(this IServiceCollection services, Action<THandler> call)
        where THandler : class {
        if (call is null) {
            throw new ArgumentNullException(nameof(call));
        }
        services.AddSingleton(new AfterHandledCall(typeof(THandler), call, handler => call((THandler)handler)));
        services.AddBus();
        return services;
    }

    public static IServiceCollection StopOnThrow(this IServiceCollection services, ThrowStop throwStop) {
        SettingsOf(services).ThrowStop = throwStop;
        return services.AddBus();
    }

    public static IServiceCollection AddDefaultPipeline(this IServiceCollection services, PipelineBuilder builder) {
        var definition = (builder ?? throw new ArgumentNullException(nameof(builder))).Definition();
        if (definition.Message != typeof(IMessage)) {
            throw new ArgumentException(
                $"The default pipeline takes each message, so its type is IMessage, not {definition.Message.FullName}. "
                + "Use new PipelineBuilder<IMessage>().",
                nameof(builder));
        }
        var settings = SettingsOf(services);
        settings.DefaultPipeline = definition;
        settings.WithoutDefaultPipeline = false;
        return services.AddBus();
    }

    public static IServiceCollection WithoutDefaultPipeline(this IServiceCollection services) {
        var settings = SettingsOf(services);
        settings.DefaultPipeline = null;
        settings.WithoutDefaultPipeline = true;
        return services.AddBus();
    }

    static BusSettings SettingsOf(IServiceCollection services) {
        if (services.Select(d => d.ImplementationInstance).OfType<BusSettings>().FirstOrDefault() is { } found) {
            return found;
        }
        var settings = new BusSettings();
        services.AddSingleton(settings);
        return settings;
    }

    public static IServiceCollection AddBus(this IServiceCollection services) {
        SettingsOf(services);
        services.TryAddSingleton(provider => new Pipelines(
            provider, provider.GetServices<PipelineDefinition>(), provider.GetServices<HubStepEntry>(),
            provider.GetServices<AfterHandledCall>(), provider.GetServices<AddedStep>(),
            provider.GetRequiredService<BusSettings>()));
        services.TryAddScoped<ScopeContext>();
        services.TryAddScoped<Bus>();
        services.TryAddScoped<IBus>(provider => provider.GetRequiredService<Bus>());
        return services;
    }
}
