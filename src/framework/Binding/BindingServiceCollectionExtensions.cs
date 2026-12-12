namespace Umpire.Binding;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

// Registers the binder and the factories. Each factory is transient, so it resolves from the scope that resolves it.
// The first registration of a type wins: a call does not replace a factory or a product that exists.
// Each factory binds its product if the product is IBindable<T>.
// Each registration is a closed type, so the container closes no open generic at run time.
public static class BindingServiceCollectionExtensions {
    // Registers IBinder. It is transient, so the binder that a scope resolves gives the services of that scope.
    // Each AddFactory call registers it too.
    public static IServiceCollection AddBinding(this IServiceCollection services) {
        Registry(services);
        return services;
    }

    // Registers IFactory<T> and T. If T has no registration, T is transient. Create resolves T.
    public static IServiceCollection AddFactory<T>(this IServiceCollection services) where T : class {
        var registry = Registry(services);
        AddProduct(services, typeof(T));
        AddFactory(services, registry, provider => provider.GetRequiredService<T>());
        return services;
    }

    // Registers IFactory<T>, which calls create. The container does not keep the products, so the caller owns them.
    public static IServiceCollection AddFactory<T>(this IServiceCollection services, Func<IServiceProvider, T> create)
        where T : class {
        if (create is null) {
            throw new ArgumentNullException(nameof(create));
        }
        AddFactory(services, Registry(services), create);
        return services;
    }

    // Registers IFactory<T>, which calls create with one service. Create resolves the service on each call.
    public static IServiceCollection AddFactory<T, TService>(this IServiceCollection services, Func<TService, T> create)
        where T : class where TService : notnull {
        if (create is null) {
            throw new ArgumentNullException(nameof(create));
        }
        AddFactory(services, Registry(services), provider => create(provider.GetRequiredService<TService>()));
        return services;
    }

    // Registers IFactory<TArg, T>, which calls create. The container does not keep the products, so the caller owns them.
    public static IServiceCollection AddFactory<TArg, T>(this IServiceCollection services, Func<IServiceProvider, TArg, T> create)
        where T : class {
        if (create is null) {
            throw new ArgumentNullException(nameof(create));
        }
        var registry = Registry(services);
        services.TryAddTransient<IFactory<TArg, T>>(provider =>
            new DelegateFactory<TArg, T>(provider, create, provider.GetRequiredService<IBinder>()));
        registry.Add(typeof(T), (provider, arg) => provider.GetRequiredService<IFactory<TArg, T>>().Create((TArg)arg));
        return services;
    }

    // Registers TFactory as IFactory<T>. If TFactory has no registration, it is transient. To keep one instance,
    // for example a pool, register TFactory as a singleton or scoped before this call.
    public static IServiceCollection AddFactory<T, TFactory>(this IServiceCollection services)
        where T : class where TFactory : class, IFactory<T> {
        var registry = Registry(services);
        AddProduct(services, typeof(TFactory));
        AddFactory(services, registry, provider => provider.GetRequiredService<TFactory>().Create());
        return services;
    }

    static void AddFactory<T>(IServiceCollection services, FactoryRegistry registry, Func<IServiceProvider, T> create)
        where T : class {
        services.TryAddTransient<IFactory<T>>(provider =>
            new DelegateFactory<T>(provider, create, provider.GetRequiredService<IBinder>()));
        registry.Add(typeof(T), provider => provider.GetRequiredService<IFactory<T>>().Create());
    }

    // The registry of the factories and the binder, one time for each service collection.
    static FactoryRegistry Registry(IServiceCollection services) {
        if (services is null) {
            throw new ArgumentNullException(nameof(services));
        }
        foreach (var registered in services) {
            if (registered.ServiceType == typeof(FactoryRegistry) && registered.ImplementationInstance is FactoryRegistry found) {
                return found;
            }
        }
        var registry = new FactoryRegistry();
        services.AddSingleton(registry);
        services.TryAddTransient<IBinder>(provider => new Binder(provider, registry));
        return registry;
    }

    // Registers the type as a transient of itself if it has no registration. A disposable transient stops the start.
    static void AddProduct(IServiceCollection services, Type type) {
        services.TryAdd(ServiceDescriptor.Transient(type, type));
        var used = services.Last(registered => registered.ServiceType == type && !registered.IsKeyedService);
        EnsureNoDisposableTransient(used);
    }

    // The container keeps each disposable transient until its scope ends, so each Create would keep one more object.
    static void EnsureNoDisposableTransient(ServiceDescriptor descriptor) {
        if (descriptor.Lifetime != ServiceLifetime.Transient) {
            return;
        }
        var type = descriptor.ImplementationType ?? descriptor.ImplementationInstance?.GetType() ?? descriptor.ServiceType;
        // IAsyncDisposable by name: on netstandard2.0 the type is in Microsoft.Bcl.AsyncInterfaces, which is not a reference.
        if (typeof(IDisposable).IsAssignableFrom(type) || type.GetInterface("System.IAsyncDisposable") is not null) {
            throw new InvalidOperationException(
                $"{type.FullName} is a transient that is IDisposable. The scope keeps each disposable transient until "
                + "it ends, so each Create keeps one more object. Register it as scoped or singleton before AddFactory, "
                + "or make it not IDisposable.");
        }
    }

    sealed class DelegateFactory<T>(IServiceProvider provider, Func<IServiceProvider, T> create, IBinder binder)
        : IFactory<T> where T : class {
        public T Create() {
            var product = create(provider);
            binder.Bind(product);
            return product;
        }
    }

    sealed class DelegateFactory<TArg, T>(IServiceProvider provider, Func<IServiceProvider, TArg, T> create, IBinder binder)
        : IFactory<TArg, T> where T : class {
        public T Create(TArg arg) {
            var product = create(provider, arg);
            binder.Bind(product);
            return product;
        }
    }
}
