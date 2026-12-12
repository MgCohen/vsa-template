namespace Bus.Tests.Registration {
    using Bus.Tests.Registration.G1;
    using Bus.Tests.Registration.G2;
    using Bus.Tests.Registration.G2Hooks;
    using Bus.Tests.Registration.G3;
    using Bus.Tests.Registration.G3ClassWins;
    using Bus.Tests.Registration.G3Distance;
    using Bus.Tests.Registration.G3Tie;
    using Bus.Tests.Registration.G5;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class RegistrationTests {
        [Test]
        public async Task G1_a_match_wins_over_a_catch_and_the_catch_takes_the_refused_handler() {
            await using var bus = TestBus.Start(
                new G1Module(),
                new PipelineBuilder<Sorted>().Runner<CatchRunner>(),
                new PipelineBuilder<Sorted>().Where<IHandler, SpecialReaction>().Runner<MatchRunner>());

            await bus.Publish(new Sorted());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "CatchRunner", "PlainReaction", "MatchRunner", "SpecialReaction" }));
        }

        [Test]
        public async Task G1_a_handler_filter_function_sends_the_handlers_that_it_refuses_to_the_catch() {
            await using var bus = TestBus.Start(
                new G1Module(),
                new PipelineBuilder<Sorted>().Filter<IHandler>(type => type == typeof(PlainReaction)).Runner<MatchRunner>(),
                new PipelineBuilder<Sorted>().Runner<CatchRunner>());

            await bus.Publish(new Sorted());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "MatchRunner", "PlainReaction", "CatchRunner", "SpecialReaction" }));
        }

        [Test]
        public async Task G1_a_message_filter_routes_only_the_message_types_that_it_accepts() {
            await using var bus = TestBus.Start(
                new G1Module(), new PipelineBuilder<IRouted>().Where<IMessage, IReplayable>().Runner<MatchRunner>());

            var kept = await bus.Publish(new Kept());
            var skipped = await bus.Publish(new Skipped());

            Assert.That(kept.IsSuccess, Is.True);
            Assert.That(skipped.Error?.Code, Is.EqualTo("message.no_handler"));
            Assert.That(bus.Lines, Is.EqualTo(new[] { "MatchRunner", "RoutedReaction Kept" }));
        }

        [Test]
        public async Task G2_a_filter_of_the_validator_kind_keeps_a_refused_validator_out_of_the_pipeline() {
            await using var open = TestBus.Start(new G2Module(), new PipelineBuilder<Checked>());
            await using var filtered = TestBus.Start(
                new G2Module(), new PipelineBuilder<Checked>().Filter<IValidation>(type => type != typeof(FailingCheck)));

            var refused = await open.Publish(new Checked());
            var passed = await filtered.Publish(new Checked());

            Assert.That(refused.Error?.Code, Is.EqualTo("checked.failed"));
            Assert.That(passed.IsSuccess, Is.True);
            Assert.That(filtered.Lines, Is.EqualTo(new[] { "CheckedReaction" }));
        }

        [Test]
        public async Task G2_a_filter_of_the_after_hook_kind_keeps_a_refused_after_hook_out_of_the_pipeline() {
            await using var bus = TestBus.Start(
                new G2HooksModule(), new PipelineBuilder<Noticed>().Filter<IAfterCall>(type => type != typeof(NoticedAfterHook)));

            await bus.Publish(new Noticed());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "NoticedBeforeHook", "NoticedReaction" }));
        }

        [Test]
        public async Task G2_a_filter_of_each_kind_applies_to_the_hooks_too() {
            await using var open = TestBus.Start(new G2HooksModule(), new PipelineBuilder<Noticed>());
            await using var filtered = TestBus.Start(
                new G2HooksModule(),
                new PipelineBuilder<Noticed>().Filter<IBehaviour>(type => type == typeof(NoticedReaction)).Runner<MatchRunner>());

            await open.Publish(new Noticed());
            await filtered.Publish(new Noticed());

            Assert.That(open.Lines, Is.EqualTo(new[] { "NoticedBeforeHook", "NoticedReaction", "NoticedAfterHook" }));
            Assert.That(filtered.Lines, Is.EqualTo(new[] { "MatchRunner", "NoticedReaction" }));
        }

        [Test]
        public async Task G3_a_handler_goes_to_the_pipeline_of_the_nearest_type() {
            await using var bus = TestBus.Start(
                new G3Module(),
                new PipelineBuilder<Moved>().Runner<WideRunner>(),
                new PipelineBuilder<Jumped>().Runner<NarrowRunner>());

            await bus.Publish(new Jumped());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "NarrowRunner", "JumpedReaction" }));
        }

        [Test]
        public async Task G3_a_class_pipeline_wins_over_an_interface_pipeline() {
            await using var bus = TestBus.Start(
                new G3Module(),
                new PipelineBuilder<Plain>().Runner<NarrowRunner>(),
                new PipelineBuilder<IMarked>().Runner<WideRunner>());

            await bus.Publish(new Dual());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "NarrowRunner", "DualReaction" }));
        }

        [Test]
        public void G3_a_handler_that_two_interface_pipelines_take_stops_the_start() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                new G3TieModule(), new PipelineBuilder<ILeft>(), new PipelineBuilder<IRight>()));

            Assert.That(error!.Message, Does.StartWith(
                "Bus.Tests.Registration.G3Tie.SplitReaction matches 2 pipelines: pipeline 1 of ILeft (no filter); "
                + "pipeline 2 of IRight (no filter). So it has no one pipeline for Split."));
        }

        [Test]
        public async Task G3_a_base_class_pipeline_wins_over_a_nearer_unrelated_interface_pipeline() {
            await using var bus = TestBus.Start(
                new G3ClassWinsModule(),
                new PipelineBuilder<IShortcut>().Runner<NarrowRunner>(),
                new PipelineBuilder<First>().Runner<WideRunner>());

            await bus.Publish(new Third());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "WideRunner", "ThirdReaction" }));
        }

        [Test]
        public void G3_nearest_means_no_narrower_pipeline_type_so_two_unrelated_interfaces_at_different_distances_tie() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                new G3DistanceModule(), new PipelineBuilder<IFar>(), new PipelineBuilder<INear>()));

            Assert.That(error!.Message, Does.StartWith(
                "Bus.Tests.Registration.G3Distance.SpreadReaction matches 2 pipelines: pipeline 1 of IFar (no filter); "
                + "pipeline 2 of INear (no filter). So it has no one pipeline for Spread."));
        }

        [Test]
        public void G4_two_pipelines_of_one_type_with_the_same_filters_stop_the_start() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                new G1Module(),
                new PipelineBuilder<Sorted>().Where<IHandler, SpecialReaction>(),
                new PipelineBuilder<Sorted>().Where<IHandler, SpecialReaction>()));

            Assert.That(error!.Message, Does.StartWith(
                "Two pipelines are registered for Bus.Tests.Registration.G1.Sorted with the same filters"));
        }

        [Test]
        public void G4_across_scopes_is_not_a_filter() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                new G1Module(), new PipelineBuilder<Sorted>(), new PipelineBuilder<Sorted>().AcrossScopes()));

            Assert.That(error!.Message, Does.StartWith(
                "Two pipelines are registered for Bus.Tests.Registration.G1.Sorted with the same filters")
                .And.EndWith("AcrossScopes() is not a filter."));
        }

        [Test]
        public async Task G5_the_default_pipeline_runs_a_handler_that_no_other_pipeline_takes() {
            await using var bus = TestBus.Start(
                new G5Module(),
                new PipelineBuilder<Ticked>().Filter<IHandler>(type => type != typeof(TickedReaction)).Runner<WideRunner>());

            var result = await bus.Publish(new Ticked());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(bus.Lines, Is.EqualTo(new[] { "TickedReaction" }));
        }
    }

    public sealed class CatchRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add(nameof(CatchRunner));
            return run(envelope);
        }
    }

    public sealed class MatchRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add(nameof(MatchRunner));
            return run(envelope);
        }
    }

    public sealed class WideRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add(nameof(WideRunner));
            return run(envelope);
        }
    }

    public sealed class NarrowRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add(nameof(NarrowRunner));
            return run(envelope);
        }
    }
}
