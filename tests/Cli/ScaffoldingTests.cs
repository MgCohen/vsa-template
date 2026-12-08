using System.Diagnostics;
using Tests.Shared;
using Umpire.Cli.Features.Scaffold.Domain;
using Umpire.Cli.Features.Scaffold.Slices.NewApp;
using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Files;
using Umpire.Utility;

namespace Cli.Tests;

public sealed class ScaffoldingTests {
    const string Version = "9.9.9";
    const string GitHubFeed = "https://nuget.pkg.github.com/MgCohen/index.json";

    [TestCase("Billing")]
    [TestCase("OrderHistory2")]
    public void ValidNamesPass(string name) => Assert.That(Names.Check(name, "module"), Is.EqualTo(name));

    [Test]
    public void ModuleNamesThatAreNotPascalCaseIdentifiersFail() {
        Assert.Multiple(() => {
            foreach (var name in new[] { "billing", "Order-History", "2Orders", "" }) {
                Assert.That(() => Names.Check(name, "module"),
                    Throws.TypeOf<UmpireException>().With.Message.Contain($"'{name}' is not valid. Use a PascalCase"),
                    $"The name '{name}'.");
            }
        });
    }

    [Test]
    public void ModuleNamesThatStartWithUmpireFail() =>
        Assert.That(() => Names.Check("UmpireThings", "module"),
            Throws.TypeOf<UmpireException>().With.Message.Contain("'UmpireThings' is reserved"));

    [Test]
    public void ModuleNamesThatBreakTheBuildFail() {
        var reserved = new[] {
            "App", "Features", "Home", "Pages", "Views", "System", "Microsoft", "Plugins", "Pack", "Packs",
        };

        Assert.Multiple(() => {
            foreach (var name in reserved) {
                Assert.That(() => Names.Check(name, "module"),
                    Throws.TypeOf<UmpireException>().With.Message.Contain($"'{name}' is reserved"),
                    $"The name '{name}'.");
            }
        });
    }

    [Test]
    public void ModuleNamesThatContainATemplateNameFail() {
        var names = new NameWithSample[] {
            new("MySampleModule", Templates.Module),
            new("SampleActionLog", Templates.Request),
            new("SampleApp", Templates.App),
            new("SampleChangeLog", Templates.Command),
            new("SamplePluginBase", Templates.Plugin),
            new("SamplePackX", Templates.Pack),
        };

        Assert.Multiple(() => {
            foreach (var name in names) {
                Assert.That(() => Names.Check(name.Name, "module"),
                    Throws.TypeOf<UmpireException>().With.Message.Contain($"contains the template name {name.Sample}."),
                    $"The name '{name.Name}'.");
            }
        });
    }

    [Test]
    public void SourceModePropertyThatStaysIsAToolError() =>
        Assert.That(() => Templates.ToPackageMode("<Project>\n  <PropertyGroup><X>$(UmpireOther)</X></PropertyGroup>\n</Project>\n", Version, "X.csproj"),
            Throws.TypeOf<UmpireException>().With.Message.Contain("X.csproj"));

    [Test]
    public void RequestNamesCannotEndWithRequest() =>
        Assert.That(() => Names.Check("CreateInvoiceRequest", "request", AddKind.Request.Suffixes), Throws.TypeOf<UmpireException>().With.Message.Contain("CreateInvoice"));

    [Test]
    public void CommandNamesCannotEndWithASuffix() {
        Assert.Multiple(() => {
            foreach (var name in new[] { "ChangeLimitCommand", "ChangeLimitResult", "ChangeLimitHandler" }) {
                Assert.That(() => Names.Check(name, "command", AddKind.Command.Suffixes),
                    Throws.TypeOf<UmpireException>().With.Message.Contain("ChangeLimit"),
                    $"The name '{name}'.");
            }
        });
    }

    [TestCase("Billing", "billing")]
    [TestCase("CreateInvoice", "create-invoice")]
    [TestCase("HTTPServer", "http-server")]
    [TestCase("Get2Items", "get2-items")]
    [TestCase("SampleModule", "sample-module")]
    public void KebabFormIsForRoutes(string name, string kebab) => Assert.That(KebabCase.Of(name), Is.EqualTo(kebab));

