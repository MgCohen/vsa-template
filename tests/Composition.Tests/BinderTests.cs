namespace Composition.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Binding;

public sealed class BinderTests {
    [Test]
    public void A_product_binds_to_a_target_from_the_factory_of_the_target() {
        using var provider = Build(services => services
            .AddFactory(p => new Counter(p.GetRequiredService<Store>()) { Start = 3 })
            .AddFactory<Display>());
        var displays = provider.GetRequiredService<IFactory<Display>>();

        var first = displays.Create();
        var second = displays.Create();

        Assert.That(first.Target!.Start, Is.EqualTo(3));
        Assert.That(first.Target, Is.Not.SameAs(second.Target));
    }

    [Test]
    public void With_no_factory_of_the_target_the_scope_gives_the_target() {
        using var provider = Build(services => services.AddScoped<Counter>().AddFactory<Display>());
        using var scope = provider.CreateScope();
        var displays = scope.ServiceProvider.GetRequiredService<IFactory<Display>>();

        var first = displays.Create().Target;
        var second = displays.Create().Target;

        Assert.That(second, Is.SameAs(first));
        Assert.That(first, Is.SameAs(scope.ServiceProvider.GetRequiredService<Counter>()));
    }

    [Test]
    public void The_binder_of_a_scope_binds_to_the_services_of_that_scope() {
        using var provider = Build(services => services.AddScoped<Counter>().AddBinding());
        using var scope = provider.CreateScope();
        var display = new Display();

        scope.ServiceProvider.GetRequiredService<IBinder>().Bind(display);

        Assert.That(display.Target, Is.SameAs(scope.ServiceProvider.GetRequiredService<Counter>()));
    }

    [Test]
    public void A_factory_with_an_argument_binds_its_product() {
        using var provider = Build(services => services
            .AddFactory<Counter>()
            .AddFactory<int, Display>((_, size) => new Display { Size = size }));

        var display = provider.GetRequiredService<IFactory<int, Display>>().Create(4);

        Assert.That(display.Size, Is.EqualTo(4));
        Assert.That(display.Target, Is.Not.Null);
    }

    [Test]
    public void The_binder_binds_an_object_that_no_factory_made() {
        using var provider = Build(services => services.AddFactory<Counter>());
        var display = new Display();

        provider.GetRequiredService<IBinder>().Bind(display);

        Assert.That(display.Target, Is.Not.Null);
    }

    [Test]
    public void The_binder_does_nothing_for_an_object_that_is_not_bindable() {
        using var provider = Build(services => services.AddBinding());

        Assert.DoesNotThrow(() => provider.GetRequiredService<IBinder>().Bind(new Store()));
    }

    [Test]
    public void A_target_with_no_factory_and_no_registration_gives_a_clear_error() {
        using var provider = Build(services => services.AddFactory<Orphan>());

        var error = Assert.Throws<InvalidOperationException>(
            () => provider.GetRequiredService<IFactory<Orphan>>().Create());

        Assert.That(error!.Message, Does.Contain("AddFactory<Missing>()"));
    }

    [Test]
    public void The_binder_with_an_argument_gets_the_target_from_the_factory_with_an_argument() {
        using var provider = Build(services =>
            services.AddFactory<int, Counter>(
                (p, start) => new Counter(p.GetRequiredService<Store>()) { Start = start }));
        var display = new Display();

        provider.GetRequiredService<IBinder>().Bind(display, 5);

        Assert.That(display.Target!.Start, Is.EqualTo(5));
    }

    [Test]
    public void The_binder_with_an_argument_and_no_factory_with_an_argument_gives_a_clear_error() {
        using var provider = Build(services => services.AddFactory<Counter>());

        var error = Assert.Throws<InvalidOperationException>(() =>
            provider.GetRequiredService<IBinder>().Bind(new Display(), 5));

        Assert.That(error!.Message, Does.Contain("AddFactory<TArg, Counter>"));
    }

    [Test]
    public void A_product_that_binds_to_two_types_gives_an_error() {
        using var provider = Build(services => services.AddFactory<Counter>());

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IBinder>().Bind(new TwoTargets()));
    }

    [Test]
    public void An_error_of_Bind_is_the_error_of_the_object_not_a_reflection_error() {
        using var provider = Build(services => services.AddBinding());

        Assert.Throws<FormatException>(() => provider.GetRequiredService<IBinder>().Bind(new Failing()));
    }

    static ServiceProvider Build(Action<IServiceCollection> configure) {
        var services = new ServiceCollection();
        services.AddSingleton<Store>();
        configure(services);
        return services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public sealed class Store;

    public sealed class Counter(Store store) {
        public Store Store { get; } = store;

        public int Start { get; set; }
    }

    public sealed class Display : IBindable<Counter> {
        public int Size { get; set; }

        public Counter? Target { get; private set; }

        public void Bind(Counter target) => Target = target;
    }

    public sealed class Missing;

    public sealed class Orphan : IBindable<Missing> {
        public void Bind(Missing target) {
        }
    }

    public sealed class TwoTargets : IBindable<Counter>, IBindable<Store> {
        public void Bind(Counter target) {
        }

        public void Bind(Store target) {
        }
    }

    public sealed class Failing : IBindable<Store> {
        public void Bind(Store target) => throw new FormatException("bind failed");
    }
}
