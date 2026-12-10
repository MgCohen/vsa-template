using Tests.Shared;
using Engine.Tests.Json.Sarif;
using Jobs.Infrastructure;
using Operations.Domain.Shared;
using Umpire.Architecture;

namespace Engine.Tests.Json;

[Parallelizable(ParallelScope.Self)]
public sealed class FindingsFileTests {
    string root = "";

    [SetUp]
    public void Start() {
        root = TempFolder.Create();
    }

    [TearDown]
    public void Stop() => TempFolder.Delete(root);

    string File => Path.Combine(root, FindingsFile.Name);

    IReadOnlyList<Finding> Findings => [
        new Finding("UMP020303", FindingSeverity.Warning, "Screen is in Ui (Ui), but it is not static.",
            Path.Combine(root, "Ui", "Screen.cs"), 3, 14, Subject: new TypeRef("Sample.Screen", "Sample")) {
            Kind = FindingKind.Rule,
            Rule = "Ui types are static",
            Part = "App:Ui",
            Instance = "Ui",
            Block = root,
            Lowered = new Lowered(FindingSeverity.Error, LoweredReason.Mode),
            Data = new Dictionary<string, string> { ["trait"] = "static" },
        },
        new Finding("UMP010101", FindingSeverity.Warning, "A line is long.", Path.Combine(root, "A.cs"), 1, 121, Length: 7),
        new Finding("CS0103", FindingSeverity.Error, "The name does not exist.", Path.Combine(Path.GetTempPath(), "Other.cs"), 2, 1),
        new Finding("UMP030805", FindingSeverity.Info, "The check is not complete.") { Kind = FindingKind.Data },
        new Finding("UMP020303", FindingSeverity.Error, "A type in a used block.", Path.Combine(root, "My App #1", "A b.cs"), 4) {
            Kind = FindingKind.Rule,
            Block = Path.Combine(Path.GetTempPath(), "umpire-used-block"),
        },
    ];

    [Test]
    public void The_file_gives_back_the_same_findings() {
        FindingsFile.Write(File, root, Findings);

        Assert.That(FindingsFile.Read(File), Is.EqualTo(Findings));
    }

    [Test]
    public void A_SARIF_file_of_another_tool_gives_no_findings() {
        System.IO.File.WriteAllText(File, """
            {
              "version": "2.1.0",
              "runs": [{
                "tool": { "driver": { "name": "Other", "rules": [] } },
                "originalUriBaseIds": {},
                "results": [{ "ruleId": "X1", "level": "error", "message": { "text": "m" }, "properties": {} }]
              }]
            }
            """);

        Assert.That(FindingsFile.Read(File), Is.Null);
    }

    [Test]
    public void Two_writes_of_the_same_findings_give_the_same_bytes() {
        FindingsFile.Write(File, root, Findings);
        var first = System.IO.File.ReadAllBytes(File);

        FindingsFile.Write(File, root, Findings);

        Assert.That(System.IO.File.ReadAllBytes(File), Is.EqualTo(first));
        Assert.That(System.Text.Encoding.UTF8.GetString(first), Does.Not.Contain("\r"));
    }

    [Test]
    public void The_file_is_valid_SARIF_2_1_0() {
        FindingsFile.Write(File, root, Findings);

        Assert.That(SarifSchema.Problems(System.IO.File.ReadAllText(File)), Is.Empty);
    }

    [Test]
    public void The_schema_check_finds_a_bad_level_and_an_unknown_property() {
        FindingsFile.Write(File, root, Findings);
        var text = System.IO.File.ReadAllText(File).Replace("\"level\": \"note\"", "\"level\": \"info\"")
            .Replace("\"version\": \"2.1.0\",", "\"version\": \"2.1.0\", \"extra\": 1,");

        Assert.That(SarifSchema.Problems(text), Has.Count.EqualTo(3), string.Join(" | ", SarifSchema.Problems(text)));
    }

    [Test]
    public void A_file_under_the_root_is_relative_and_another_file_is_a_file_URI() {
        FindingsFile.Write(File, root, Findings);

        var text = System.IO.File.ReadAllText(File);
        Assert.That(text, Does.Contain("\"uri\": \"Ui/Screen.cs\"").And.Contain("\"uriBaseId\": \"ROOT\""));
        Assert.That(text, Does.Contain("\"uri\": \"file:///"));
    }
}
