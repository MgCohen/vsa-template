namespace Engine.Tests;

using Umpire.IO;

[Parallelizable(ParallelScope.Self)]
public sealed class ProcessArgumentsTests {
    [TestCase(new[] { "build", "a b", "-p:X=1" }, "build \"a b\" -p:X=1")]
    [TestCase(new[] { "" }, "\"\"")]
    [TestCase(new[] { "say \"hi\"" }, "\"say \\\"hi\\\"\"")]
    [TestCase(new[] { "C:\\a b\\" }, "\"C:\\a b\\\\\"")]
    public void CommandLine_quotes_each_argument_as_the_runtime_parses_it(string[] arguments, string expected) =>
        Assert.That(ProcessArguments.CommandLine(arguments), Is.EqualTo(expected));
}
