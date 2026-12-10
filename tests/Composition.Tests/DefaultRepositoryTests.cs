namespace Composition.Tests;

using Composition.Tests.Gadgets;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Infrastructure;

public sealed class DefaultRepositoryTests {
    [Test]
    public void A_closed_repository_of_a_module_wins_over_the_default() {
        using var provider = new TestApp(new GadgetModule()).Compose(new ServiceCollection()).BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.That(scope.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>(), Is.TypeOf<GadgetRepository>());
    }

    [Test]
    public async Task With_no_registration_the_default_repository_keeps_the_entities_between_scopes() {
        using var provider = new TestApp().Compose(new ServiceCollection()).BuildServiceProvider();

        using (var first = provider.CreateScope()) {
            var repository = first.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>();
            Assert.That(repository, Is.TypeOf<InMemoryRepository<Gadget, int>>());
            repository.Add(new Gadget(7));
            await repository.SaveChangesAsync(CancellationToken.None);
        }
        using var second = provider.CreateScope();

        var found = await second.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>().GetAsync(7, CancellationToken.None);

        Assert.That(found?.Id, Is.EqualTo(7));
    }

    [Test]
    public void The_open_descriptor_close_does_not_change_the_default_repository() {
        var services = new TestApp(new GadgetCounterModule()).Compose(new ServiceCollection());

        var repositories = services.Where(service => service.ServiceType.IsGenericType
            && service.ServiceType.GetGenericTypeDefinition() == typeof(IRepository<,>)).ToList();

        Assert.That(repositories, Has.Count.EqualTo(1));
        Assert.That(repositories[0].ServiceType, Is.EqualTo(typeof(IRepository<,>)));
        Assert.That(repositories[0].ImplementationType, Is.EqualTo(typeof(InMemoryRepository<,>)));
    }

    [Test]
    public void AddJsonRepository_replaces_the_default_for_one_entity() {
        var services = new TestApp().Compose(new ServiceCollection());
        services.AddJsonRepository<Gadget, int>(Path.GetTempPath(), id => id.ToString());
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.That(scope.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>(), Is.TypeOf<JsonFileRepository<Gadget, int>>());
    }
}
