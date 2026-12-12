namespace EngineCore.Tests;

extern alias testing;

using Umpire.Architecture;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Definition;
using Umpire.Vsa.Commands;
using Umpire.Vsa.Requests;
using testing::Umpire.Architecture;

public sealed class ArchitectureTestBaseTests : ArchitectureTest<VsaDefinition> {
    const string Slice = "App/Features/Notebook/Slices/Archive";

    [Test]
    public void A_command_handler_in_a_slice_binds_to_the_command_handlers() {
        var place = At<SampleCommandHandler>(Slice);

        Assert.That(place.Part, Is.EqualTo("Commands.Handlers"));
        Assert.That(place.Values["Feature"], Is.EqualTo("Notebook"));
        Assert.That(place.Values["Slice"], Is.EqualTo("Archive"));
        Assert.That(place.Path, Is.EqualTo(Slice));
    }

    [Test]
    public void Two_closed_forms_of_one_generic_type_give_a_clear_message() {
        Assert.That(() => At(typeof(List<int>), Slice, typeof(List<string>)),
            Throws.ArgumentException.With.Message.Contains("two types with the name System.Collections.Generic.List`1"));
    }

    [Test]
    public void A_hook_in_a_slice_binds_to_the_hooks() {
        Assert.That(At<SampleHook>(Slice).Part, Is.EqualTo("Hooks"));
    }

    [Test]
    public void A_hook_with_the_suffix_has_no_problems() {
        Assert.That(Problems(At<SampleHook>(Slice)), Is.Empty);
    }

    [Test]
    public void A_hook_without_the_suffix_gives_the_name_to_use() {
        Assert.That(Problems(At<SampleChime>(Slice)), Is.EqualTo(new[] {
            $"SampleChime is in Hooks ({Slice}), but the name of a Hooks type ends with Hook. "
            + "Rename it to SampleChimeHook, or move it.",
        }));
    }

    [Test]
    public void An_event_hook_without_the_suffix_gives_the_name_to_use() {
        Assert.That(Problems(At<SampleRing>(Slice)), Is.EqualTo(new[] {
            $"SampleRing is in Hooks ({Slice}), but the name of a Hooks type ends with Hook. "
            + "Rename it to SampleRingHook, or move it.",
        }));
    }

    [Test]
    public void A_hook_through_an_abstract_base_needs_the_suffix() {
        Assert.That(Problems(At<SampleLoud>(Slice)), Has.Some.Contains("Rename it to SampleLoudHook"));
    }

    [Test]
    public void A_helper_follows_its_user_when_the_user_is_a_neighbor() {
        Assert.That(At<SampleDetail>(Slice, typeof(SampleRequest)).Part, Is.EqualTo("Requests.Contracts"));
    }

    [Test]
    public void A_helper_with_no_neighbor_binds_to_its_folder() {
        Assert.That(At<SampleDetail>(Slice).Part, Is.EqualTo("Slice"));
    }

    [Test]
    public void A_plain_type_in_the_infrastructure_folder_binds_to_the_infrastructure() {
        Assert.That(At("App/Features/Notebook/Infrastructure").Part, Is.EqualTo("Infrastructure"));
    }

    [Test]
    public void A_type_in_a_folder_that_the_definition_does_not_have_is_not_mapped() {
        var place = At("App/Features/Notebook/Contracts");

        Assert.That(place.IsMapped, Is.False);
        Assert.That(place.Part, Is.EqualTo("None"));
    }

    [Test]
    public void A_type_in_a_pack_folder_binds_to_the_pack() {
        Assert.That(At("App/Packs/Ecs/Kernel").Part, Is.EqualTo("Pack"));
    }

    [Test]
    public void A_request_handler_does_not_use_a_request_of_another_slice() {
        var handler = At<SampleRequestHandler>(Slice);
        var request = At<SampleRequest>("App/Features/Notebook/Slices/GetNote");

        Assert.That(MayUse(handler, request).Permission, Is.EqualTo(Permission.Deny));
    }

    [Test]
    public void A_command_handler_uses_a_command_of_another_slice() {
        var handler = At<SampleCommandHandler>(Slice);
        var command = At<SampleCommand>("App/Features/Notebook/Slices/GetNote");

        Assert.That(MayUse(handler, command).Permission, Is.EqualTo(Permission.Allow));
    }

    [Test]
    public void A_validator_in_a_slice_binds_to_the_validators() {
        Assert.That(At<SampleValidator>(Slice).Part, Is.EqualTo("Slice.Validators"));
    }

    [Test]
    public void A_validator_uses_the_request_of_its_slice() {
        var validator = At<SampleValidator>(Slice);
        var request = At<SampleRequest>(Slice);

        Assert.That(MayUse(validator, request).Permission, Is.EqualTo(Permission.Allow));
    }

    [Test]
    public void A_validator_does_not_use_a_request_of_another_slice() {
        var validator = At<SampleValidator>(Slice);
        var request = At<SampleRequest>("App/Features/Notebook/Slices/GetNote");

        Assert.That(MayUse(validator, request).Permission, Is.EqualTo(Permission.Deny));
    }

