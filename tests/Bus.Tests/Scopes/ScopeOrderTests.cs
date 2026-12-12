namespace Bus.Tests.Scopes {
    using Bus.Tests.Scopes.Order.Bow;
    using Bus.Tests.Scopes.Order.Hum;
    using Bus.Tests.Scopes.Order.Lyre;
    using Bus.Tests.Scopes.Order.Viol;
    using Microsoft.Extensions.DependencyInjection;
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class ScopeOrderTests {
        [Test]
        public async Task T6_each_publish_hooks_of_one_priority_run_nearest_type_first_also_from_a_later_pipeline() {
            await using var bus = TestBus.Start(
                new LyreModule(),
                new PipelineBuilder<Lyre>().Where<IAfterCall, IWideMark>(),
                new PipelineBuilder<ILyre>());

            await bus.Publish(new Lyre());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "a", "b", "near", "wide" }));
        }

        [Test]
        public async Task T7_typed_after_hooks_of_a_command_skip_the_reactions_and_get_the_responder_outcome_in_each_scope() {
            await using var bus = TestBus.Start(new HumModule(), new PipelineBuilder(typeof(ICommand<>)));

            var result = await bus.Publish(new Hum());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(bus.Lines, Is.EqualTo(new[] {
                "fail", "responder", "typed:Success", "ok", "pipe:Success", "publish:Success" }));
        }

        [Test]
        public async Task T6_a_pipeline_run_alone_puts_an_each_publish_hook_of_a_higher_priority_before_an_each_pipeline_hook() {
            using var services = Services(new BowModule());

            await new PipelineBuilder<Bow>().Build(services).SendAsync(new Bow());

            Assert.That(services.GetRequiredService<Lines>().All, Is.EqualTo(new[] { "publish:5", "pipe:0", "ok" }));
        }

        [Test]
        public async Task T6_a_pipeline_run_alone_runs_its_each_pipeline_hooks_before_its_each_publish_hooks() {
            using var services = Services(new ViolModule());

            await new PipelineBuilder<IViol>().Build(services).SendAsync(new Viol());

            Assert.That(services.GetRequiredService<Lines>().All, Is.EqualTo(new[] { "a", "pipe", "publish" }));
        }

        static ServiceProvider Services(Module module) =>
            new ServiceCollection()
                .AddSingleton(new AppTypes(new FixedModules(module)))
                .AddSingleton<Lines>()
                .BuildServiceProvider();
    }
}
