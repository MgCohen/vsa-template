namespace Framework.Tests.Host;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umpire.Kernels;
using Umpire.Vsa.Composition;

public sealed class AppBuilderTests {
    [Test]
    public void Run_starts_an_app_with_a_private_constructor() {
        var app = Builder<PrivateApp>(new AppHost()).Run();

        var started = app.Started;
        app.Stop();

        Assert.That(started, Is.True);
    }

    [Test]
    public void WithApp_runs_an_app_with_no_constructor_with_no_parameters() {
        var app = Builder<NamedApp>(new AppHost()).WithApp(() => new NamedApp("given")).Run();

        var state = app.State;
        app.Stop();

        Assert.That(app.Name, Is.EqualTo("given"));
        Assert.That(state, Is.EqualTo(AppState.Running));
    }

    [Test]
    public void Run_of_an_app_with_no_constructor_with_no_parameters_names_WithApp() {
        var host = new ProbeHost();

        var error = Assert.Throws<InvalidOperationException>(() => Builder<NamedApp>(host).Run());

        Assert.That(error!.Message, Is.EqualTo(
            "NamedApp has no constructor with no parameters. Give one with WithApp(() => new NamedApp(...))."));
        Assert.That(host.Disposed, Is.True);
    }

    [Test]
    public void Completion_of_an_app_that_no_builder_ran_is_an_error() {
        var error = Assert.Throws<InvalidOperationException>(() => _ = new NamedApp("idle").Completion);

        Assert.That(error!.Message,
            Is.EqualTo("NamedApp does not run. Run it with AppBuilder<NamedApp>.WithHost(host).Run()."));
    }

    [Test]
    public void A_throw_in_the_configure_of_a_module_disposes_the_host() {
        var host = new ProbeHost();

        var error = Assert.Throws<InvalidOperationException>(
            () => AppBuilder<PrivateApp>.WithHost(host).WithModules(new FixedModules(new BrokenModule())).Run());

        Assert.That(error!.Message, Is.EqualTo("The module is broken."));
        Assert.That(host.Disposed, Is.True);
    }

    [Test]
    public void A_second_Run_of_one_builder_is_an_error() {
        var builder = Builder<PrivateApp>(new AppHost());
        builder.Run().Stop();

        var error = Assert.Throws<InvalidOperationException>(() => builder.Run());

        Assert.That(error!.Message,
            Is.EqualTo("This AppBuilder already ran PrivateApp. Make a new AppBuilder for the next run."));
    }

    [Test]
    public void A_new_chain_gives_a_new_app() {
        var first = Builder<PrivateApp>(new AppHost()).Run();
        first.Stop();

        var second = Builder<PrivateApp>(new AppHost()).Run();
        var state = second.State;
        second.Stop();

        Assert.That(second, Is.Not.SameAs(first));
        Assert.That(state, Is.EqualTo(AppState.Running));
    }

    [Test]
    public async Task Await_on_the_app_gives_the_exit_code_of_its_stop() {
        var app = Builder<PrivateApp>(new AppHost()).Run();

        app.Stop(5);

        Assert.That(await app, Is.EqualTo(5));
    }

    [Test]
    public async Task DisposeAsync_stops_the_app_and_its_host() {
        var host = new ProbeHost();
        var app = Builder<PrivateApp>(host).Run();

        await app.DisposeAsync();

        Assert.That(app.State, Is.EqualTo(AppState.Stopped));
        Assert.That(host.Disposed, Is.True);
    }

    [Test]
    public void The_steps_run_after_the_host_in_the_order_of_the_chain_and_before_the_default_logging() {
        var host = new ProbeHost();
        IServiceCollection? composed = null;
        var app = Builder<PrivateApp>(host)
            .WithServices(services => services.AddSingleton(new Step("first")))
            .WithStep(new NamedStep("second"))
            .WithServices((services, types) => composed = services)
            .Run();
        app.Stop();

        var all = composed!.ToList();
        var steps = all.Select(service => service.ImplementationInstance).OfType<Step>().Select(step => step.Name);
        var lastStep = all.FindLastIndex(service => service.ImplementationInstance is Step);
        var logging = all.FindIndex(service => service.ServiceType == typeof(ILoggerFactory));

        Assert.That(steps, Is.EqualTo(new[] { "host", "first", "second" }));
        Assert.That(logging, Is.GreaterThan(lastStep));
    }

