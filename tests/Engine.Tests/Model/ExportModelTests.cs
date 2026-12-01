namespace CheckModel.Tests;

using Blocks.Domain.Shared;
using Engine.Tests;
using Facts.Domain.Shared;
using LoadApp.Domain.Shared;
using Microsoft.Extensions.DependencyInjection;
using Model.Infrastructure;
using Model.Slices.ExportModel;
using Operations.Domain.Shared;
using Umpire.CheckModel;

public sealed class ExportModelTests {
    [Test]
    public async Task The_export_operation_writes_the_architecture_file_and_keeps_the_block_settings_in_memory() {
        using var temp = new TempState();
        File.WriteAllText(Path.Combine(temp.Block, ".umpireconfig"), "umpire.check.mode = \"Error\"\n");
        var app = new AppInput(new EveryFormArchitecture(), Tree(temp.Block), [], new Dictionary<string, Umpire.Architecture.Source>()) {
            Projects = ["Sample"],
        };

        var (result, exported) = await Send(
            new ExportModelCommand(app, new BinIndex(temp.Block, [], []), temp.State.Folder, ReportMode.Error));
        var architecture = Path.Combine(
            temp.Block, "State", "Architectures", typeof(EveryFormArchitecture).FullName + ".architecture.json");

        Assert.Multiple(() => {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(temp.State.HasDefinition, Is.False);
            Assert.That(File.Exists(architecture), Is.True);
            Assert.That(exported!.Settings.Projects, Is.EqualTo(new[] { "Sample" }));
            Assert.That(exported.Settings.Mode, Is.EqualTo(CheckMode.Error));
        });
    }
    static BlockTree Tree(string block) => new(new BlockEntry(block, EntryForm.App, null, block), []);

    static async Task<Sent> Send(ExportModelCommand command) {
        using var host = new EngineTestApp(RunEngineTests.EngineModules()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<Umpire.Messages.Contracts.IBus>().Publish(command, default);
        return new Sent(result, scope.ServiceProvider.GetRequiredService<ExportedModels>().Of(command.State));
    }

    sealed record Sent(Umpire.Messages.Contracts.Result<ExportModelResult> Result, ExportedModel? Exported);
}
