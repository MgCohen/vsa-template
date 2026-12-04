namespace CheckModel.Tests;

using System.Text.RegularExpressions;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Vsa.Definition;

public sealed class ArchitectureFileTests {
    [Test]
    public void The_file_has_the_full_type_name_the_parts_and_the_kernel_and_no_sources() {
        using var root = new TempRoot();

        var file = ArchitectureFile.Write(new VsaArchitecture(), root.State);

        var text = File.ReadAllText(file);
        var saved = DefinitionData.Read(text);
        Assert.Multiple(() => {
            Assert.That(file, Is.EqualTo(Path.Combine(root.State, "Architectures", "Umpire.Vsa.Definition.VsaArchitecture.architecture.json")));
            Assert.That(saved.Version, Is.EqualTo(DefinitionData.CurrentVersion));
            Assert.That(saved.NameType.FullName, Is.EqualTo("Umpire.Vsa.Definition.VsaArchitecture"));
            Assert.That(saved.Parts, Is.Not.Empty);
            Assert.That(saved.KernelName, Is.EqualTo("Umpire.Vsa.Composition.VsaKernel"));
            Assert.That(text, Does.Not.Contain("\"sources\""));
        });
    }

    [Test]
    public void Two_writes_give_the_same_bytes_with_LF_and_no_BOM() {
        using var root = new TempRoot();

        var file = ArchitectureFile.Write(new VsaArchitecture(), root.State);
        var first = File.ReadAllBytes(file);
        File.Delete(file);
        ArchitectureFile.Write(new VsaArchitecture(), root.State);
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
        var types = ArchitectureFile.Of(new VsaArchitecture()).Types;

        Assert.That(types, Is.EqualTo(types.OrderBy(t => t.Name, StringComparer.Ordinal).ThenBy(t => t.Assembly, StringComparer.Ordinal)));
    }

    [Test]
    public void An_architecture_with_no_kernel_has_no_kernel_field() {
        var text = ArchitectureFile.Of(new EveryFormArchitecture()).Write();

        Assert.That(text, Does.Not.Contain("\"kernel\""));
    }

    [TestCase("\"concept\":1", "\"concept\":99", "type index 99")]
    [TestCase("\"path\":\"Ui\"", "\"path\":\"Missing:Ui\"", "parent path Missing")]
    public void A_bad_architecture_file_gives_a_format_error(string from, string to, string text) {
        var file = SampleData.Of(Samples.Layers).Write();
        Assert.That(file, Does.Contain(from));

        var error = Assert.Throws<FormatException>(() => DefinitionData.Read(new Regex(Regex.Escape(from)).Replace(file, to, 1)));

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
