namespace Composition.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Kernels;
using Umpire.Vsa.Composition;

public sealed class ComposeOrderTests {
    [Test]
    public void Compose_runs_the_kernel_then_the_modules_in_order_then_the_host() {
        var services = new TestApp(new Last.LastModule(), new First.FirstModule())
            .With(services => services.AddSingleton(new Step("host")))
            .Compose(new ServiceCollection());

        var steps = services.Select(service => service.ImplementationInstance).OfType<Step>().Select(step => step.Name);

        Assert.That(steps, Is.EqualTo(new[] { "module:1", "module:2", "host" }));
    }

    [Test]
    public void A_feature_module_uses_a_service_of_a_plugin_module_that_installs_after_it() {
        var plugin = new Zeta.ZetaPlugin();
        var feature = new Alpha.AlphaModule();
        var services = new TestApp(plugin, feature).Compose(new ServiceCollection());

        using var provider = services.BuildServiceProvider();

        var report = services.ToList().FindIndex(service => service.ServiceType == typeof(Alpha.Report));
        var tool = services.ToList().FindIndex(service => service.ServiceType == typeof(Zeta.Tool));
        Assert.That(report, Is.LessThan(tool));
        Assert.That(provider.GetRequiredService<Alpha.Report>().Tool, Is.SameAs(provider.GetRequiredService<Zeta.Tool>()));
    }

    [Test]
    public void The_kernel_installs_the_core_before_the_architecture_layers() {
        var services = new TestApp().Compose(new ServiceCollection());

        var types = services.ToList().FindIndex(service => service.ServiceType == typeof(AppTypes));
        var stop = services.ToList().FindIndex(service => service.ServiceType == typeof(AppStop));
        var requests = services.ToList().FindIndex(IsRequestPipeline);

        Assert.That(types, Is.LessThan(requests));
        Assert.That(stop, Is.LessThan(requests));
    }

    [Test]
    public void A_pack_variant_kernel_installs_the_layers_of_its_parent_first() {
        var services = new ServiceCollection();
        var types = new AppTypes(new FixedModules(), typeof(ComposeOrderTests).Assembly);
        new Composer(new VariantKernel(), types, HostArguments.Empty, []).Compose(services);

        var requests = services.ToList().FindIndex(IsRequestPipeline);
        var variant = services.ToList().FindIndex(s => s.ImplementationInstance is Step { Name: "variant" });

        Assert.That(requests, Is.LessThan(variant));
    }

    static bool IsRequestPipeline(ServiceDescriptor service) =>
        service.ImplementationInstance is PipelineDefinition { Message: var message } && message == typeof(IRequest<>);

    public sealed record Step(string Name);

    public sealed class VariantKernel : VsaKernel {
        protected override void Configure(IServiceCollection services, AppTypes types) {
            base.Configure(services, types);
            services.AddSingleton(new Step("variant"));
        }
    }
}