    [Test]
    public void EachTemplateFileHasOneCommand() {
        const TemplateGroup App = TemplateGroup.App, Module = TemplateGroup.Module, Request = TemplateGroup.Request, Command = TemplateGroup.Command,
            Plugin = TemplateGroup.Plugin, Pack = TemplateGroup.Pack, Setup = TemplateGroup.Setup;
        (string, TemplateGroup)[] expected = [
            (".gitignore.template", Setup),
            (".umpireconfig", Setup),
            ("AGENTS.md.template", App),
            ("App/Features/.gitkeep", App),
            ("App/Features/SampleModule/Domain/Shared/SampleModuleKey.cs", Module),
            ("App/Features/SampleModule/Presenters/SampleModulePresenter.cs", Module),
            ("App/Features/SampleModule/SampleModuleModule.cs", Module),
            ("App/Features/SampleModule/Slices/GetStatus/GetStatusHandler.cs", Module),
            ("App/Features/SampleModule/Slices/GetStatus/GetStatusRequest.cs", Module),
            ("App/Features/SampleModule/Slices/GetStatus/GetStatusResponse.cs", Module),
            ("App/Features/SampleModule/Slices/SampleAction/SampleActionHandler.cs", Request),
            ("App/Features/SampleModule/Slices/SampleAction/SampleActionRequest.cs", Request),
            ("App/Features/SampleModule/Slices/SampleAction/SampleActionResponse.cs", Request),
            ("App/Features/SampleModule/Slices/SampleChange/SampleChangeCommand.cs", Command),
            ("App/Features/SampleModule/Slices/SampleChange/SampleChangeHandler.cs", Command),
            ("App/Features/SampleModule/Slices/SampleChange/SampleChangeResult.cs", Command),
            ("App/Packs/SamplePack/Definition/SamplePack.Definition.csproj", Pack),
            ("App/Packs/SamplePack/Definition/SamplePackDefinition.cs", Pack),
            ("App/Packs/SamplePack/Kernel/SamplePack.Kernel.csproj", Pack),
            ("App/Packs/SamplePack/Kernel/SamplePackKernel.cs", Pack),
            ("App/Plugins/.gitkeep", App),
            ("App/Plugins/SamplePlugin/Contracts/Commands/SamplePluginStep.cs", Plugin),
            ("App/Plugins/SamplePlugin/SamplePluginPlugin.cs", Plugin),
            ("App/Program.cs", App),
            ("App/SampleAppApp.cs", App),
            ("App/Tests/App.Tests.csproj", App),
            ("App/Tests/SampleAppArchitectureTests.cs", App),
            ("App/Tests/SampleModuleStatusTests.cs", Module),
            ("Directory.Build.props.template", Setup),
            ("Properties/launchSettings.json", App),
            ("SampleApp.csproj", App),
            ("SampleApp.slnx.template", App),
            ("Views/App.razor", App),
            ("Views/Pages/Home.razor", App),
            ("Views/Pages/SampleModulePage.razor", Module),
            ("Views/Routes.razor", App),
            ("Views/_Imports.razor", App),
            ("appsettings.json", App),
            ("nuget.config.template", Setup),
        ];

        Assert.That(Templates.All().Select(path => (path, Templates.GroupOf(path))), Is.EqualTo(expected));
    }

    [Test]
    public void EachTrackedTemplateFileIsInTheTool() {
        var git = Process.Start(new ProcessStartInfo("git", "ls-files") {
            WorkingDirectory = Repo.Path("src", "tooling", "Templates"),
            RedirectStandardOutput = true,
        })!;
        var tracked = git.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        git.WaitForExit();

        Assert.That(Templates.All(), Is.EqualTo(tracked.Where(f => f is not "Directory.Build.props").Order(StringComparer.Ordinal)));
    }

