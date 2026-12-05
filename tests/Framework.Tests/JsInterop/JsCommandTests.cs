namespace Framework.Tests.JsInterop;

using Framework.Tests.Host;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Commands;
using Umpire.Vsa.Plugins.JsInterop;
using Umpire.Vsa.Plugins.JsInterop.Contracts.Commands;
using Umpire.Vsa.Plugins.JsInterop.Handlers.Commands;

[Parallelizable(ParallelScope.Children)]
public sealed class JsCommandTests {
    const string Url = "https://example.test/";

    [TestCaseSource(nameof(NativeCommands))]
    public async Task A_command_with_no_value_calls_its_function_with_its_arguments(
        ICommand<Unit> command, string function, object?[] arguments) {
        var js = new FakeJsRuntime();

        var result = await PublishAsync(js, command);

        Assert.That(result.IsSuccess, Is.True, result.Error?.Message);
        Assert.That(js.Calls, Is.EqualTo(new[] { new JsCall(function, arguments) }));
    }

    [Test]
    public async Task A_command_with_a_value_returns_the_value_of_its_function() {
        var js = new FakeJsRuntime { Value = true };

        var result = await PublishAsync(js, new AskConfirm("Delete the note?"));

        Assert.That(result.Value, Is.True);
        Assert.That(js.Calls, Is.EqualTo(new[] { new JsCall("confirm", ["Delete the note?"]) }));
    }

    [Test]
    public async Task A_command_with_a_nullable_value_returns_null() {
        var result = await PublishAsync(new FakeJsRuntime(), new ReadLocal("theme"));

        Assert.That(result.IsSuccess, Is.True, result.Error?.Message);
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public async Task An_app_command_closes_the_open_handler() {
        var js = new FakeJsRuntime { Value = 3 };

        var result = await PublishAsync(js, new CountItems("ul"));

        Assert.That(result.Value, Is.EqualTo(3));
        Assert.That(js.Calls.Single().Function, Is.EqualTo("app.countItems"));
    }

    [Test]
    public async Task A_JS_error_is_the_error_js_failed() {
        var js = new FakeJsRuntime { Failure = new JSException("clipboard is blocked") };

        var result = await PublishAsync(js, new CopyText("note"));

        Assert.That(result.Error?.Code, Is.EqualTo(JsCommandHandler<Unit>.FailedCode));
        Assert.That(result.Error?.Message,
            Does.Contain("navigator.clipboard.writeText").And.Contain("clipboard is blocked"));
    }

    [Test]
    public async Task A_closed_circuit_is_the_error_js_failed() {
        var js = new FakeJsRuntime { Failure = new JSDisconnectedException("closed") };

        var result = await PublishAsync(js, new AskConfirm("Delete the note?"));

        Assert.That(result.Error?.Code, Is.EqualTo(JsCommandHandler<bool>.FailedCode));
    }

    [Test]
    public async Task A_scope_with_no_interactive_render_gives_the_error_js_not_ready() {
        var js = new FakeJsRuntime {
            Failure = new InvalidOperationException("JavaScript interop calls cannot be issued"),
        };

        var result = await PublishAsync(js, new CopyText("note"));

        Assert.That(result.Error?.Code, Is.EqualTo(JsCommandHandler<Unit>.NotReadyCode));
        Assert.That(result.Error?.Message, Does.Contain("navigator.clipboard.writeText"));
    }

    [Test]
    public async Task A_host_with_no_JS_runtime_gives_the_error_js_no_runtime() {
        using var app = await WebApps.OnTestServer(new JsInteropPlugin()).Start();
        await using var scope = app.Services.CreateAsyncScope();

        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var result = await bus.Publish(new CopyText("note"), default);

        Assert.That(result.Error?.Code, Is.EqualTo(JsCommandHandler<Unit>.NoRuntimeCode));
        Assert.That(result.Error?.Message, Does.Contain(nameof(CopyText)).And.Contain("no JS runtime"));
    }

    [Test]
    public async Task An_app_with_no_JsInterop_plugin_has_no_handler_for_a_JS_command() {
        using var app = await WebApps.OnTestServer().Start();
        await using var scope = app.Services.CreateAsyncScope();

        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var result = await bus.Publish(new CopyText("note"), default);

        Assert.That(result.Error?.Message, Does.Contain("CopyText has no handler"));
    }

    static IEnumerable<TestCaseData> NativeCommands() {
        yield return new TestCaseData(new CopyText("note"), "navigator.clipboard.writeText", new object?[] { "note" })
            .SetArgDisplayNames(nameof(CopyText));
        yield return new TestCaseData(new OpenTab(Url), "open", new object?[] { Url, OpenTab.NewTab, OpenTab.NoOpener })
            .SetArgDisplayNames(nameof(OpenTab));
        yield return new TestCaseData(new WriteLocal("theme", "dark"), "localStorage.setItem",
            new object?[] { "theme", "dark" }).SetArgDisplayNames(nameof(WriteLocal));
    }

    static async Task<Result<TResult>> PublishAsync<TResult>(FakeJsRuntime js, ICommand<TResult> command) {
        using var app = await WebApps.OnTestServer(new JsInteropPlugin())
            .With(services => services.AddScoped<IJSRuntime>(_ => js))
            .Start();
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(command, default);
    }

    public sealed record CountItems(string Selector) : JsCommand<int> {
        public override string Function => "app.countItems";

        public override object?[] Arguments => [Selector];
    }

    sealed record JsCall(string Function, object?[] Arguments) {
        public bool Equals(JsCall? other) =>
            other is not null && Function == other.Function && Arguments.SequenceEqual(other.Arguments);

        public override int GetHashCode() => Function.GetHashCode(StringComparison.Ordinal);
    }

    sealed class FakeJsRuntime : IJSRuntime {
        public List<JsCall> Calls { get; } = [];

        public object? Value { get; init; }

        public Exception? Failure { get; init; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier, CancellationToken cancellationToken, object?[]? args) {
            Calls.Add(new JsCall(identifier, args ?? []));
            if (Failure is not null) {
                return ValueTask.FromException<TValue>(Failure);
            }
            return ValueTask.FromResult(Value is TValue value ? value : default!);
        }
    }
}
