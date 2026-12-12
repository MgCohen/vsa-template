namespace Composition.Tests;

using Meters;
using Meters.Domain.Shared;
using Meters.Slices.ChangeMeter;
using Microsoft.Extensions.DependencyInjection;
using Till;
using Till.Domain;
using Till.Domain.Shared;
using Till.Slices.Change;
using Till.Slices.Pick;
using Till.Slices.Put;
using Till.Slices.Swap;
using Umpire.Kernels;
using Umpire.Markers;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;
using Umpire.Vsa.Events;
using Relay;
using Relay.Slices.Pass;
using Unbound;
using Unclosed;
using Umpire.Messages.Contracts;

public sealed class OpenClosingTests {
    [Test]
    public async Task An_open_command_handler_handles_each_key_that_meets_its_constraints() {
        using var host = MetersApp().Build();
        await using var scope = host.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IBus>();

        var heat = await sender.Publish(new ChangeMeterCommand<Heat>(2), default);
        var charge = await sender.Publish(new ChangeMeterCommand<Charge>(-1), default);
        var pressure = await sender.Publish(new ChangeMeterCommand<Pressure>(3), default);

        Assert.That(heat.Value, Is.EqualTo("Heat 2"));
        Assert.That(charge.Value, Is.EqualTo("Charge -1"));
        Assert.That(pressure.Value, Is.EqualTo("Pressure 3"));
    }

    [Test]
    public async Task An_assembly_attribute_gives_a_type_argument_that_cannot_have_the_attribute() {
        using var host = MetersApp().Build();
        await using var scope = host.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IBus>();

        var count = await sender.Publish(new ChangeMeterCommand<int>(4), default);

        Assert.That(count.Value, Is.EqualTo("Int32 4"));
    }

    [Test]
    public async Task The_message_closes_the_open_handler_and_validator_for_a_type_with_no_key_marker() {
        using var host = MetersApp().Build();
        await using var scope = host.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IBus>();

        var weight = await sender.Publish(new ChangeMeterCommand<Weight>(1), default);
        var none = await sender.Publish(new ChangeMeterCommand<Weight>(0), default);

        Assert.That(weight.Value, Is.EqualTo("Weight 1"));
        Assert.That(none.Error, Is.EqualTo(MeterErrors.NoChange));
    }

    [Test]
    public async Task An_open_validator_checks_each_key_that_meets_its_constraints() {
        using var host = MetersApp().Build();
        await using var scope = host.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IBus>();

        var heat = await sender.Publish(new ChangeMeterCommand<Heat>(0), default);
        var pressure = await sender.Publish(new ChangeMeterCommand<Pressure>(0), default);

        Assert.That(heat.Error, Is.EqualTo(MeterErrors.NoChange));
        Assert.That(pressure.Error, Is.EqualTo(MeterErrors.NoChange));
    }

    [Test]
    public void The_module_types_hold_one_closed_type_for_each_key_and_no_generic_definition() {
        var types = new AppTypes(new FixedModules(new MetersModule()));

        var handlers = types.Implementations(typeof(CommandHandler<,>));
        var validators = types.Implementations(typeof(Validator<>));

        Assert.That(handlers.Select(h => h.Service), Is.EquivalentTo(new[] {
            typeof(CommandHandler<ChangeMeterCommand<Heat>, string>),
            typeof(CommandHandler<ChangeMeterCommand<Charge>, string>),
            typeof(CommandHandler<ChangeMeterCommand<Pressure>, string>),
            typeof(CommandHandler<ChangeMeterCommand<int>, string>),
        }));
        Assert.That(validators.Select(v => v.Service), Is.EquivalentTo(new[] {
            typeof(Validator<ChangeMeterCommand<Heat>>),
            typeof(Validator<ChangeMeterCommand<Charge>>),
            typeof(Validator<ChangeMeterCommand<Pressure>>),
            typeof(Validator<ChangeMeterCommand<int>>),
        }));
        Assert.That(handlers.Concat(validators).Select(h => h.Implementation),
            Has.None.Matches<Type>(t => t.ContainsGenericParameters));
    }

    [Test]
    public void The_services_give_the_module_types_with_the_closed_types() {
        using var host = MetersApp().Build();

        var types = host.Services.GetRequiredService<AppTypes>();

        Assert.That(types.Implementations(typeof(CommandHandler<,>)).Select(h => h.Service),
            Does.Contain(typeof(CommandHandler<ChangeMeterCommand<Pressure>, string>)));
    }

