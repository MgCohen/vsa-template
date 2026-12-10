namespace EngineCore.Tests;

using Umpire.Architecture;
using global::Tests.Shared;
using Umpire.Kernels.Blocks;
using Umpire.Vsa.Definition;

public sealed class VsaRulesTests {
    static readonly ResolvedDefinition Resolved = new(new VsaDefinition());

    [TestCase("Requests.Handlers", "Commands.Contracts", "Allow")]
    [TestCase("Requests.Handlers", "Requests.Contracts", "Deny")]
    [TestCase("Commands.Handlers", "Commands.Handlers", "Deny")]
    public void A_slice_uses_only_the_commands_and_events_of_another_slice(string from, string to, string expected) {
        var user = Place("Feature", from);
        var target = Place("Feature", to, slice: "other");

        Assert.That(
            MayUse(user, target).Permission,
            Is.EqualTo(OptionValue.Of<Permission>(expected)));
    }

    [TestCase(typeof(Umpire.Vsa.Commands.BeforeCommandHook<>), "Commands.Hooks")]
    [TestCase(typeof(Umpire.Vsa.Commands.AfterCommandHook<,>), "Commands.Hooks")]
    [TestCase(typeof(Umpire.Vsa.Events.BeforeEventHook<>), "Events.Hooks")]
    [TestCase(typeof(Umpire.Vsa.Events.AfterEventHook<>), "Events.Hooks")]
    public void A_hook_binds_to_the_handlers_of_its_target_kind(Type hookBase, string part) {
        var owners = Resolved.Parts.Where(p => p.Types.Contains(hookBase)).Select(p => p.Name).Distinct();

        Assert.That(owners, Is.EqualTo(new[] { part }));
    }

    [Test]
    public void A_slice_counts_the_handlers_and_the_hooks_of_each_message_kind_as_its_kinds() {
        var oneKind = new Compiler(new VsaDefinition()).Counts.Single(count => count.OneKind);

        Assert.That(oneKind.CountedParts!.Select(part => part.Name).Distinct(), Is.EquivalentTo(new[] {
            "Requests.Handlers", "Events.Handlers", "Events.Hooks", "Commands.Handlers", "Commands.Hooks",
        }));
    }

    [TestCase(typeof(Umpire.Messages.Contracts.IRequest<>))]
    [TestCase(typeof(Umpire.Messages.Contracts.IResponse))]
    public void The_request_bases_bind_to_the_message_contracts_of_the_core(Type requestBase) {
        var owners = Resolved.Parts.Where(p => p.Types.Contains(requestBase)).Select(p => p.Name).Distinct();

        Assert.That(owners, Is.EqualTo(new[] { "Requests.Contracts" }));
    }

    [TestCase("Infrastructure", "Domain", "Allow")]
    [TestCase("Domain", "Infrastructure", "Deny")]
    [TestCase("Commands", "Events", "Deny")]
    [TestCase("Requests", "Domain", "Deny")]
    [TestCase("Views", "Commands", "Deny")]
    public void A_kernel_layer_uses_only_the_layers_of_its_project_references(string from, string to, string expected) {
        Assert.That(
            MayUse(Place("Kernel", from), Place("Kernel", to)).Permission,
            Is.EqualTo(OptionValue.Of<Permission>(expected)));
    }

    [TestCase("Feature", "Feature", "Allow")]
    [TestCase("Feature", "Domain", "Deny")]
    public void The_app_host_uses_the_framework_entry_and_only_the_root_class_of_a_module(string group, string to, string expected) {
        Assert.That(
            MayUse(Place("App", "Host"), Place(group, to)).Permission,
            Is.EqualTo(OptionValue.Of<Permission>(expected)));
    }

    [TestCase("Presenters", "Feature", "Domain.Shared", "B")]
    [TestCase("Feature", "Plugin", "Infrastructure", "A")]
    public void A_use_only_target_is_allowed_with_internal_access(string from, string group, string to, string feature) {
        var decision = MayUse(Place("Feature", from), Place(group, to, feature));

        Assert.That((decision.Permission, decision.Rule?.Access), Is.EqualTo((Permission.Allow, (Access?)Access.Internal)));
    }

    [Test]
    public void A_module_root_uses_the_framework_with_public_access() {
        var decision = MayUse(Place("Feature", "Feature"), Place("Kernel", "Domain"));

        Assert.That((decision.Permission, decision.Rule?.Access), Is.EqualTo((Permission.Allow, (Access?)Access.Public)));
    }

    [TestCase("Requests.Contracts", "Requests.Handlers")]
    public void A_contract_does_not_use_a_handler_of_its_own_slice(string contract, string handler) {
        Assert.That(MayUse(Place("Feature", contract), Place("Feature", handler)).Permission, Is.EqualTo(Permission.Deny));
    }