    [Test]
    public void A_validator_does_not_use_the_infrastructure() {
        var validator = At<SampleValidator>(Slice);

        Assert.That(MayUse(validator, At("App/Features/Notebook/Infrastructure")).Permission, Is.EqualTo(Permission.Deny));
    }

    [Test]
    public void A_validator_uses_a_base_command_of_a_plugin() {
        var validator = At<SampleValidator>(Slice);
        var baseCommand = At<SampleCommand>("App/Plugins/Journal/Commands");

        Assert.That(baseCommand.Part, Is.EqualTo("Commands.Contracts"));
        Assert.That(MayUse(validator, baseCommand).Permission, Is.EqualTo(Permission.Allow));
    }

    [Test]
    public void A_validator_uses_a_request_handler_of_a_plugin() {
        var validator = At<SampleValidator>(Slice);
        var handler = At<SampleRequestHandler>("App/Plugins/Journal/Requests");

        Assert.That(MayUse(validator, handler).Permission, Is.EqualTo(Permission.Allow));
    }

    [Test]
    public void A_subclass_with_no_user_follows_its_base_class() {
        var place = At<SampleCheck>(Slice, typeof(SampleCheckBase), typeof(SampleCheckingHandler));

        Assert.That(place.Part, Is.EqualTo("Requests.Handlers"));
    }

    [Test]
    public void A_subclass_with_no_base_class_in_its_folder_binds_to_its_folder() {
        Assert.That(At<SampleCheck>(Slice).Part, Is.EqualTo("Slice"));
    }

    [Test]
    public void A_use_of_a_place_that_is_not_mapped_throws() {
        var notMapped = At("App/Features/Notebook/Contracts");

        Assert.Throws<InvalidOperationException>(() => MayUse(notMapped, At("App/Features/Notebook/Domain")));
    }

    public sealed record SampleRequest : IRequest<SampleResponse> {
        public static Effect Effect => Effect.Read;
        public SampleDetail? Detail { get; init; }
    }

    public sealed record SampleResponse : IResponse;

    public sealed record SampleDetail(string Text);

    public sealed record SampleCommand : Umpire.Messages.Contracts.ICommand<SampleResponse>;

    public sealed class SampleRequestHandler : RequestHandler<SampleRequest, SampleResponse> {
        public override Task<Umpire.Messages.Contracts.Result<SampleResponse>> HandleAsync(
            Umpire.Messages.Contracts.IEnvelope<SampleRequest> envelope) => throw new NotSupportedException();
    }

    public sealed class SampleCommandHandler : CommandHandler<SampleCommand, SampleResponse> {
        public override Task<Umpire.Messages.Contracts.Result<SampleResponse>> HandleAsync(
            Umpire.Messages.Contracts.IEnvelope<SampleCommand> envelope) => throw new NotSupportedException();
    }

    public sealed class SampleValidator : Umpire.Messages.Handlers.Validator<SampleRequest> {
        public override Umpire.Messages.Contracts.Error? Validate(Umpire.Messages.Contracts.IEnvelope<SampleRequest> envelope) => null;
    }

    public abstract class SampleCheckBase {
        public abstract bool Passes(SampleRequest request);
    }

    public sealed class SampleCheck : SampleCheckBase {
        public override bool Passes(SampleRequest request) => true;
    }

    public sealed class SampleCheckingHandler(SampleCheckBase check) : RequestHandler<SampleRequest, SampleResponse> {
        public override Task<Umpire.Messages.Contracts.Result<SampleResponse>> HandleAsync(
            Umpire.Messages.Contracts.IEnvelope<SampleRequest> envelope) =>
            check.Passes(envelope.Message) ? throw new NotSupportedException() : throw new InvalidOperationException();
    }

    public sealed class SampleHook : Umpire.Messages.Handlers.BeforeHook<SampleCommand> {
        public override Task<SampleCommand> BeforeAsync(Umpire.Messages.Contracts.IEnvelope<SampleCommand> envelope) =>
            Task.FromResult(envelope.Message);
    }

    public sealed class SampleChime : Umpire.Messages.Handlers.BeforeHook<SampleCommand> {
        public override Task<SampleCommand> BeforeAsync(Umpire.Messages.Contracts.IEnvelope<SampleCommand> envelope) =>
            Task.FromResult(envelope.Message);
    }

    public sealed record SampleRang : Umpire.Vsa.Events.IntegrationEvent;

    public sealed class SampleRing : Umpire.Messages.Handlers.AfterHook<SampleRang> {
        public override Task AfterAsync(
            Umpire.Messages.Contracts.IEnvelope<SampleRang> envelope, IMessageResult outcome) => Task.CompletedTask;
    }

    public abstract class SampleBellHook : Umpire.Messages.Handlers.BeforeHook<SampleCommand>;

    public sealed class SampleLoud : SampleBellHook {
        public override Task<SampleCommand> BeforeAsync(Umpire.Messages.Contracts.IEnvelope<SampleCommand> envelope) =>
            Task.FromResult(envelope.Message);
    }
}
