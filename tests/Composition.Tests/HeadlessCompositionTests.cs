namespace Composition.Tests;

using Answers;
using Answers.Slices.Answer;
using Answers.Slices.GetItem;
using Answers.Slices.ListAll;
using Echo;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Kernels;

public sealed class HeadlessCompositionTests {
    [Test]
    public void The_test_app_runs_with_no_AspNetCore_framework() {
        var runtimeConfig = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Composition.Tests.runtimeconfig.json"));

        Assert.That(runtimeConfig, Does.Not.Contain("Microsoft.AspNetCore"));
        Assert.That(AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name),
            Has.None.StartsWith("Microsoft.AspNetCore"));
    }

    [Test]
    public void A_command_with_two_handlers_stops_the_build() {
        var app = App(new EchoModule());

        var error = Assert.Throws<InvalidOperationException>(() => app.Build());

        Assert.That(error.Message, Does.StartWith("Command Echo.Slices.Echo.EchoCommand has two handlers:"));
    }

    [Test]
    public async Task A_request_goes_to_its_handler_in_process_with_no_route() {
        using var host = App(new AnswersModule()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var id = Guid.NewGuid();

        var response = await scope.ServiceProvider.GetRequiredService<IRequestSender>()
            .SendAsync(new GetItemRequest(id, 2, false));

        Assert.That(response.Value, Is.EqualTo(new GetItemResponse(id, 2, false)));
    }

    [Test]
    public async Task A_request_error_comes_back_in_the_result() {
        using var host = App(new AnswersModule()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var requests = scope.ServiceProvider.GetRequiredService<IRequestSender>();

        var result = await requests.SendAsync(new AnswerRequest("answers.not_found"));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(new Error("answers.not_found", "The test error.")));
        Assert.That(result.Envelope?.State, Is.EqualTo(EnvelopeState.Accepted));
    }

    [Test]
    public async Task A_request_with_no_handler_is_an_error() {
        using var host = App().Build();
        await using var scope = host.Services.CreateAsyncScope();
        var requests = scope.ServiceProvider.GetRequiredService<IRequestSender>();

        var error = Assert.ThrowsAsync<InvalidOperationException>(() => requests.SendAsync(new ListAllRequest()));

        Assert.That(error!.Message, Does.StartWith("Answers.Slices.ListAll.ListAllRequest has no handler"));
    }

    static TestApp App(params Module[] modules) => new(modules);
}
