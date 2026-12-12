namespace Composition.Tests.Bus;

using Composition.Tests.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class ResponderTests {
    [Test]
    public async Task The_nearer_responder_gives_the_value_and_the_wider_responder_does_not_run() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)).Handlers(typeof(WideResponder), typeof(NearResponder)));

        var result = await Bus(services).Publish(new NearCount());

        Assert.That(result.Value, Is.EqualTo(3));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "near" }));
    }

    [Test]
    public void A_responder_throw_goes_to_the_caller_and_the_reactions_after_it_do_not_run() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>))
            .Handlers(typeof(BoomFirstSeen), typeof(BoomResponder), typeof(BoomLastSeen)));

        var error = Assert.ThrowsAsync<InvalidOperationException>(() => Bus(services).Publish(new Boom()));

        Assert.That(error!.Message, Is.EqualTo("boom"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "first" }));
    }

    [Test]
    public async Task A_reaction_throw_next_to_the_responder_keeps_the_response_and_the_next_handler_runs() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>))
            .Handlers(typeof(QuietThrows), typeof(QuietResponder), typeof(QuietSeen)));

        var result = await Bus(services).Publish(new Quiet());

        Assert.That(result.Value, Is.EqualTo(5));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "responder", "seen" }));
    }

    static ServiceProvider Services(params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules()))
            .AddSingleton<ResponderLines>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        return services.BuildServiceProvider();
    }

    static IBus Bus(ServiceProvider services) => services.CreateScope().ServiceProvider.GetRequiredService<IBus>();

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<ResponderLines>().Lines;

    public sealed class ResponderLines {
        public List<string> Lines { get; } = [];
    }

    public interface ICounted : ICommand<int>;

    public sealed record NearCount : ICounted;

    public sealed class NearResponder(ResponderLines lines) : ITestHandler<NearCount, int> {
        public Task<Result<int>> HandleAsync(IEnvelope<NearCount> envelope) {
            lines.Lines.Add("near");
            return Task.FromResult<Result<int>>(3);
        }
    }

    public sealed class WideResponder(ResponderLines lines) : ITestHandler<ICounted, int> {
        public Task<Result<int>> HandleAsync(IEnvelope<ICounted> envelope) {
            lines.Lines.Add("wide");
            return Task.FromResult<Result<int>>(9);
        }
    }

    public sealed record Boom : ICommand<int>;

    public sealed class BoomFirstSeen(ResponderLines lines) : ITestReaction<Boom> {
        public Task<Result> HandleAsync(IEnvelope<Boom> envelope) {
            lines.Lines.Add("first");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class BoomResponder : ITestHandler<Boom, int> {
        public Task<Result<int>> HandleAsync(IEnvelope<Boom> envelope) => throw new InvalidOperationException("boom");
    }

    public sealed class BoomLastSeen(ResponderLines lines) : ITestReaction<Boom> {
        public Task<Result> HandleAsync(IEnvelope<Boom> envelope) {
            lines.Lines.Add("last");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed record Quiet : ICommand<int>;

    public sealed class QuietThrows : ITestReaction<Quiet> {
        public Task<Result> HandleAsync(IEnvelope<Quiet> envelope) => throw new InvalidOperationException("quiet");
    }

    public sealed class QuietResponder(ResponderLines lines) : ITestHandler<Quiet, int> {
        public Task<Result<int>> HandleAsync(IEnvelope<Quiet> envelope) {
            lines.Lines.Add("responder");
            return Task.FromResult<Result<int>>(5);
        }
    }

    public sealed class QuietSeen(ResponderLines lines) : ITestReaction<Quiet> {
        public Task<Result> HandleAsync(IEnvelope<Quiet> envelope) {
            lines.Lines.Add("seen");
            return Task.FromResult(Result.Success);
        }
    }
}
