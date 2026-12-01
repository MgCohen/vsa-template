namespace CheckModel.Tests;

using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Vsa.Definition;

public sealed class ArchitectureFileTests {
    [Test]
    public void The_file_has_the_full_type_name_and_the_definition_with_the_sources_and_the_kernel() {
        using var root = new TempRoot();
        var source = root.Write("Definition/Shop.cs", "namespace Shop;\n");

        var file = ArchitectureFile.Write(new VsaArchitecture(), [source], root.State);

        var saved = Definition.Read(File.ReadAllText(file));
        Assert.Multiple(() => {
            Assert.That(file, Is.EqualTo(Path.Combine(root.State, "Architectures", "Umpire.Vsa.Definition.VsaArchitecture.architecture.json")));
            Assert.That(saved.Name, Is.EqualTo("Umpire.Vsa.Definition.VsaArchitecture"));
            Assert.That(saved.Parts, Is.Not.Empty);
            Assert.That(saved.Kernel, Is.EqualTo("Umpire.Vsa.Composition.VsaKernel"));
            Assert.That(saved.Sources!.Select(s => s.Path), Is.EqualTo(new[] { "Definition/Shop.cs" }));
            Assert.That(saved.Sources![0].Hash, Is.EqualTo(Facts.Infrastructure.DiskFiles.Hash(source)));
        });
    }

    [Test]
    public void The_source_paths_start_at_the_folder_of_the_root_config_also_when_the_state_folder_is_above_it() {
        using var root = new TempRoot("Settings", "../State");
        var source = root.Write("Assets/Definition/Game.cs", "namespace Game;\n");

        var saved = ArchitectureFile.Of(new VsaArchitecture(), [source], root.State);

        Assert.That(saved.Sources!.Select(s => s.Path), Is.EqualTo(new[] { "../Assets/Definition/Game.cs" }));
    }

    [Test]
    public void An_architecture_with_no_kernel_has_no_kernel_field() {
        using var root = new TempRoot();

        var text = ArchitectureFile.Of(new EveryFormArchitecture(), [], root.State).Write();

        Assert.That(text, Does.Not.Contain("\"kernel\""));
    }

    sealed class TempRoot : IDisposable {
        readonly string folder = Directory.CreateTempSubdirectory("arch").FullName;

        public TempRoot(string configFolder = "", string statePath = "") {
            var config = Path.Combine(folder, configFolder);
            Directory.CreateDirectory(config);
            File.WriteAllText(Path.Combine(config, ".umpireconfig"),
                statePath.Length == 0 ? "" : $"umpire.paths.state = \"{statePath}\"\n");
            State = Path.GetFullPath(Path.Combine(config, statePath.Length == 0 ? "State" : statePath));
        }

        public string State { get; }

        public string Write(string path, string text) {
            var file = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
            return file;
        }

        public void Dispose() => Directory.Delete(folder, recursive: true);
    }
}