    [TestCase(typeof(MarkedStruct), true)]
    [TestCase(typeof(StructOfMarkedInterface), true)]
    [TestCase(typeof(StructOfInterfaceThatExtendsAMarkedInterface), true)]
    [TestCase(typeof(ClassOfMarkedBaseClass), true)]
    [TestCase(typeof(StructOfUnmarkedInterface), false)]
    [TestCase(typeof(UnmarkedStruct), false)]
    [TestCase(typeof(MarkedBaseClass), false)]
    [TestCase(typeof(IMarked), false)]
    public void A_type_is_a_type_argument_when_it_its_base_class_or_an_interface_has_the_marker(Type type, bool isKey) {
        Assert.That(MarkedTypes.IsAutoClose(type), Is.EqualTo(isKey));
    }

    [Test]
    public void The_constraint_type_arguments_are_the_candidates_that_meet_each_constraint() {
        var parameter = typeof(OnlyMarkedStructs<>).GetGenericArguments()[0];
        Type[] candidates = [typeof(StructOfMarkedInterface), typeof(MarkedStruct), typeof(ClassOfMarkedBaseClass)];

        var keys = ConstraintTypeArguments.For(parameter, candidates);

        Assert.That(keys, Is.EquivalentTo(new[] { typeof(StructOfMarkedInterface) }));
    }

    [Test]
    public void The_constraint_type_arguments_meet_an_unmanaged_constraint_only_with_unmanaged_structs() {
        var parameter = typeof(OnlyUnmanaged<>).GetGenericArguments()[0];
        Type[] candidates = [typeof(MarkedStruct), typeof(MarkedStructWithText), typeof(MarkedStructWithNumbers)];

        var keys = ConstraintTypeArguments.For(parameter, candidates);

        Assert.That(keys, Is.EquivalentTo(new[] { typeof(MarkedStruct), typeof(MarkedStructWithNumbers) }));
    }

    [Test]
    public void An_open_class_with_the_marker_interface_is_closed_and_registered_as_its_marked_interface() {
        using var host = MetersApp().Build();
        using var scope = host.Services.CreateScope();

        var rules = scope.ServiceProvider.GetServices<IMeterRule>();

        Assert.That(rules.Select(r => r.Meter), Is.EquivalentTo(new[] { "Heat", "Charge" }));
    }

    [Test]
    public void The_lifetime_of_the_attribute_is_the_lifetime_of_the_registration() {
        using var host = MetersApp().Build();
        var cache = Registered("MeterCache`1").MakeGenericType(typeof(Heat));
        using var first = host.Services.CreateScope();
        using var second = host.Services.CreateScope();

        var a = first.ServiceProvider.GetRequiredService(cache);
        var b = second.ServiceProvider.GetRequiredService(cache);

        Assert.That(a, Is.SameAs(b));
    }

    [Test]
    public void One_instance_in_a_scope_serves_the_type_and_its_marked_interface() {
        using var host = MetersApp().Build();
        using var scope = host.Services.CreateScope();
        var rule = Registered("MeterRule`1").MakeGenericType(typeof(Heat));

        var byType = scope.ServiceProvider.GetRequiredService(rule);
        var byInterface = scope.ServiceProvider.GetServices<IMeterRule>().Single(r => r.Meter == "Heat");

        Assert.That(byInterface, Is.SameAs(byType));
    }

    [Test]
    public void An_open_class_with_no_marker_is_not_closed_and_not_registered() {
        var types = new AppTypes(new FixedModules(new MetersModule()));

        Assert.That(types.Registered().Select(t => t.Name), Has.None.EqualTo("MeterHelper`1"));
    }

    [Test]
    public async Task An_open_command_handler_of_a_nested_message_handles_the_auto_close_type() {
        using var host = TillApp().Build();
        await using var scope = host.Services.CreateAsyncScope();

        var put = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new PutCommand<Score>(3), default);

