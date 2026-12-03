namespace Composition.Tests;

using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

// vsa-template#458: on a runtime with no JIT, AppHost gives each provider the DI reflection engine. These tests run with
// a JIT, so they check the two parts: the engine change works, and a JIT runtime keeps the engine of the DI build.
public sealed class DiEngineTests {
    [Test]
    public void The_reflection_engine_gives_the_same_scoped_service_each_time() {
        using var provider = new ServiceCollection().AddScoped<Probe>().BuildServiceProvider();
        DiEngine.UseReflection(provider);
        using var scope = provider.CreateScope();

        var first = scope.ServiceProvider.GetRequiredService<Probe>();
        var later = Enumerable.Range(0, 3).Select(_ => scope.ServiceProvider.GetRequiredService<Probe>()).ToList();

        Assert.That(EngineOf(provider).GetType().Name, Is.EqualTo("RuntimeServiceProviderEngine"));
        Assert.That(later, Has.All.SameAs(first));
    }

    [Test]
    public void A_runtime_with_a_JIT_keeps_the_engine_of_the_DI_build() {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var engine = EngineOf(provider);

        DiEngine.UseReflectionIfInterpreted(provider);

        Assert.That(EngineOf(provider), Is.SameAs(engine));
    }

    static object EngineOf(ServiceProvider provider) =>
        typeof(ServiceProvider).GetField("_engine", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider)!;

    sealed class Probe {
    }
}
