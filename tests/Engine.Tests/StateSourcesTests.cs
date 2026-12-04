using Facts.Domain.Shared;
using Facts.Infrastructure;
using Blocks.Slices.FindBlocks;
using Microsoft.Extensions.DependencyInjection;
using Model.Slices.ReadSources;
using Tests.Shared;
using Umpire.CheckModel;
using Umpire.Kernels;

namespace Engine.Tests;

public sealed class StateSourcesTests {
    static readonly string Notes = Repo.Path("tests", "Fixtures", "Notes");

    [Test]
    public void The_facts_files_give_the_source_file_of_each_type() {
        var projects = ReadSourcesHandler.Of(StateFiles.Of(Notes));

        var note = projects["Notes"].Types.Single(t => t.FullName == "Notes.Features.Notebook.Domain.Note");

        Assert.That(note.Source.File, Is.EqualTo(Path.Combine(Notes, "App", "Features", "Notebook", "Domain", "Note.cs")).IgnoreCase);
    }

    [Test]
    public void A_dll_with_a_facts_file_is_an_app_dll_of_its_block() {
        var options = ReadOptions.None with { Projects = ReadSourcesHandler.Of(StateFiles.Of(Notes)) };
        using var reader = new BinReader(AppContext.BaseDirectory, options);

        var app = reader.Index().AppDlls(Notes, []);

        Assert.That(app.Select(d => d.Name), Is.EquivalentTo(new[] { "Notes" }));
    }

    [Test]
    public void A_dll_with_no_facts_file_has_no_source_files_also_with_a_pdb() {
        using var reader = new BinReader(AppContext.BaseDirectory);

        var index = reader.Index();

        Assert.That(File.Exists(Path.Combine(AppContext.BaseDirectory, "Notes.pdb")), Is.True);
        Assert.That(index.AppDlls(Notes, []), Is.Empty);
        Assert.That(index.Entries, Is.Empty);
    }

    [Test]
    public async Task The_engine_finds_the_block_of_Notes_from_its_facts_with_no_pdb_source() {
        Module[] modules = [.. RunEngineTests.EngineModules().Where(m => m is not PdbSourcesModule)];
        using var host = new EngineTestApp(modules).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<Umpire.Messages.Contracts.IBus>();

        var found = await bus.Publish(new FindBlocksCommand(Notes, AppContext.BaseDirectory, Notes), default);

        Assert.That(found.Value.Blocks.Current.Folder, Is.EqualTo(Notes).IgnoreCase);
        Assert.That(found.Value.Bin.AppDlls(Notes, []).Select(d => d.Name), Is.EquivalentTo(new[] { "Notes" }));
    }
}
