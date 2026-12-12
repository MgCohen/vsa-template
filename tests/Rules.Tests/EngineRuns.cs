using System.Text.RegularExpressions;
using Tests.Shared;

namespace Rules.Tests;

static partial class EngineRuns {
    public static int In(DotnetResult build) => Summary().Count(build.Output);

    [GeneratedRegex(@"umpire-engine: \d+ errors,")]
    private static partial Regex Summary();
}
