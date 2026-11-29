namespace Composition.Tests;

using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Composition;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Vsa.Handlers.Requests;

[NonParallelizable]
public sealed class LocalHostTests {
    LocalApp<TestLocalHost> app = null!;

    [SetUp]
    public void StartApp() {
        app = new LocalApp<TestLocalHost>(new PingModule());
        app.Start();
    }

    [TearDown]
    public void StopApp() => app.Stop();

    [Test]
    public void Send_gives_the_message_result_with_the_response() {
        var result = app.Host.Send((object)new PingRequest("Ann"));

        Assert.That(result.Value, Is.EqualTo(new PingResponse("Hello Ann")));
        Assert.That(result.Error, Is.Null);
    }

    [Test]
    public void Send_of_a_request_gives_the_typed_result() {
        Result<PingResponse> result = app.Host.Send(new PingRequest("Ann"));

        Assert.That(result.Value.Text, Is.EqualTo("Hello Ann"));
    }

    [Test]
    public async Task SendAsync_of_a_request_gives_the_typed_result() {
        var result = await app.Host.SendAsync(new PingRequest("Bo"));

        Assert.That(result.Value.Text, Is.EqualTo("Hello Bo"));
    }

    [Test]
    public void An_error_of_the_handler_is_the_error_of_the_result() {
        var typed = app.Host.Send(new PingRequest(""));
        var untyped = app.Host.Send((object)new PingRequest(""));

        Assert.That(typed.IsSuccess, Is.False);
        Assert.That(untyped.Error, Is.Not.Null);
    }

    [Test]
    public void A_message_with_no_operation_gives_a_clear_error() {
        var error = Assert.Throws<InvalidOperationException>(() => app.Host.Send(new NotARequest()));

        Assert.That(error!.Message, Does.StartWith(
            $"TestLocalHost does not expose {typeof(NotARequest).FullName}. A host exposes only requests"));
    }

    [Test]
    public void Send_before_Start_gives_a_clear_error() {
        var stopped = new LocalApp<TestLocalHost>(new PingModule());

        var error = Assert.Throws<InvalidOperationException>(() => stopped.Host.Send(new PingRequest("Ann")));

        Assert.That(error!.Message, Is.EqualTo("TestLocalHost does not run. Run the app with this host before Send."));
    }

    [Test]
    public void The_app_is_ready_to_send_when_Start_returns() =>
        Assert.That(app.State, Is.EqualTo(AppState.Running));

    [Test]
    public void The_app_stops_and_starts_again() {
        app.Stop();

        Assert.That(app.State, Is.EqualTo(AppState.Stopped));
        Assert.Throws<InvalidOperationException>(() => app.Host.Send(new PingRequest("Ann")));

        app.Start();

        Assert.That(app.Host.Send(new PingRequest("Cy")).Value.Text, Is.EqualTo("Hello Cy"));
    }

    [Test]
    public void A_request_that_derives_from_a_handled_request_goes_to_that_handler() =>
        Assert.That(app.Host.Send((object)new LoudPingRequest("Di")).Value, Is.EqualTo(new PingResponse("Hello Di")));

    [Test]
    public async Task Stop_waits_for_a_send_in_progress() {
        SlowHandler.Entered.Reset();
        SlowHandler.Release.Reset();
        var send = Task.Run(() => app.Host.SendAsync(new SlowRequest()));
        Assert.That(SlowHandler.Entered.Wait(TimeSpan.FromSeconds(5)), Is.True);

        var stop = Task.Run(app.Stop);

        Assert.That(stop.Wait(TimeSpan.FromMilliseconds(200)), Is.False);
        SlowHandler.Release.Set();
        Assert.That(stop.Wait(TimeSpan.FromSeconds(5)), Is.True);
        Assert.That((await send).Value, Is.EqualTo(new SlowResponse()));
    }

    [Test]
    public void Two_sends_share_one_scope() {
        var first = app.Host.Send(new ScopeRequest()).Value.Scope;
        var second = app.Host.Send(new ScopeRequest()).Value.Scope;

        Assert.That(second, Is.SameAs(first));
    }

