namespace Engine.Tests;

using Umpire.IO;

[Parallelizable(ParallelScope.Self)]
public sealed class PolyfillTests {
    [Test]
    public void The_sha256_text_is_the_text_of_the_runtime() {
        byte[] bytes = [1, 2, 254, 255];

        Assert.That(FileHash.OfBytes(bytes),
            Is.EqualTo(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))));
    }
}
