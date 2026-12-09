using Tests.Shared;

namespace Cli.Tests;

public sealed class TempFolderTests {
    [Test]
    public void DeleteRemovesAFolderWithReadOnlyFiles() {
        var root = TempFolder.Create();
        var objects = Directory.CreateDirectory(Path.Combine(root, ".git", "objects", "ab"));
        var file = Path.Combine(objects.FullName, "cdef");
        File.WriteAllText(file, "object");
        File.SetAttributes(file, FileAttributes.ReadOnly);

        TempFolder.Delete(root);

        Assert.That(Directory.Exists(root), Is.False);
    }
}
