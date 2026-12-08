using Engine.Tests.Json.Sarif;
using Jobs.Infrastructure;
using Jobs.Slices.BuildJob;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Architecture;
using Umpire.IO;

namespace Engine.Tests.Json;

public sealed class FindingsFileTests {
    string root = "";

    [SetUp]
    public void Start() {
        root = Path.Combine(Path.GetTempPath(), "umpire-findings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
    }

    [TearDown]
    public void Stop() => Directory.Delete(root, recursive: true);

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
    public void The_cache_gives_the_findings_of_a_block_with_the_same_stamp_and_their_severity_before_the_mode() {
        var block = Path.Combine(root, "Game");
        var lowered = new Finding("UMP020303", FindingSeverity.Warning, "text") {
            Kind = FindingKind.Rule, Block = block, Lowered = new Lowered(FindingSeverity.Error, LoweredReason.Mode),
        };
        FindingsFile.Write(File, root, [lowered], new Dictionary<string, string> { [block] = "s1" });
        var log = new OperationLog();
        var cache = FindingsCache.Of(log, File, "", root);
        var sameBlock = PathText.Comparison == StringComparison.Ordinal ? block : block.ToUpperInvariant();

        Assert.Multiple(() => {
            Assert.That(cache.Replay(sameBlock, "s2"), Is.False);
            Assert.That(cache.Replay(sameBlock, "s1"), Is.True);
            Assert.That(log.Findings.Where(f => f.Code == "UMP020303"), Is.EqualTo(new[] {
                lowered with { Severity = FindingSeverity.Error, Lowered = null },
            }));
        });
    }

    [Test]
    public void The_cache_replays_a_block_that_is_the_root_folder() {
        FindingsFile.Write(File, root, [], new Dictionary<string, string> { [root] = "s1" });

        Assert.That(FindingsCache.Of(new OperationLog(), File, "", root).Replay(root, "s1"), Is.True);
    }

    [Test]
    public void After_the_clone_moved_the_cache_reads_the_paths_under_the_root_of_the_current_run() {
        var old = Path.Combine(root, "Old");
        var block = Path.Combine(old, "Game");
        var finding = new Finding("UMP020303", FindingSeverity.Warning, "text", Path.Combine(block, "A.cs")) {
            Kind = FindingKind.Rule,
            Block = block,
        };
        FindingsFile.Write(File, old, [finding], new Dictionary<string, string> { [block] = "s1" });
        var moved = Path.Combine(root, "Moved");
        Directory.CreateDirectory(moved);
        var log = new OperationLog();

        Assert.Multiple(() => {
            Assert.That(FindingsCache.Of(log, File, "", moved).Replay(Path.Combine(moved, "Game"), "s1"), Is.True);
            Assert.That(log.Findings.Single(f => f.Code == "UMP020303").File,
                Is.EqualTo(Path.Combine(moved, "Game", "A.cs")));
        });
    }

    [Test]
    public void A_replayed_block_gives_back_the_run_infos_of_its_check() {
        var block = Path.Combine(root, "Game");
        var checkLog = new OperationLog();
        checkLog.Add([new Finding("UMP030514", FindingSeverity.Info, "The check of the block leaves out inputs.")]);
        checkLog.SetBlockSince(0, block);
        var check = FindingsCache.Of(checkLog, File, "", root);
        check.Stamped(block, "s1");
        check.Save(new BuildJobReport(ReportMode.Error, [.. checkLog.Findings]));
        var log = new OperationLog();

        Assert.Multiple(() => {
            Assert.That(FindingsCache.Of(log, File, "", root).Replay(block, "s1"), Is.True);
            Assert.That(log.Findings.Select(f => f.Code), Does.Contain("UMP030514"));
        });
    }

    [Test]
    public void A_SARIF_file_of_another_tool_is_no_cache() {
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

        Assert.Multiple(() => {
            Assert.That(FindingsFile.Read(File), Is.Null);
            Assert.That(FindingsCache.Of(new OperationLog(), File, "", root).Replay(root, "s1"), Is.False);
        });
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
