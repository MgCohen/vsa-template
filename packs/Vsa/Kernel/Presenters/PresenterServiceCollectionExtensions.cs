namespace Umpire.Vsa.Presenters;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Contracts.Events;

public static class PresenterServiceCollectionExtensions {
    public static IServiceCollection AddPresenters(this IServiceCollection services, AppTypes types) {
        EnsureEachPresenterIsScoped(types.Implementations(typeof(Presenter)));
        services.AddSingleton<Sessions>();
        services.AddScoped<Session>();
        services.AddPipeline(new PipelineBuilder<IntegrationEvent>()
            .HandlersOf(typeof(Presenter))
            .CallsPresenters()
            .ValidatorsOf(typeof(PresenterValidator<>))
            .HandlersFrom<SessionPresenters>()
            .Runner<SessionRunner>());
        return services;
    }

    public static IServiceCollection TrackPresenters(this IServiceCollection services) {
        for (var i = 0; i < services.Count; i++) {
            if (services[i] is { IsKeyedService: false, Lifetime: ServiceLifetime.Scoped } descriptor
                && descriptor.ImplementationType is { } type
                && descriptor.ServiceType == type
                && !type.IsAbstract
                && typeof(Presenter).IsAssignableFrom(type)) {
                services[i] = new ServiceDescriptor(type, provider => Tracked(provider, type), ServiceLifetime.Scoped);
            }
        }
        return services;
    }

    static Presenter Tracked(IServiceProvider scope, Type type) {
        var presenter = (Presenter)ActivatorUtilities.CreateInstance(scope, type);
        scope.GetRequiredService<Session>().Track(presenter);
        return presenter;
    }

    static void EnsureEachPresenterIsScoped(IEnumerable<ServiceImplementation> presenters) {
        foreach (var presenter in presenters.Select(p => p.Implementation)) {
            if (MarkedTypes.LifetimeOf(presenter) is var lifetime and not ServiceLifetime.Scoped) {
                throw new InvalidOperationException(
                    $"{presenter.FullName} is a presenter with the lifetime {lifetime}. "
                    + "A presenter is scoped: one instance for each session. "
                    + "Remove the lifetime from its [AutoRegister].");
            }
        }
    }
}
