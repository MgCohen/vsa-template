namespace Composition.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Binding;

public sealed class FactoryTests {
    [Test]
    public void A_simple_factory_gives_one_service_to_the_function() {
        using var provider = new ServiceCollection().AddSingleton<Name>()
            .AddFactory<Greeting, Name>(name => new Greeting($"Hello {name.Value}")).BuildServiceProvider();

        Assert.That(provider.GetRequiredService<IFactory<Greeting>>().Create(), Is.EqualTo(new Greeting("Hello Ada")));
    }

    [Test]
    public void A_simple_factory_resolves_the_service_on_each_create() {
        using var provider = new ServiceCollection().AddTransient<Name>()
            .AddFactory<Greeting, Name>(name => new Greeting($"Hello {name.GetHashCode()}")).BuildServiceProvider();
        var factory = provider.GetRequiredService<IFactory<Greeting>>();
        var first = factory.Create();

        Assert.That(factory.Create(), Is.Not.EqualTo(first));
    }

    [Test]
    public void A_simple_factory_resolves_scoped_services_from_the_scope_that_resolved_it() {
        using var provider = new ServiceCollection().AddScoped<Name>()
            .AddFactory<Greeting, Name>(name => new Greeting($"Hello {name.Value}"))
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<Name>().Value = "Grace";

        var greeting = scope.ServiceProvider.GetRequiredService<IFactory<Greeting>>().Create();

        Assert.That(greeting, Is.EqualTo(new Greeting("Hello Grace")));
    }

    [Test]
    public void AddFactory_registers_the_product_and_Create_resolves_it_with_its_dependencies() {
        using var provider = Build(services => services.AddFactory<Counter>());

        var counter = provider.GetRequiredService<IFactory<Counter>>().Create();

        Assert.That(counter.Store, Is.SameAs(provider.GetRequiredService<Store>()));
    }

    [Test]
    public void Each_Create_gives_a_new_product() {
        using var provider = Build(services => services.AddFactory<Counter>());
        var factory = provider.GetRequiredService<IFactory<Counter>>();
        var first = factory.Create();

        Assert.That(factory.Create(), Is.Not.SameAs(first));
    }

    [Test]
    public void AddFactory_keeps_a_registration_of_the_product_that_exists() {
        using var provider = Build(services => services.AddScoped<Counter>().AddFactory<Counter>());
        using var scope = provider.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IFactory<Counter>>();
        var first = factory.Create();

        Assert.That(factory.Create(), Is.SameAs(first));
        Assert.That(first, Is.SameAs(scope.ServiceProvider.GetRequiredService<Counter>()));
    }

    [Test]
    public void A_factory_resolves_from_the_scope_that_resolves_it() {
        using var provider = Build(services => services.AddScoped<Counter>().AddFactory<Counter>());
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var a = first.ServiceProvider.GetRequiredService<IFactory<Counter>>().Create();
        var b = second.ServiceProvider.GetRequiredService<IFactory<Counter>>().Create();

        Assert.That(a, Is.Not.SameAs(b));
    }

    [Test]
    public void AddFactory_stops_the_start_for_a_disposable_transient_product() {
        var services = new ServiceCollection();

        var error = Assert.Throws<InvalidOperationException>(() => services.AddFactory<DisposableCounter>());

        Assert.That(error!.Message, Does.Contain(nameof(DisposableCounter)));
    }

    [Test]
    public void AddFactory_accepts_a_disposable_product_that_is_scoped() {
        using var provider = Build(services => services.AddScoped<DisposableCounter>().AddFactory<DisposableCounter>());
        using var scope = provider.CreateScope();

        Assert.That(scope.ServiceProvider.GetRequiredService<IFactory<DisposableCounter>>().Create(), Is.Not.Null);
    }

    [Test]
    public void AddFactory_with_a_function_calls_it_with_the_provider() {
        using var provider = Build(services =>
            services.AddFactory(p => new Counter(p.GetRequiredService<Store>()) { Start = 7 }));

        var counter = provider.GetRequiredService<IFactory<Counter>>().Create();

        Assert.That(counter.Start, Is.EqualTo(7));
        Assert.That(counter.Store, Is.SameAs(provider.GetRequiredService<Store>()));
        Assert.That(provider.GetService<Counter>(), Is.Null);
    }

    [Test]
    public void AddFactory_with_an_argument_gives_the_argument_to_the_function() {
        using var provider = Build(services =>
            services.AddFactory<int, Counter>(
                (p, start) => new Counter(p.GetRequiredService<Store>()) { Start = start }));

        var counter = provider.GetRequiredService<IFactory<int, Counter>>().Create(10);

        Assert.That(counter.Start, Is.EqualTo(10));
        Assert.That(provider.GetService<IFactory<Counter>>(), Is.Null);
    }

    [Test]
    public void AddFactory_with_a_factory_class_uses_that_class() {
        using var provider = Build(services =>
            services.AddSingleton<PooledCounters>().AddFactory<Counter, PooledCounters>());

        provider.GetRequiredService<IFactory<Counter>>().Create();
        provider.GetRequiredService<IFactory<Counter>>().Create();

        Assert.That(provider.GetRequiredService<PooledCounters>().Made, Is.EqualTo(2));
    }

    [Test]
    public void AddFactory_stops_the_start_for_a_disposable_transient_factory_class() {
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() => services.AddFactory<Counter, DisposableCounters>());
    }

    [Test]
    public void The_first_factory_registration_wins() {
        using var provider = Build(services => services
            .AddFactory(p => new Counter(p.GetRequiredService<Store>()) { Start = 1 })
            .AddFactory(p => new Counter(p.GetRequiredService<Store>()) { Start = 2 }));

        Assert.That(provider.GetRequiredService<IFactory<Counter>>().Create().Start, Is.EqualTo(1));
    }

    static ServiceProvider Build(Action<IServiceCollection> configure) {
        var services = new ServiceCollection();
        services.AddSingleton<Store>();
        configure(services);
        return services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public sealed record Greeting(string Text);

    public sealed class Name {
        public string Value { get; set; } = "Ada";
    }

    public sealed class Store;

    public sealed class Counter(Store store) {
        public Store Store { get; } = store;

        public int Start { get; set; }
    }

    public sealed class DisposableCounter : IDisposable {
        public void Dispose() {
        }
    }

    public sealed class PooledCounters : IFactory<Counter> {
        public int Made { get; private set; }

        public Counter Create() {
            Made++;
            return new Counter(new Store());
        }
    }

    public sealed class DisposableCounters : IFactory<Counter>, IDisposable {
        public Counter Create() => new(new Store());

        public void Dispose() {
        }
    }
}