    [Test]
    public void A_new_run_gets_a_new_scope() {
        var first = app.Host.Send(new ScopeRequest()).Value.Scope;
        app.Stop();
        app.Start();

        Assert.That(app.Host.Send(new ScopeRequest()).Value.Scope, Is.Not.SameAs(first));
    }

    [Test]
    public void Stop_cancels_a_send_that_waits_for_the_context_of_the_scope() {
        app.Stop();
        var context = new QueuedContext();
        SynchronizationContext.SetSynchronizationContext(context);
        try {
            app.Start();
        } finally {
            SynchronizationContext.SetSynchronizationContext(null);
        }
        var send = Task.Run(() => app.Host.SendAsync(new PingRequest("Ann")));
        Assert.That(context.Posted.Wait(TimeSpan.FromSeconds(5)), Is.True);

        var stop = new Thread(() => {
            SynchronizationContext.SetSynchronizationContext(context);
            app.Stop();
        });
        stop.Start();

        Assert.That(stop.Join(TimeSpan.FromSeconds(5)), Is.True);
        Assert.That(((IAsyncResult)send).AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(5)), Is.True);
        Assert.That(send.IsCanceled, Is.True);
        context.RunPosted();
    }

    [Test]
    public void Send_exists_only_on_a_LocalHost() {
        var hosts = new[] { typeof(LocalHostApps), typeof(LocalRequests) }
            .SelectMany(type => type.GetMethods())
            .Where(method => method.Name is "Send" or "SendAsync")
            .Select(method => method.GetParameters()[0].ParameterType)
            .ToList();

        Assert.That(hosts, Has.Count.EqualTo(5).And.All.EqualTo(typeof(LocalHost)));
    }

    public sealed class PingModule : Module;

    sealed class QueuedContext : SynchronizationContext {
        readonly System.Collections.Concurrent.ConcurrentQueue<Action> posts = new();

        public ManualResetEventSlim Posted { get; } = new();

        public override void Post(SendOrPostCallback d, object? state) {
            posts.Enqueue(() => d(state));
            Posted.Set();
        }

        public void RunPosted() {
            while (posts.TryDequeue(out var post)) {
                post();
            }
        }
    }

    public sealed record PingResponse(string Text) : IResponse;

    public record PingRequest(string Name) : IRequest<PingResponse>;

    public sealed record LoudPingRequest(string Name) : PingRequest(Name);

    public sealed record NotARequest;

    public sealed record SlowRequest : IRequest<SlowResponse>;

    public sealed record SlowResponse : IResponse;

    public sealed record ScopeRequest : IRequest<ScopeResponse>;

    public sealed record ScopeResponse(IServiceProvider Scope) : IResponse;

    public sealed class ScopeHandler : RequestHandler<ScopeRequest, ScopeResponse> {
        public override Task<Result<ScopeResponse>> HandleAsync(IEnvelope<ScopeRequest> envelope) =>
            Task.FromResult<Result<ScopeResponse>>(new ScopeResponse(envelope.Services));
    }

    public sealed class SlowHandler :RequestHandler<SlowRequest, SlowResponse> {
        public static readonly ManualResetEventSlim Entered = new();
        public static readonly ManualResetEventSlim Release = new();

        public override Task<Result<SlowResponse>> HandleAsync(IEnvelope<SlowRequest> envelope) {
            Entered.Set();
            Release.Wait(TimeSpan.FromSeconds(10));
            return Task.FromResult<Result<SlowResponse>>(new SlowResponse());
        }
    }

    public sealed class PingHandler : RequestHandler<PingRequest, PingResponse> {
        public override Task<Result<PingResponse>> HandleAsync(IEnvelope<PingRequest> envelope) =>
            Task.FromResult<Result<PingResponse>>(envelope.Message.Name.Length == 0
                ? new Error("ping.name", "Give a name.")
                : new PingResponse($"Hello {envelope.Message.Name}"));
    }
}