        Assert.That(put.Value, Is.EqualTo(3));
    }

    [Test]
    public async Task An_open_validator_of_a_nested_message_checks_the_auto_close_type() {
        using var host = TillApp().Build();
        await using var scope = host.Services.CreateAsyncScope();

        var put = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new PutCommand<Score>(-1), default);

        Assert.That(put.Error, Is.EqualTo(TillErrors.Negative));
    }

    [Test]
    public async Task The_dispatch_closes_an_open_command_handler_for_a_struct_with_no_attribute() {
        using var host = TillApp().Build();
        await using var scope = host.Services.CreateAsyncScope();

        var put = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new PutCommand<Coin>(5), default);

        Assert.That(put.Value, Is.EqualTo(5));
    }

    [Test]
    public async Task An_open_event_handler_of_a_nested_event_gets_the_event_of_the_auto_close_type() {
        using var host = TillApp().Build();
        await using var scope = host.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new ChangedEvent<Score>(2), default);

        Assert.That(scope.ServiceProvider.GetRequiredService<TillLog>().Lines, Is.EqualTo(new[] { "changed:Score:2" }));
    }

    [Test]
    public void The_constructor_walk_closes_a_module_open_registration_over_a_struct_with_no_attribute() {
        using var host = TillApp().Build();

        var register = host.Services.GetRequiredService<Register>();

        Assert.That(register.Coins, Is.TypeOf<Stock<Coin>>());
        Assert.That(register.Gems.Select(g => g.GetType()), Is.EqualTo(new[] { typeof(Stock<Gem>) }));
    }

    [Test]
    public void The_constructor_walk_closes_an_open_auto_register_class_with_two_type_parameters() {
        using var host = TillApp().Build();
        using var scope = host.Services.CreateScope();

        var register = host.Services.GetRequiredService<Register>();
        var scores = scope.ServiceProvider.GetRequiredService<IExchange<Score, Score>>();

        Assert.That(register.Exchange.Rate, Is.EqualTo("Coin->Score"));
        Assert.That(scores.Rate, Is.EqualTo("Score->Score"));
    }

    [Test]
    public void A_nested_module_registration_gives_the_implementation_closed_over_the_inner_type() {
        using var host = TillApp().Build();

        var entry = host.Services.GetRequiredService<IEntry<PutCommand<Score>>>();

        Assert.That(entry.Entry, Is.EqualTo(typeof(Entry<Score>)));
    }

    [Test]
    public void A_list_of_an_open_and_a_closed_registration_of_one_type_has_one_item() {
        using var host = TillApp().Build();

        var shelves = host.Services.GetServices<IShelf<Coin>>();

        Assert.That(shelves.Count(), Is.EqualTo(1));
    }

    [Test]
    public void A_module_registration_of_a_scanned_class_does_not_add_a_second_item() {
        using var host = TillApp().Build();
        using var scope = host.Services.CreateScope();

        var counters = scope.ServiceProvider.GetServices<ICounter<Score>>();

        Assert.That(counters.Select(c => c.GetType()), Is.EqualTo(new[] { typeof(Counter<Score>) }));
    }

    [Test]
    public void The_closed_descriptors_replace_the_open_descriptor_with_the_same_lifetime() {
        var services = Composed(new TillModule());

        Assert.That(services.Any(d => d.ServiceType == typeof(IStock<>)), Is.False);
        Assert.That(services.Single(d => d.ServiceType == typeof(IStock<Coin>)).Lifetime,
            Is.EqualTo(ServiceLifetime.Singleton));
    }

    [Test]
    public void An_open_auto_register_class_with_no_type_argument_stops_the_start() {
        var start = () => new TestApp(new UnclosedModule()).Build();

        Assert.That(start, Throws.InvalidOperationException.With.Message.EqualTo(
            "Unclosed.Domain.Rack<T> has no type argument. "
            + "Mark a type that meets the constraints of T with [AutoClose], or remove [AutoRegister]."));
    }

    [Test]
    public async Task The_dispatch_closes_an_open_handler_with_two_type_parameters() {
        using var host = TillApp().Build();
        await using var scope = host.Services.CreateAsyncScope();

        var swap = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new SwapCommand<Coin, Gem>(), default);

        Assert.That(swap.Value, Is.EqualTo("Coin->Gem"));
    }

    [Test]
    public async Task An_open_handler_with_each_type_parameter_in_its_message_needs_no_auto_close_type() {
        using var host = new TestApp(new RelayModule()).Build();
        await using var scope = host.Services.CreateAsyncScope();

        var relay = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new RelayCommand<int>(4), default);

        Assert.That(relay.Value, Is.EqualTo("Int32 4"));
    }

    [Test]
    public async Task The_start_closes_an_open_handler_for_each_declared_message_of_its_shape() {
        using var host = new TestApp(new RelayModule()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var open = typeof(RelayModule).Assembly.GetTypes().Single(t => t.Name == "RelayHandler`1");

        var handler = scope.ServiceProvider.GetService(open.MakeGenericType(typeof(string)));
        var relay = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new NameRelay("Ada"), default);

        Assert.That(handler, Is.Not.Null);
        Assert.That(relay.Value, Is.EqualTo("String Ada"));
    }

    [Test]
    public async Task A_failed_dispatch_close_names_the_handler_the_message_and_the_constraint() {
        using var host = TillApp().Build();
        await using var scope = host.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IBus>();

        var result = await sender.Publish(new PickCommand<int>(), default);

        Assert.That(result.Error?.Message, Does.Contain(
            "Till.Slices.Pick.PickHandler<T> cannot close for PickCommand`1: "
            + "Int32 does not meet the constraints of T: struct, IAmount."));
    }

    [Test]
    public void An_open_handler_with_a_type_parameter_that_is_not_in_its_message_stops_the_start() {
        var start = () => new TestApp(new UnboundModule()).Build();

        Assert.That(start, Throws.InvalidOperationException.With.Message.EqualTo(
            "Unbound.Slices.Mark.MarkHandler<T, TLabel> has no type argument. "
            + "Mark a type that meets the constraints of T, TLabel with [AutoClose], or remove [AutoRegister]."));
    }

    [Test]
    public void Unify_solves_the_type_parameter_of_a_nested_service() {
        var closed = OpenGenerics.Unify(typeof(Entry<>), typeof(IEntry<PutCommand<Coin>>));

        Assert.That(closed, Is.EqualTo(typeof(Entry<Coin>)));
    }

    [Test]
    public void Unify_solves_two_type_parameters() {
        var closed = OpenGenerics.Unify(typeof(Exchange<,>), typeof(IExchange<Gem, Coin>));

        Assert.That(closed, Is.EqualTo(typeof(Exchange<Gem, Coin>)));
    }

    [Test]
    public void Unify_gives_no_type_when_an_argument_does_not_meet_a_constraint() {
        var closed = OpenGenerics.Unify(typeof(Counter<>), typeof(ICounter<int>));

        Assert.That(closed, Is.Null);
    }

    [Test]
    public void An_open_handler_in_an_app_with_no_registered_pipeline_closes_for_the_default_pipeline() {
        var services = Composed(new RelayModule());

        Assert.That(ClosedRelayHandlers(services), Is.EqualTo(new[] { "RelayHandler`1[String]" }));
    }

    [Test]
    public async Task An_open_handler_closes_for_the_default_pipeline_also_next_to_a_registered_pipeline_and_runs_there() {
        var services = Composed(new RelayModule(), s => s.AddPipeline(new PipelineBuilder<IntegrationEvent>()));
        Assert.That(services.Count(d => d.ImplementationInstance is PipelineDefinition), Is.EqualTo(1));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var relay = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new NameRelay("Ada"), default);

        Assert.That(ClosedRelayHandlers(services), Is.EqualTo(new[] { "RelayHandler`1[String]" }));
        Assert.That(relay.Value, Is.EqualTo("String Ada"));
    }

    static string[] ClosedRelayHandlers(IServiceCollection services) =>
        [.. services.Select(d => d.ServiceType)
            .Where(t => t.IsConstructedGenericType && t.Name == "RelayHandler`1")
            .Select(t => $"{t.Name}[{string.Join(",", t.GetGenericArguments().Select(a => a.Name))}]")
            .Distinct()];

    static Type Registered(string name) =>
        new AppTypes(new FixedModules(new MetersModule())).Registered()
            .First(t => t.Name == name).GetGenericTypeDefinition();

    static TestApp MetersApp() => new(new MetersModule());

    static TestApp TillApp() => new(new TillModule());

    static ServiceCollection Composed(Module module) => Composed(module, _ => { });

    static ServiceCollection Composed(Module module, Action<IServiceCollection> before) {
        var services = new ServiceCollection();
        before(services);
        new Composer(new Kernel(), new AppTypes(new FixedModules(module)), HostArguments.Empty, []).Compose(services);
        return services;
    }

    [AutoClose]
    public interface IMarked;

    public interface IExtendsMarked : IMarked;

    public interface IUnmarked;

    [AutoClose]
    public readonly record struct MarkedStruct;

    public readonly record struct StructOfMarkedInterface : IMarked;

    public readonly record struct StructOfInterfaceThatExtendsAMarkedInterface : IExtendsMarked;

    public readonly record struct StructOfUnmarkedInterface : IUnmarked;

    public readonly record struct UnmarkedStruct;

    [AutoClose]
    public readonly record struct MarkedStructWithText(string Text);

    [AutoClose]
    public readonly record struct MarkedStructWithNumbers(int Count, Zone Zone, MarkedStruct Inner);

    public enum Zone { Hand }

    [AutoClose]
    public abstract class MarkedBaseClass;

    public sealed class ClassOfMarkedBaseClass : MarkedBaseClass;

    sealed class OnlyMarkedStructs<T> where T : struct, IMarked;

    sealed class OnlyUnmanaged<T> where T : unmanaged;
}