    [Test]
    public void WithSettings_gives_the_settings_of_its_providers_to_the_modules() {
        var module = new SettingsModule();

        AppBuilder<PrivateApp>.WithHost(new AppHost())
            .WithModules(new FixedModules(module))
            .WithSettings(new NoSettings(), new GivenSettings())
            .Run()
            .Stop();

        Assert.That(module.Settings!.Name, Is.EqualTo("given"));
    }

    [Test]
    public void NoSettings_gives_the_defaults_of_the_settings() {
        var module = new SettingsModule();

        AppBuilder<PrivateApp>.WithHost(new AppHost())
            .WithModules(new FixedModules(module))
            .WithSettings(new NoSettings())
            .Run()
            .Stop();

        Assert.That(module.Settings!.Name, Is.EqualTo("default"));
    }

    [Test]
    public void The_arguments_come_from_the_host_after_it_creates_its_services() {
        var host = new ArgsHost();

        Builder<PrivateApp>(host).Run().Stop();

        Assert.That(host.Mode, Is.EqualTo("new"));
    }

    [Test]
    public void The_extension_points_refuse_null() {
        var builder = Builder<PrivateApp>(new AppHost());

        Assert.Throws<ArgumentNullException>(() => builder.WithModules(null!));
        Assert.Throws<ArgumentNullException>(() => builder.WithSettings(null!));
        Assert.Throws<ArgumentNullException>(() => builder.WithSettings(new NoSettings(), null!));
        Assert.Throws<ArgumentNullException>(() => builder.WithServices((Action<IServiceCollection>)null!));
        Assert.Throws<ArgumentNullException>(() => builder.WithServices((Action<IServiceCollection, AppTypes>)null!));
        Assert.Throws<ArgumentNullException>(() => builder.WithStep(null!));
        Assert.Throws<ArgumentNullException>(() => builder.WithApp(null!));
    }

    static AppBuilder<TApp> Builder<TApp>(AppHost host) where TApp : App =>
        AppBuilder<TApp>.WithHost(host).WithModules(new FixedModules());

    public sealed record Step(string Name);

    sealed class NamedStep(string name) : ICompositionStep {
        public void Apply(IServiceCollection services, AppTypes types) => services.AddSingleton(new Step(name));
    }

    sealed class ProbeHost : AppHost {
        public bool Disposed { get; private set; }

        public override void Dispose() {
            Disposed = true;
            base.Dispose();
        }

        protected override void Configure(IServiceCollection services, AppTypes types) =>
            services.AddSingleton(new Step("host"));
    }

    sealed class ArgsHost : AppHost {
        public ArgsHost() : base(["--mode", "old"]) {
        }

        public string? Mode { get; private set; }

        protected override IServiceCollection CreateServices() {
            Args = ["--mode", "new"];
            return base.CreateServices();
        }

        protected override void Start(IServiceProvider services, AppStop stop) =>
            Mode = services.GetRequiredService<HostArguments>()["mode"];
    }

    sealed class PrivateApp : App<VsaKernel> {
        PrivateApp() {
        }

        public bool Started { get; private set; }

        protected override void OnStart() => Started = true;
    }

    sealed class NamedApp(string name) : App<VsaKernel> {
        public string Name { get; } = name;
    }

    sealed class BrokenModule : Module {
        protected override void Configure(IServiceCollection services) =>
            throw new InvalidOperationException("The module is broken.");
    }

    public sealed class SampleSettings {
        public string Name { get; set; } = "default";
    }

    sealed class SettingsModule : Module<SampleSettings> {
        public SampleSettings? Settings { get; private set; }

        protected override void Configure(IServiceCollection services, SampleSettings settings) => Settings = settings;
    }

    sealed class GivenSettings : ISettingsProvider {
        public TSettings? Get<TSettings>(Module module) where TSettings : class, new() =>
            new SampleSettings { Name = "given" } as TSettings;
    }
}
