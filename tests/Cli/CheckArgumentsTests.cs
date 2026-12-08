using Umpire.Cli.Features.Checks.Slices.Check;

namespace Cli.Tests;

public sealed class CheckArgumentsTests {
    const string Project = "/app/Shop.csproj";

    [Test]
    public void TheCheckBuildsTheAppWithTheCheckOfTheBuild() =>
        Assert.That(CheckHandler.BuildArguments(Project, new CheckRequest(null, null)), Is.EqualTo(new[] {
            "build", Project, "-nologo", "-tl:off", "-p:UmpireCheck=true", $"-p:UmpireCheckProject={Project}",
            "-warnAsError:UMP030003;UMP030004",
        }));

    [Test]
    public void TheConfigurationAndTheModeGoToTheBuild() =>
        Assert.That(CheckHandler.BuildArguments(Project, new CheckRequest("Release", "Error")),
            Is.SupersetOf(new[] { "-c", "Release", "-p:UmpireCheckMode=Error" }));
}
