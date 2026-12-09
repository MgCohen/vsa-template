using Tests.Shared;

namespace Rules.Tests;

[Category("Package")]
[Parallelizable(ParallelScope.Self)]
public sealed class CheckAfterTestsBuildTests {
    const string Library = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
          </ItemGroup>
        </Project>
        """;

    const string TestProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
            <ProjectReference Include="../../../Shop.csproj" />
            <ProjectReference Include="../Support/Support.csproj" />
          </ItemGroup>
        </Project>
        """;

    const string Solution = """
        <Solution>
          <Project Path="Shop.csproj" />
          <Project Path="App/Tests/Support/Support.csproj" />
          <Project Path="App/Tests/One/One.Tests.csproj" />
        </Solution>
        """;

    const string SealedAppTypes = """
        namespace Shop.Definition;

        using Umpire.Architecture;
        using Umpire.Architecture.Blocks;
        using Umpire.Vsa.Definition;

        public sealed class ShopDefinition : VsaDefinition {
            protected override void Rules(RuleBook rules) =>
                rules.For<App>(Depth.Self).Are<Umpire.Architecture.Traits.Sealed>();
        }
        """;

    const string Entry = """
        namespace Shop.Host;

        using Umpire.Kernels;

        internal sealed class Program {
            static async Task<int> Main(string[] args) => await AppBuilder<ShopApp>.WithHost(new AppHost(args)).Run();
        }
        """;

    const string ShopApp = """
        namespace Shop.Host;

        using Umpire.Kernels;
        using Umpire.Vsa.Composition;

        public sealed class ShopApp : App<VsaKernel>;
        """;

    const string SkippedCheck = "UMP030202";
    const string TraitFinding = "UMP020303";
    const string TestProjectFile = "App/Tests/One/One.Tests.csproj";

    Workspace workspace = null!;
    string template = null!;
    DotnetResult first = null!;
    DotnetResult second = null!;
    DotnetResult third = null!;
    Dictionary<string, string> stateOfFirst = null!;
    Dictionary<string, string> stateOfSecond = null!;