    [TestCase("Infrastructure")]
    public void A_plugin_layer_uses_the_same_layer_of_another_plugin(string layer) {
        var part = Resolved.Parts.Single(p => p.Name == layer && p.Groups.Any(g => g.Name == "Plugin"));

        var decision = Resolved.DecisionFor(
            part, new Dictionary<string, string> { ["Plugin"] = "A" }, part, new Dictionary<string, string> { ["Plugin"] = "B" });

        Assert.That(decision.Permission, Is.EqualTo(Permission.Allow));
    }

    [TestCase("Commands.Hooks")]
    public void A_slice_uses_the_Slices_Shared_folder_of_its_own_feature_only(string user) {
        Assert.Multiple(() => {
            Assert.That(MayUse(Place("Feature", user), Place("Feature", "Slice.Shared")).Permission, Is.EqualTo(Permission.Allow));
            Assert.That(MayUse(Place("Feature", user), Place("Feature", "Slice.Shared", feature: "B")).Permission, Is.EqualTo(Permission.Deny));
        });
    }

    [TestCase("Feature", "Commands.Handlers", "Allow")]
    public void The_app_class_and_the_modules_use_the_packs_of_the_app(string group, string user, string expected) {
        Assert.That(
            MayUse(Place(group, user), Place("Pack", "Pack")).Permission,
            Is.EqualTo(OptionValue.Of<Permission>(expected)));
    }

    [Test]
    public void A_folder_in_Packs_is_the_place_of_a_pack_block() {
        var type = TestTypes.Of("App.Packs.Ecs.Kernel.EcsSystem", "App", "C:/app/App/Packs/Ecs/Kernel/EcsSystem.cs");

        var bindings = Resolved.Place([type], "C:/app", ["C:/app/App/Packs/Ecs"]);

        Assert.That(bindings.Unmapped, Is.Empty);
        Assert.That(bindings.All.Single().Part.Is(typeof(Pack)), Is.True);
    }

    [Test]
    public void A_type_at_the_block_root_of_a_VSA_app_has_no_part() {
        var type = TestTypes.Of("App.Stray", "App", "C:/app/Stray.cs");

        var bindings = Resolved.Place([type], "C:/app");

        Assert.That(bindings.Unmapped.Select(u => u.Type.Ref.Name), Is.EqualTo(new[] { "Stray" }));
    }

    [Test]
    public void A_compiler_type_nested_in_a_type_has_no_part() {
        var type = TestTypes.Of("App.Stray+<App.IFoo.Run>d__3", "App", "C:/app/Stray.cs");

        var bindings = Resolved.Place([type], "C:/app");

        Assert.That(bindings.All.Concat<object>(bindings.Unmapped), Is.Empty);
    }

    [Test]
    public void A_hook_override_adds_a_part_to_each_feature() {
        var paths = new ResolvedDefinition(new ExtraFeaturePart()).Parts.Select(p => p.Path);

        Assert.That(paths, Does.Contain("App/Features/{feature}/Extra"));
    }

    [TestCase(typeof(Umpire.Vsa.Definition.Feature))]
    [TestCase(typeof(Umpire.Vsa.Definition.Plugin))]
    public void A_module_kind_is_a_module_and_not_a_layer(Type kind) {
        Assert.That(kind.IsAssignableTo(typeof(Module)), Is.True);
        Assert.That(kind.IsAssignableTo(typeof(Layer)), Is.False);
    }

    [TestCase("/_/packs/Vsa/Kernel/Commands/ICommand.cs", "Commands", "Kernel")]
    [TestCase("/_/packs/Vsa/Kernel/Commands/CommandHandler.cs", "Commands", "Kernel")]
    [TestCase("/_/framework/Components/Messages/Contracts/Envelope.cs", "MessagesParts.Contracts", "MessagesComponent")]
    [TestCase("C:/repo/packs/Vsa/Kernel/Domain/Entity.cs", "Domain", "Kernel")]
    [TestCase("/_/framework/Kernel/Hosts/AppHost.cs", "Hosts", "Core")]
    [TestCase("/_/framework/Kernel/App/App.cs", "KernelParts.App", "Core")]
    [TestCase("/_/framework/Kernel/Messages/Pipeline/Pipelines.cs", "KernelParts.Messages", "Core")]
    public void A_type_of_a_DLL_binds_to_the_body_part_of_its_source_path(string file, string part, string block) {
        var type = TestTypes.Of("Umpire.Some.Type", "Umpire", file);

        var bound = Resolved.Place([type], Path.GetFullPath("Demo")).Of(type.Ref.FullName);

        Assert.Multiple(() => {
            Assert.That(bound?.Part.Name, Is.EqualTo(part));
            Assert.That(bound?.Part.SelfAndAncestors().Select(p => p.Name), Does.Contain(block));
            Assert.That(bound?.External, Is.True);
        });
    }

