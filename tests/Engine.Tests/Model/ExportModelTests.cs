namespace CheckModel.Tests;

using Blocks.Domain.Shared;
using Engine.Tests;
using Facts.Domain.Shared;
using LoadApp.Domain.Shared;
using Microsoft.Extensions.DependencyInjection;
using Model.Slices.ExportModel;
using Operations.Domain.Shared;

public sealed class ExportModelTests {
    [Test]
    public async Task The_export_operation_writes_the_architecture_file_and_gives_its_name() {
        using var temp = new TempState();
        File.WriteAllText(Path.Combine(temp.Block, ".umpireconfig"), "umpire.check.mode = \"Error\"\n");
        var app = new AppInput(new EveryFormArchitecture(), Tree(temp.Block), [], new Dictionary<string, Umpire.Architecture.Source>()) {
            Projects = ["Sample"],
        };

        var result = await Send(new ExportModelCommand(app, new BinIndex(temp.Block, [], []), "", ReportMode.Error));
        var architecture = Path.Combine(
            temp.Block, "State", "Architectures", typeof(EveryFormArchitecture).FullName + ".architecture.json");

        Assert.Multiple(() => {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(File.Exists(architecture), Is.True);
            Assert.That(result.Value.Architecture, Is.EqualTo(typeof(EveryFormArchitecture).FullName));
            Assert.That(result.Value.State, Is.EqualTo(Path.Combine(temp.Block, "State")));
        });
    }
    static BlockTree Tree(string block) => new(new BlockEntry(block, EntryForm.App, null, block), []);

    static async Task<Umpire.Messages.Contracts.Result<ExportModelResult>> Send(ExportModelCommand command) {
        using var host = new EngineTestApp(RunEngineTests.EngineModules()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<Umpire.Messages.Contracts.IBus>().Publish(command, default);
    }
}
