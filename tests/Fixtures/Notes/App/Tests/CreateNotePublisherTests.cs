namespace Notes.Tests;

using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Notes.Features.Notebook.Slices.CreateNote;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Testing.Unit;

public sealed class CreateNotePublisherTests : VsaUnitTest {
    IBus bus = null!;

    [Test]
    public void Failure_of_the_publisher_stops_the_request() =>
        Assert.ThrowsAsync<TimeoutException>(() => Handle(new CreateNoteRequest(Guid.NewGuid(), "Title")));

    protected override void Configure(IServiceCollection services) {
        bus = Mock<IBus>();
        bus.Publish(Arg.Any<NoteCreated>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException());
    }
}
