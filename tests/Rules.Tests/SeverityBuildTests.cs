using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class SeverityBuildTests : ShopBuildTests {
    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_finding_is_a_warning_by_default_also_with_TreatWarningsAsErrors() {
        Write("Definition/ShopDefinition.cs", Failing);

        Passes(BuildWithNoRestore(), "warning UMP020303");
        Passes(BuildWithNoRestore("-p:TreatWarningsAsErrors=true"), "warning UMP020303");
        Passes(BuildWithNoRestore("-p:MSBuildTreatWarningsAsErrors=true"), "warning UMP020303");
        Passes(BuildWithNoRestore("-warnaserror"), "warning UMP020303");
        Fails(BuildWithNoRestore("-p:MSBuildWarningsAsErrors=UMP020303"), "error UMP020303");
        Fails(BuildWithNoRestore("-p:UmpireCheckMode=Error"), "error UMP020303");
        Fails(BuildWithNoRestore("-p:UmpireCheckMode=Error", "-p:TreatWarningsAsErrors=true"), "error UMP020303");

        Write(".umpireconfig", "umpire.check.mode = \"Error\"\n");

        Fails(BuildWithNoRestore(), "error UMP020303");
        Fails(BuildWithNoRestore("-warnaserror"), "error UMP020303");
        Passes(BuildWithNoRestore("-p:UmpireCheckMode=Warn"), "warning UMP020303");
        Fails(BuildWithNoRestore("-p:UmpireCheckMode=Error"), "error UMP020303");

        Write(".umpireconfig", "umpire.check.mode = \"Warn\"\n");

        Passes(BuildWithNoRestore(), "warning UMP020303");
        Fails(BuildWithNoRestore("-p:UmpireCheckMode=Error"), "error UMP020303");
    }

    [Test]
    public void An_analyzer_finding_is_a_warning_by_default_also_with_TreatWarningsAsErrors() {
        const string request = """
            namespace Shop.Features.Orders.Slices.Peek;

            using Umpire.Vsa.Contracts.Requests;

            public sealed class PeekRequest : IRequest<PeekResponse> {
                public static string Route => "x";
            }

            public sealed record PeekResponse : IResponse;
            """;
        Write("App/Features/Orders/Slices/Peek/PeekRequest.cs", request);

        Passes(BuildWithNoRestore("-p:UmpireCheck=false", "--no-incremental"), "warning UMP010201");
        Passes(BuildWithNoRestore("-p:UmpireCheck=false", "--no-incremental", "-p:TreatWarningsAsErrors=true"), "warning UMP010201");
        Passes(BuildWithNoRestore("-p:UmpireCheck=false", "--no-incremental", "-warnaserror"), "warning UMP010201");
        Fails(BuildWithNoRestore("-p:UmpireCheck=false", "--no-incremental", "-p:TreatWarningsAsErrors=true", "-p:WarningsAsErrors=UMP010201"), "error UMP010201");

        Write(".editorconfig", "root = true\n[*.cs]\ndotnet_diagnostic.UMP010201.severity = error\n");

        Fails(BuildWithNoRestore("-p:UmpireCheck=false", "--no-incremental"), "error UMP010201");

        File.Delete(Path.Combine(Workspace.Src, ".editorconfig"));
        Write(".umpireconfig", "umpire.UMP010201.severity = \"error\"\n");

        Fails(BuildWithNoRestore("-p:UmpireCheck=false", "--no-incremental", "-p:TreatWarningsAsErrors=true"), "error UMP010201");
    }

    [Test]
    public void A_missing_or_broken_engine_is_a_warning_and_an_error_in_Error_mode() {
        var missing = $"-p:UmpireEngineFile={Path.Combine(Workspace.Root, "none.dll")}";
        var broken = $"-p:UmpireEngineFile={Path.Combine(Workspace.Src, "Shop.csproj")}";

        Passes(BuildWithNoRestore(missing, "-p:TreatWarningsAsErrors=true"), "warning UMP030003");
        Passes(BuildWithNoRestore(broken, "-p:TreatWarningsAsErrors=true"), "warning UMP030004");
        Passes(BuildWithNoRestore("-p:UmpireCheckMode=Loud"), "warning UMP030004");
        Fails(BuildWithNoRestore(missing, "-p:UmpireCheckMode=Error"), "error UMP030003");

        foreach (var config in new[] { "umpire.check.mode = \"Error\"", "[umpire.check]\nmode = 'error'", "[umpire]\ncheck.mode = \"Error\"",
            "[ umpire.check ]\nignored_folders = [\"Draft\"]\n\tmode = \"Error\"" }) {
            Write(".umpireconfig", config + "\n");
            Fails(BuildWithNoRestore(broken), "error UMP030004");
        }
        Write(".umpireconfig", "# umpire.check.mode = \"Error\"\numpire.check.mode = \"Warn\"\n");
        Passes(BuildWithNoRestore(broken), "warning UMP030004");
    }
}
