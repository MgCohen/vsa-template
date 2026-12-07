namespace Engine.Tests;

using PlatformPolyfills = Umpire.Engine.Polyfills.PlatformPolyfills;

public sealed class PolyfillTests {
    [Test]
    public void The_sha256_text_is_the_text_of_the_runtime() {
        byte[] bytes = [1, 2, 254, 255];

        Assert.That(PlatformPolyfills.Sha256Hex(bytes),
            Is.EqualTo(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))));
    }

    [TestCase(new[] { "build", "a b", "-p:X=1" }, "build \"a b\" -p:X=1")]
    [TestCase(new[] { "" }, "\"\"")]
    [TestCase(new[] { "say \"hi\"" }, "\"say \\\"hi\\\"\"")]
    [TestCase(new[] { "C:\\a b\\" }, "\"C:\\a b\\\\\"")]
    public void CommandLine_quotes_each_argument_as_the_runtime_parses_it(string[] arguments, string expected) =>
        Assert.That(PlatformPolyfills.CommandLine(arguments), Is.EqualTo(expected));
}