    [Test]
    public void NewAppHasTheAppFilesOnly() {
        var files = Templates.Files(TemplateGroup.App, new Dictionary<string, string> { [Templates.App] = "Hello" }, Version);
        var paths = files.Select(f => f.Path).ToList();

        Assert.That(paths, Does.Contain("AGENTS.md"));
        Assert.That(paths, Does.Contain("App/Program.cs"));
        Assert.That(paths, Does.Contain("Views/Pages/Home.razor"));
        Assert.That(paths, Has.None.Contains("Sample"));
        Assert.That(files.Select(f => f.Content), Has.None.Contains("Sample"));
        Assert.That(files.Single(f => f.Path == "App/Program.cs").Content, Does.Contain("return await AppBuilder<HelloApp>.WithHost(new WebHost(args)).Run();"));
        Assert.That(files.Single(f => f.Path == "App/HelloApp.cs").Content, Does.Contain("public class HelloApp : App<VsaKernel>;"));
        Assert.That(files.Single(f => f.Path == "App/HelloApp.cs").Content, Does.Contain("namespace Hello.Host;"));
        Assert.That(files.Single(f => f.Path == "App/Program.cs").Content, Does.Contain("using Hello.Host;"));
    }

    [Test]
    public void NewAppIgnoresTheBuildAndLocalFolders() {
        var gitIgnore = NewApp("Hello").Single(f => f.Path == ".gitignore").Content;

        Assert.That(gitIgnore.Split('\n', StringSplitOptions.TrimEntries), Is.SupersetOf(new[] { "artifacts/", "bin/", "obj/", "TestResults/", "*.user", ".vs/" }));
    }

    [Test]
    public void NewAppHasAnUmpireconfigFileAndTheArtifactsOutput() {
        var files = NewApp("Hello");
        var paths = files.Select(f => f.Path).ToList();

        Assert.That(paths, Does.Contain(".umpireconfig"));
        Assert.That(paths, Has.None.EqualTo("dotnet-tools.json").And.None.EqualTo("global.json"));
        Assert.That(files.Single(f => f.Path == "Directory.Build.props").Content,
            Does.Contain("<UseArtifactsOutput>true</UseArtifactsOutput>").And.Contain("<ArtifactsPath>$(MSBuildThisFileDirectory)artifacts</ArtifactsPath>"));
    }

    [Test]
    public void NewAppHasOneWebRootProjectAndTheToolVersionOfEachUmpirePackage() {
        var files = NewApp("Hello");
        var templates = Templates.Files(
            TemplateGroup.App, new Dictionary<string, string> { [Templates.App] = "Hello" }, Version);
        var root = templates.Single(f => f.Path == "Hello.csproj").Content;
        var projects = templates.Where(f => f.Path.EndsWith(".csproj"))
            .Select(f => f.Path).Order(StringComparer.Ordinal);

        Assert.Multiple(() => {
            Assert.That(projects, Is.EqualTo(["App/Tests/App.Tests.csproj", "Hello.csproj"]));
            Assert.That(root, Does.StartWith("<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n")
                .And.Contain("<TargetFramework>net10.0</TargetFramework>")
                .And.Contain($"Version=\"{Version}\"")
                .And.Not.Contain("Umpire.Sdk"));
            Assert.That(templates.Select(f => f.Content), Has.None.Contains("$(Umpire"));
            Assert.That(files.Single(f => f.Path == "Hello.csproj").Content,
                Does.StartWith("<Project Sdk=\"Microsoft.NET.Sdk.Web\">")
                    .And.Contain($"<PackageReference Include=\"Umpire.Web\" Version=\"{Version}\" />"));
            Assert.That(files.Single(f => f.Path == "App/Tests/App.Tests.csproj").Content,
                Does.StartWith("<Project Sdk=\"Microsoft.NET.Sdk\">")
                    .And.Contain($"<PackageReference Include=\"Umpire.Testing\" Version=\"{Version}\" />"));
            Assert.That(files.Single(f => f.Path == "Hello.slnx").Content,
                Does.Contain("<Project Path=\"Hello.csproj\" />"));
            Assert.That(files.Select(f => f.Content), Has.None.Contains(Templates.VersionToken));
        });
    }

    [Test]
    public void ANewAppGetsTheRuleEngineInTheRootProjectAndNUnitInTheTestProject() {
        var files = NewApp("Hello");

        Assert.That(files.Single(f => f.Path == "Hello.csproj").Content,
            Does.Contain($"<PackageReference Include=\"Umpire.Engine\" Version=\"{Version}\" PrivateAssets=\"all\" />"));
        Assert.That(files.Single(f => f.Path == "App/Tests/App.Tests.csproj").Content,
            Does.Contain($"<PackageReference Include=\"NUnit\" Version=\"{ToolVersion.NUnit}\" />")
                .And.Contain($"<PackageReference Include=\"NUnit3TestAdapter\" Version=\"{ToolVersion.NUnitAdapter}\" />")
                .And.Contain("<EnableNUnitRunner>true</EnableNUnitRunner>"));
    }

