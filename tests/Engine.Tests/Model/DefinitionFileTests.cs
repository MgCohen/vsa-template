namespace CheckModel.Tests;

using System.Text.RegularExpressions;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Config;
using Umpire.Vsa.Definition;

public sealed class DefinitionFileTests {
    [Test]
    public void The_file_has_the_full_type_name_the_parts_and_the_kernel_and_no_sources() {
        using var root = new TempRoot();

        var file = DefinitionFile.Write(new VsaDefinition(), new StateLayout(root.State));

        var text = File.ReadAllText(file);
        var saved = DefinitionJson.Read(text);
        Assert.Multiple(() => {
            Assert.That(file, Is.EqualTo(Path.Combine(root.State, "Definitions", "Umpire.Vsa.Definition.VsaDefinition.definition.json")));
            Assert.That(saved.Version, Is.EqualTo(DefinitionData.CurrentVersion));
            Assert.That(saved.NameType.FullName, Is.EqualTo("Umpire.Vsa.Definition.VsaDefinition"));
            Assert.That(saved.Parts, Is.Not.Empty);
            Assert.That(saved.KernelName, Is.EqualTo("Umpire.Vsa.Composition.VsaKernel"));
            Assert.That(text, Does.Not.Contain("\"sources\""));
        });
    }

    [Test]
    public void A_write_of_the_same_text_gives_the_file_a_new_write_time() {
        using var root = new TempRoot();
        var file = DefinitionFile.Write(new VsaDefinition(), new StateLayout(root.State));
        var old = DateTime.UtcNow.AddHours(-1);
        File.SetLastWriteTimeUtc(file, old);

        DefinitionFile.Write(new VsaDefinition(), new StateLayout(root.State));

        Assert.That(File.GetLastWriteTimeUtc(file), Is.GreaterThan(old.AddMinutes(30)));
    }

    [Test]
    public void The_paths_of_a_root_config_with_an_outside_state_folder_give_one_definition_folder() {
        using var root = new TempRoot();
        var app = Directory.CreateDirectory(Path.Combine(root.State, "..", "Work", "App")).FullName;
        File.WriteAllText(Path.Combine(app, UmpireConfig.FileName),
            "[umpire.paths]\nstate = \"../State\"\ndefinitions = \"Defs\"\nstamps = \"Marks\"\n");
        var state = StateFiles.Of(app)!;

        var file = DefinitionFile.Write(new VsaDefinition(), state.Layout);

        Assert.Multiple(() => {
            Assert.That(Path.GetDirectoryName(file), Is.EqualTo(Path.GetFullPath(Path.Combine(app, "..", "State", "Defs"))));
            Assert.That(StateFiles.Of(app)!.Definitions.Select(d => d.File), Is.EqualTo(new[] { file }));
            Assert.That(StateLayout.For(state.Folder, app).Stamps, Is.EqualTo(Path.GetFullPath(Path.Combine(app, "..", "State", "Marks"))));
        });
    }

    [Test]
    public void Two_writes_give_the_same_bytes_with_LF_and_no_BOM() {
        using var root = new TempRoot();

        var file = DefinitionFile.Write(new VsaDefinition(), new StateLayout(root.State));
        var first = File.ReadAllBytes(file);
        File.Delete(file);
        DefinitionFile.Write(new VsaDefinition(), new StateLayout(root.State));
        var second = File.ReadAllBytes(file);

        Assert.Multiple(() => {
            Assert.That(second, Is.EqualTo(first));
            Assert.That(first.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }));
            Assert.That(first, Does.Not.Contain((byte)'\r'));
            Assert.That(first[^1], Is.EqualTo((byte)'\n'));
        });
    }

    [Test]
    public void The_types_are_sorted_by_name_then_assembly() {
        var types = DefinitionFile.Of(new VsaDefinition()).Types;

        Assert.That(types, Is.EqualTo(types.OrderBy(t => t.Name, StringComparer.Ordinal).ThenBy(t => t.Assembly, StringComparer.Ordinal)));
    }

    [Test]
    public void An_architecture_with_no_kernel_has_no_kernel_field() {
        var text = DefinitionFile.Of(new EveryFormDefinition()).Write();

        Assert.That(text, Does.Not.Contain("\"kernel\""));
    }

    [TestCase("\"concept\": 1", "\"concept\": 99", "type index 99")]
    [TestCase("\"id\": \"Ui\"", "\"id\": \"Missing:Ui\"", "parent id Missing")]
    public void A_bad_architecture_file_gives_a_format_error(string from, string to, string text) {
        var file = SampleData.Of(Samples.Layers).Write();
        Assert.That(file, Does.Contain(from));

        var error = Assert.Throws<FormatException>(() => DefinitionJson.Read(new Regex(Regex.Escape(from)).Replace(file, to, 1)));

        Assert.That(error!.Message, Does.Contain(text));
    }

    sealed class TempRoot : IDisposable {
        readonly string folder = Directory.CreateTempSubdirectory("arch").FullName;

        public TempRoot() {
            File.WriteAllText(Path.Combine(folder, ".umpireconfig"), "");
            State = Path.Combine(folder, "State");
        }

        public string State { get; }

        public void Dispose() => Directory.Delete(folder, recursive: true);
    }
}