    [Test]
    public void A_type_of_a_DLL_with_no_folder_of_a_placed_block_is_not_bound() {
        var type = TestTypes.Of("Other.Type", "Other", "/_/src/Other/Type.cs");

        Assert.That(Resolved.Place([type], Path.GetFullPath("Demo")).Of(type.Ref.FullName), Is.Null);
    }

    [Test]
    public void A_domain_use_of_a_request_sender_in_the_VSA_runtime_DLL_is_denied() {
        var block = Path.GetFullPath("Demo");
        var sender = TestTypes.Of("Umpire.Vsa.Commands.ICommand`1", "Umpire.Vsa", "/_/packs/Vsa/Kernel/Commands/ICommand.cs");
        var order = AppType(block, "Demo.Features.Shop.Domain.Order", "App/Features/Shop/Domain/Order.cs").Mentioning(sender);

        var bindings = Resolved.Place([order, sender], block);

        Assert.That(bindings.Of(sender.Ref.FullName)?.Part.Name, Is.EqualTo("Commands"));
        Assert.That(Resolved.DecisionFor(bindings.Of(order.Ref.FullName)!, bindings.Of(sender.Ref.FullName)!).Permission, Is.EqualTo(Permission.Deny));
    }

    [TestCase(RelationKind.Mention)]
    [TestCase(RelationKind.Use)]
    [TestCase(RelationKind.Expose)]
    [TestCase(RelationKind.Attribute)]
    public void A_helper_follows_a_neighbor_that_names_it_in_a_relation_of_any_kind(RelationKind kind) {
        var block = Path.GetFullPath("Demo");
        var helper = AppType(block, "Demo.Features.Shop.Slices.Buy.BuyDetail", "App/Features/Shop/Slices/Buy/BuyDetail.cs");
        var request = AppType(block, "Demo.Features.Shop.Slices.Buy.BuyRequest", "App/Features/Shop/Slices/Buy/BuyRequest.cs")
            .Linked(RelationKind.Implements, typeof(Umpire.Messages.Contracts.IRequest<>).FullName!)
            .Linked(kind, helper.Ref.FullName);

        var bindings = Resolved.Place([request, helper], block);

        Assert.Multiple(() => {
            Assert.That(request.Mentions(helper.Ref), Is.True);
            Assert.That(bindings.Of(request.Ref.FullName)?.Part.Name, Is.EqualTo("Requests.Contracts"));
            Assert.That(bindings.Of(helper.Ref.FullName)?.Part.Name, Is.EqualTo("Requests.Contracts"));
        });
    }

    [Test]
    public void An_app_type_with_an_Umpire_namespace_binds_to_its_folder_and_not_to_the_kernel() {
        var block = Path.GetFullPath("Demo");
        var order = AppType(block, "Umpire.Demo.Features.Shop.Domain.Order", "App/Features/Shop/Domain/Order.cs");

        var bound = Resolved.Place([order], block).Of(order.Ref.FullName);

        Assert.That(bound?.External, Is.False);
        Assert.That(bound?.Part.Name, Is.EqualTo("Domain"));
    }

    [Test]
    public void An_app_folder_named_Kernel_in_the_runtime_root_does_not_bind_to_the_kernel_root() {
        var block = Path.GetFullPath("Demo");
        var thing = AppType(block, "Demo.Features.X.Kernel.Thing", "App/Features/X/Kernel/Thing.cs");

        var bound = Resolved.Place([thing], block).Of(thing.Ref.FullName);

        Assert.That(bound?.External, Is.Not.True);
        Assert.That(bound?.Part.SelfAndAncestors().Select(p => p.Concept?.GetType()) ?? [],
            Has.None.EqualTo(typeof(Umpire.Architecture.Blocks.Kernel)));
    }

    static SourceType AppType(string block, string fullName, string file) => TestTypes.Of(fullName, "Demo", Path.Combine(block, file));

    static Decision MayUse(PartPlace from, PartPlace to) =>
        Resolved.DecisionFor(from.Part, from.Values, to.Part, to.Values);

    static PartPlace Place(string group, string name, string feature = "A", string slice = "s1") {
        var part = Resolved.Parts.Single(p => p.Name == name && p.SelfAndAncestors().Any(a => a.Name == group));
        var values = part.Groups.ToDictionary(i => i.Name, i => i.Name switch {
            "Feature" => feature,
            "Slice" => slice,
            _ => "P",
        });
        return new PartPlace(part, values);
    }

    sealed record PartPlace(Part Part, IReadOnlyDictionary<string, string> Values);

    sealed class ExtraFeaturePart : VsaDefinition {
        protected override void Define(Part root, Part kernel) {
            root.For<Umpire.Vsa.Definition.Feature>().Add<Extra>();
        }
    }

    sealed record Extra : Layer;
}