    [OneTimeSetUp]
    public void BuildThreeTimes() {
        workspace = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "Shop"));
        File.Delete(Path.Combine(workspace.Root, "Directory.Build.props"));
        Write("Definition/ShopDefinition.cs", SealedAppTypes);
        Write("App/ShopApp.cs", ShopApp);
        Write("App/Program.cs", Entry);
        Write("App/Price.cs", Price(1));
        Write("App/Tests/Support/Support.csproj", Library);
        Write("App/Tests/Support/Scale.cs", Scale(1));
        Write(TestProjectFile, TestProject);
        Write("App/Tests/One/OneProbe.cs", Probe(1));
        Write("Shop.slnx", Solution);

        first = Build();
        stateOfFirst = State();
        second = Build();
        stateOfSecond = State();
        third = Build();
        template = Path.Combine(workspace.Root, "built");
        TempFolder.Copy(workspace.Src, template, _ => false, keepTimes: true);
    }

    [SetUp]
    public void RestoreTheBuiltState() {
        TempFolder.Delete(workspace.Src);
        TempFolder.Copy(template, workspace.Src, _ => false, keepTimes: true);
    }

    [OneTimeTearDown]
    public void Delete() => workspace?.Dispose();

    [Test]
    public void The_first_build_starts_the_engine_two_times_and_finds_nothing() {
        Assert.That(first.Succeeded, Is.True, first.Output);
        Assert.That(EngineRuns.In(first), Is.EqualTo(2), first.Output);
        Assert.That(first.Output, Does.Not.Contain(TraitFinding), first.Output);
    }

    [Test]
    public void The_second_run_writes_its_marker_in_the_intermediate_folder_of_the_test_project() =>
        Assert.That(Markers(), Has.Length.EqualTo(1), first.Output);

    [Test]
    public void A_clean_of_the_test_project_deletes_the_marker() {
        var clean = workspace.Dotnet("clean", TestProjectFile);

        Assert.That(clean.Succeeded, Is.True, clean.Output);
        Assert.That(Markers(), Is.Empty, clean.Output);
    }

    [Test]
    public void A_build_with_no_edit_starts_the_engine_one_time_and_skips_the_check() {
        Assert.That(EngineRuns.In(second), Is.EqualTo(1), second.Output);
        Assert.That(second.Output, Does.Contain(SkippedCheck), second.Output);
    }

    [Test]
    public void A_third_build_with_no_edit_starts_the_engine_one_time() =>
        Assert.That(EngineRuns.In(third), Is.EqualTo(1), third.Output);

    [Test]
    public void A_build_with_no_edit_after_the_first_build_changes_no_state_file() {
        Assert.That(stateOfFirst.Keys,
            Has.Some.Contains("One.Tests.facts.json").And.Some.Contains("Support.facts.json"));
        Assert.That(stateOfSecond, Is.EqualTo(stateOfFirst));
    }

    [Test]
    public void A_method_body_edit_in_the_app_starts_the_engine_one_time_with_a_full_check() {
        Write("App/Price.cs", Price(2));

        var build = Build();

        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(EngineRuns.In(build), Is.EqualTo(1), build.Output);
        Assert.That(build.Output, Does.Not.Contain(SkippedCheck), build.Output);
        Assert.That(Stamps(State()), Is.Not.EqualTo(Stamps(stateOfSecond)));
    }

    [Test]
    public void A_new_public_type_in_the_app_starts_the_engine_two_times_and_leaves_the_state_stable() {
        Write("App/Stock.cs", Type("Shop.Host", "public sealed class Stock;"));

        var build = Build();
        var state = State();
        var next = Build();

        Assert.That(EngineRuns.In(build), Is.EqualTo(2), build.Output);
        Assert.That(EngineRuns.In(next), Is.EqualTo(1), next.Output);
        Assert.That(State(), Is.EqualTo(state));
    }

    [Test]
    public void A_new_test_type_starts_the_engine_two_times_and_the_next_build_skips_the_check() {
        Write("App/Tests/One/SealedProbe.cs", Type("Shop.Tests.One", "public sealed class SealedProbe;"));

        var build = Build();
        var state = State();
        var next = Build();

        Assert.That(EngineRuns.In(build), Is.EqualTo(2), build.Output);
        Assert.That(state.Single(file => file.Key.Contains("One.Tests.facts.json", StringComparison.Ordinal)).Value,
            Does.Contain("SealedProbe"));
        Assert.That(EngineRuns.In(next), Is.EqualTo(1), next.Output);
        Assert.That(next.Output, Does.Contain(SkippedCheck), next.Output);
        Assert.That(State(), Is.EqualTo(state));
    }

    [Test]
    public void A_method_body_edit_in_a_test_starts_the_engine_two_times() {
        Write("App/Tests/One/OneProbe.cs", Probe(2));

        var build = Build();

        Assert.That(EngineRuns.In(build), Is.EqualTo(2), build.Output);
    }

    [Test]
    public void A_new_test_type_with_a_rule_fault_gives_its_finding_in_the_same_build_and_in_the_next_build() {
        WriteTheFault();

        var build = Build();
        var next = Build();

        Assert.That(EngineRuns.In(build), Is.EqualTo(2), build.Output);
        Assert.That(FaultLines(build), Is.Not.Empty, build.Output);
        Assert.That(FaultLines(next), Is.Not.Empty, next.Output);
    }

    [Test]
    public void A_method_body_edit_in_a_library_of_the_test_project_starts_the_engine_two_times() {
        Write("App/Tests/Support/Scale.cs", Scale(2));

        var build = Build();

        Assert.That(EngineRuns.In(build), Is.EqualTo(2), build.Output);
    }

    [Test]
    public void A_build_of_the_test_project_alone_and_then_of_the_app_alone_each_give_the_finding_of_a_test_type() {
        WriteTheFault();

        var tests = workspace.Dotnet("build", TestProjectFile);
        var app = workspace.Dotnet("build", "Shop.csproj");

        Assert.That(EngineRuns.In(tests), Is.EqualTo(2), tests.Output);
        Assert.That(FaultLines(tests), Is.Not.Empty, tests.Output);
        Assert.That(EngineRuns.In(app), Is.EqualTo(1), app.Output);
        Assert.That(FaultLines(app), Is.Not.Empty, app.Output);
    }

    static string Type(string @namespace, string declaration) => $"namespace {@namespace};\n\n{declaration}\n";

    static string Price(int value) =>
        Type("Shop.Host", $"public sealed class Price {{\n    public int Value() => {value};\n}}");

    static string Scale(int value) =>
        Type("Shop.Tests.Support", $"public sealed class Scale {{\n    public int Value() => {value};\n}}");

    static string Probe(int value) =>
        Type("Shop.Tests.One", $"public sealed class OneProbe {{\n    public int Value() => {value};\n}}");

    static IEnumerable<string> FaultLines(DotnetResult build) =>
        build.Output.Split('\n').Where(line => line.Contains(TraitFinding, StringComparison.Ordinal)
            && line.Contains("OpenProbe", StringComparison.Ordinal));

    static Dictionary<string, string> Stamps(Dictionary<string, string> state) =>
        state.Where(file => file.Key.StartsWith("Stamps", StringComparison.Ordinal))
            .ToDictionary(file => file.Key, file => file.Value);

    string[] Markers() => Directory.GetFiles(Path.Combine(workspace.Src, "artifacts", "obj", "One.Tests"),
        "umpire-check-after-tests.marker", SearchOption.AllDirectories);

    void WriteTheFault() => Write("App/Tests/One/OpenProbe.cs", Type("Shop.Tests.One", "public class OpenProbe;"));

    DotnetResult Build() => workspace.Dotnet("build", "Shop.slnx", "-m:1");

    Dictionary<string, string> State() => StateFiles.Of(workspace);

    void Write(string path, string content) {
        var file = Path.Combine(workspace.Src, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }
}
