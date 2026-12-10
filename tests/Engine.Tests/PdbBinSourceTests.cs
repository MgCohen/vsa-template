using Facts.Domain.Shared;
using Tests.Shared;

namespace Engine.Tests;

[Parallelizable(ParallelScope.Self)]
public sealed class PdbBinSourceTests {
    static readonly string[] assemblies = ["Umpire.Config", "Umpire.Files"];

    [Test]
    public void A_second_read_of_the_same_bin_uses_the_first_read() {
        using var temp = TempScope.Create();
        CopyBin(temp.Path);
        var source = new PdbBinSource();

        var first = source.SourcesOf(temp.Path, ReadOptions.None);
        var second = source.SourcesOf(temp.Path, ReadOptions.None);

        Assert.That(first.Keys, Is.EquivalentTo(assemblies));
        Assert.That(second, Is.SameAs(first));
    }

    [Test]
    public void A_rebuilt_bin_gives_new_pdb_sources() {
        using var temp = TempScope.Create();
        CopyBin(temp.Path);
        var source = new PdbBinSource();
        var first = source.SourcesOf(temp.Path, ReadOptions.None);

        File.Delete(Path.Combine(temp.Path, "Umpire.Files.pdb"));
        var config = Path.Combine(temp.Path, "Umpire.Config.dll");
        File.SetLastWriteTimeUtc(config, File.GetLastWriteTimeUtc(config).AddMinutes(1));
        var rebuilt = source.SourcesOf(temp.Path, ReadOptions.None);

        Assert.That(rebuilt, Is.Not.SameAs(first));
        Assert.That(rebuilt.Keys, Is.EquivalentTo(new[] { "Umpire.Config" }));
    }

    static void CopyBin(string bin) {
        foreach (var name in assemblies) {
            foreach (var extension in new[] { ".dll", ".pdb" }) {
                var file = name + extension;
                File.Copy(Path.Combine(AppContext.BaseDirectory, file), Path.Combine(bin, file));
            }
        }
    }
}
