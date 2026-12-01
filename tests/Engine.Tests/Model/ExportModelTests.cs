namespace CheckModel.Tests;

using Blocks.Domain.Shared;
using Engine.Tests;
using Facts.Domain.Shared;
using LoadApp.Domain.Shared;
using Microsoft.Extensions.DependencyInjection;
using Model.Slices.ExportModel;
using Operations.Domain.Shared;
using Umpire.CheckModel;

public sealed class ExportModelTests {
    [Test]
    public async Task The_export_operation_writes_the_definition_and_the_block() {
        using var temp = new TempState();
        var app = new AppInput(new EveryFormArchitecture(), Tree(temp.Block), [], new Dictionary<string, Umpire.Architecture.Source>()) {
            Projects = ["Sample"],
        };

        var result = await Send(new ExportModelCommand(app, new BinIndex(temp.Block, [], []), temp.State.Folder, ReportMode.Error));

        Assert.Multiple(() => {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(temp.State.HasDefinition, Is.True);
            Assert.That(temp.State.ReadBlock().Projects, Is.EqualTo(new[] { "Sample" }));
            Assert.That(temp.State.ReadBlock().Mode, Is.EqualTo(CheckMode.Error));
        });
    }
    static BlockTree Tree(string block) => new(new BlockEntry(block, EntryForm.App, null, block), []);

    static async Task<Umpire.Messages.Contracts.Result<ExportModelResult>> Send(ExportModelCommand command) {
        using var host = new EngineTestApp(RunEngineTests.EngineModules()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<Umpire.Messages.Contracts.IBus>().Publish(command, default);
    }
}