    [Test]
    public void NewAppGetsTheVsaPackagesFromGitHubByDefault() {
        var config = NewApp("Hello").Single(f => f.Path == NugetConfig.FileName).Content;

        Assert.That(config, Does.Contain($"<add key=\"umpire\" value=\"{GitHubFeed}\" />"));
        Assert.That(config, Does.Contain("<add key=\"ClearTextPassword\" value=\"%GITHUB_TOKEN%\" />"));
    }

    [Test]
    public void EachSourceReplacesTheGitHubFeed() {
        var config = NewApp("Hello", "feed", "other").Single(f => f.Path == NugetConfig.FileName).Content;

        Assert.That(config, Does.StartWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<configuration>"));
        Assert.That(config, Does.Contain($"<add key=\"umpire\" value=\"{Path.GetFullPath("feed")}\" />"));
        Assert.That(config, Does.Contain($"<add key=\"umpire2\" value=\"{Path.GetFullPath("other")}\" />"));
        Assert.That(config, Does.Contain("<add key=\"nuget.org\" value=\"https://api.nuget.org/v3/index.json\" />"));
        Assert.That(config, Does.Not.Contain(GitHubFeed));
        Assert.That(config, Does.Not.Contain("packageSourceCredentials"));
    }

    [Test]
    public void TheTestTemplateUsesThePackageVersionsOfTheRepository() {
        var versions = System.Xml.Linq.XDocument.Load(Repo.Path("Directory.Packages.props")).Descendants("PackageVersion")
            .Where(e => e.Parent!.Attribute("Condition") is null)
            .ToDictionary(e => (string)e.Attribute("Include")!, e => (string)e.Attribute("Version")!);
        var project = System.Xml.Linq.XDocument.Load(Repo.Path("src", "tooling", "Templates", "App", "Tests", "App.Tests.csproj"));

        var nunit = project.Descendants("PackageReference").Where(reference => ((string)reference.Attribute("Include")!).StartsWith("NUnit", StringComparison.Ordinal)).ToList();

        Assert.That(nunit, Has.Count.EqualTo(2));
        Assert.That(ToolVersion.NUnit, Is.EqualTo(versions["NUnit"]));
        Assert.That(ToolVersion.NUnitAdapter, Is.EqualTo(versions["NUnit3TestAdapter"]));
        Assert.That(nunit.Select(reference => (string?)reference.Attribute("Version")),
            Is.EqualTo(new[] { "$(UmpireNUnitVersion)", "$(UmpireNUnitAdapterVersion)" }));
    }

    [Test]
    public void NewModuleHasAUnitTest() {
        var files = Templates.Files(TemplateGroup.Module, new Dictionary<string, string> { [Templates.Module] = "Billing", [Templates.App] = "Shop" }, Version);
        var test = files.Single(f => f.Path == "App/Tests/BillingStatusTests.cs").Content;

        Assert.That(test, Does.Contain("using Shop.Features.Billing.Slices.GetStatus;"));
        Assert.That(test, Does.Contain("new GetStatusResponse(\"Billing\", \"Ready\")"));
    }

    [Test]
    public void WithCentralVersionsEachPackageGetsVersionOverride() {
        var files = Templates.WithCentralVersions(
            Templates.Files(TemplateGroup.App, new Dictionary<string, string> { [Templates.App] = "Hello" }, Version), central: true);

        var root = files.Single(f => f.Path == "Hello.csproj").Content;
        Assert.That(root, Does.Contain($"<PackageReference Include=\"Umpire.Web\" VersionOverride=\"{Version}\" />").And.Not.Contain(" Version="));
    }

    [Test]
    public void NewModuleHasNoProjectAndAPage() {
        var files = Templates.Files(TemplateGroup.Module, new Dictionary<string, string> { [Templates.Module] = "OrderHistory", [Templates.App] = "Shop" }, Version);

        Assert.That(files.Select(f => f.Path), Has.None.EndsWith(".csproj"));
        Assert.That(files.Single(f => f.Path == "App/Features/OrderHistory/OrderHistoryModule.cs").Content, Does.Contain("namespace Shop.Features.OrderHistory;"));
        Assert.That(files.Single(f => f.Path == "Views/Pages/OrderHistoryPage.razor").Content, Does.Contain("@page \"/order-history\""));
        Assert.That(files.Single(f => f.Path == "App/Features/OrderHistory/Domain/Shared/OrderHistoryKey.cs").Content, Does.Contain("namespace Shop.Features.OrderHistory.Domain.Shared;"));
        Assert.That(files.Select(f => f.Path + f.Content), Has.None.Contains("Sample"));
    }

    [Test]
    public void NewRequestHasRequestResponseAndHandler() {
        var names = new Dictionary<string, string> { [Templates.Request] = "CreateInvoice", [Templates.Module] = "Billing", [Templates.App] = "Shop" };
        var files = Templates.Files(TemplateGroup.Request, names, Version);

        Assert.That(
            files.Select(f => f.Path).Order(StringComparer.Ordinal),
            Is.EqualTo(["App/Features/Billing/Slices/CreateInvoice/CreateInvoiceHandler.cs",
                        "App/Features/Billing/Slices/CreateInvoice/CreateInvoiceRequest.cs",
                        "App/Features/Billing/Slices/CreateInvoice/CreateInvoiceResponse.cs"]));
        Assert.That(string.Concat(files.Select(f => f.Content)), Does.Not.Contain("Route"));
        Assert.That(files.Select(f => f.Content), Has.All.Contain("namespace Shop.Features.Billing.Slices.CreateInvoice;"));
        Assert.That(files.Select(f => f.Content), Has.None.Contains("Sample"));
    }

    [Test]
    public void NewCommandHasCommandResultAndHandler() {
        var names = new Dictionary<string, string> { [Templates.Command] = "ChangeLimit", [Templates.Module] = "Billing", [Templates.App] = "Shop" };
        var files = Templates.Files(TemplateGroup.Command, names, Version);

        Assert.That(
            files.Select(f => f.Path).Order(StringComparer.Ordinal),
            Is.EqualTo(["App/Features/Billing/Slices/ChangeLimit/ChangeLimitCommand.cs",
                        "App/Features/Billing/Slices/ChangeLimit/ChangeLimitHandler.cs",
                        "App/Features/Billing/Slices/ChangeLimit/ChangeLimitResult.cs"]));
        Assert.That(files.Single(f => f.Path.EndsWith("ChangeLimitCommand.cs")).Content, Does.Contain("ChangeLimitCommand : ICommand<ChangeLimitResult>"));
        Assert.That(files.Select(f => f.Content), Has.All.Contain("namespace Shop.Features.Billing.Slices.ChangeLimit;"));
        Assert.That(files.Select(f => f.Content), Has.None.Contains("Sample"));
    }

    [Test]
    public void WriterDoesNotWriteOverAFile() {
        var root = TempFolder.Create();
        try {
            File.WriteAllText(Path.Combine(root, "b.txt"), "mine");

            Assert.That(() => NewFiles.Write(root, [new TextFile("a.txt", "new"), new TextFile("b.txt", "new")]),
                Throws.TypeOf<UmpireException>().With.Message.Contain("b.txt"));

            Assert.That(File.ReadAllText(Path.Combine(root, "b.txt")), Is.EqualTo("mine"));
            Assert.That(File.Exists(Path.Combine(root, "a.txt")), Is.False);
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void EachAddKindHasOneAddCommand() {
        var adds = Tool.Commands.Forms.Where(c => c.Group == "add").ToList();

        Assert.That(adds.Select(c => c.Name), Is.EqualTo(AddKind.All.Select(kind => kind.Noun)));
        Assert.That(adds.Select(c => c.Usage), Is.EqualTo(new[] {
            "umpire add module <Name>",
            "umpire add plugin <Name>",
            "umpire add pack <Name>",
            "umpire add request <Name> -m <Module>",
            "umpire add command <Name> -m <Module>",
        }));
    }

    static IReadOnlyList<TextFile> NewApp(string name, params string[] sources) => NewAppHandler.Files(name, sources, Version);

    sealed record NameWithSample(string Name, string Sample);
}
