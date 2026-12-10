using StateHelpers;
using Tests.Shared;

namespace CheckModel.Tests;

using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class StateFileTests {
    [Test]
    public void A_failed_write_leaves_no_temporary_file() {
        using var temp = new TempState();
        var file = temp.State.FactsFileOf("Sample");
        Directory.CreateDirectory(file);

        Assert.That(() => temp.State.Save(ProjectFacts.Of("Sample", [Samples.File("Ui/Screen.cs")])),
            Throws.InstanceOf<UnauthorizedAccessException>().Or.InstanceOf<IOException>());
        Assert.That(Directory.GetFiles(Path.GetDirectoryName(file)!), Is.Empty);
    }

    [Test]
    public void A_given_state_folder_of_another_root_gives_its_own_root() {
        var folder = TempFolder.Create();
        try {
            var job = Directory.CreateDirectory(Path.Combine(folder, "Job")).FullName;
            var other = Directory.CreateDirectory(Path.Combine(folder, "Other")).FullName;
            File.WriteAllText(Path.Combine(job, ".umpireconfig"), "");
            File.WriteAllText(Path.Combine(other, ".umpireconfig"), "");

            var state = StateFiles.Of(other, Path.Combine(job, "State"))!;

            Assert.That(state.Root, Is.EqualTo(job));
        } finally {
            TempFolder.Delete(folder);
        }
    }

    [Test]
    public void The_clean_step_deletes_a_gone_or_a_renamed_project_and_keeps_two_projects_with_a_shared_file() {
        var folder = TempFolder.Create();
        try {
            var job = Directory.CreateDirectory(Path.Combine(folder, "Job")).FullName;
            var other = Directory.CreateDirectory(Path.Combine(folder, "Other")).FullName;
            File.WriteAllText(Path.Combine(job, ".umpireconfig"), "");
            File.WriteAllText(Path.Combine(other, ".umpireconfig"), "");
            Directory.CreateDirectory(Path.Combine(job, "Ui"));
            var layout = new Umpire.Config.StateLayout(Path.Combine(job, "State"));
            StateText.Save(layout.FactsFile("Kept", null, null), ProjectFacts.Of("Kept", [Samples.File("Ui/Screen.cs")]));
            StateText.Save(layout.FactsFile("Gone", null, null), ProjectFacts.Of("Gone", [Samples.File("Gone/Screen.cs")]));
            StateText.Save(layout.FactsFile("Moved", null, null),
                ProjectFacts.Of("Moved", [Samples.File("Ui/Moved.cs")]) with { ProjectFile = "Ui/Moved.csproj" });
            StateText.Save(layout.FactsFile("Old", null, null), ProjectFacts.Of("Old", [Samples.File("Ui/Store.cs")]));
            File.SetLastWriteTimeUtc(layout.FactsFile("Old", null, null), DateTime.UtcNow.AddMinutes(-1));
            StateText.Save(layout.FactsFile("New", null, null), ProjectFacts.Of("New", [Samples.File("Ui/Store.cs")]));
            File.WriteAllText(Path.Combine(job, "Ui", "Engine.csproj"), "");
            File.WriteAllText(Path.Combine(job, "Ui", "Analyzer.csproj"), "");
            StateText.Save(layout.FactsFile("Engine", null, null),
                ProjectFacts.Of("Engine", [Samples.File("Ui/Shared.cs")]) with { ProjectFile = "Ui/Engine.csproj" });
            File.SetLastWriteTimeUtc(layout.FactsFile("Engine", null, null), DateTime.UtcNow.AddMinutes(-1));
            StateText.Save(layout.FactsFile("Analyzer", null, null),
                ProjectFacts.Of("Analyzer", [Samples.File("Ui/Shared.cs")]) with { ProjectFile = "Ui/Analyzer.csproj" });

            var removed = StateFiles.Of(other, layout.Folder)!.Clean();

            Assert.That(removed.Select(Path.GetFileName).Order(), Is.EqualTo(new[] { "Gone.facts.json", "Moved.facts.json", "Old.facts.json" }));
        } finally {
            TempFolder.Delete(folder);
        }
    }

    [Test]
    public void A_facts_file_has_paths_relative_to_the_job_root_and_no_root_field() {
        using var temp = new TempState();
        var facts = ProjectFacts.Of("Sample", [Samples.File("Screen.cs", Samples.Type("Screen"))]) with {
            Root = Path.Combine(temp.Block, "Ui"),
        };

        temp.State.Save(facts);
        var text = File.ReadAllText(temp.State.FactsFileOf("Sample"));

        Assert.Multiple(() => {
            Assert.That(text, Does.Contain("\"Ui/Screen.cs\"").And.Not.Contain("\"Screen.cs\""));
            Assert.That(text, Does.Not.Contain("\"root\"").And.Not.Contain("\"block\"").And.Not.Contain("\"projectFile\""));
        });
    }

    [Test]
    public void A_file_outside_the_job_root_gets_a_relative_path_and_not_the_path_of_the_clone() {
        using var temp = new TempState();
        var shared = Path.Combine(Path.GetDirectoryName(temp.Block)!, "Shared~", "IsExternalInit.cs");
        var facts = ProjectFacts.Of("Sample", [Samples.File(shared, Samples.Type("IsExternalInit"))]) with { Root = temp.Block };

        temp.State.Save(facts);
        var text = File.ReadAllText(temp.State.FactsFileOf("Sample"));

        Assert.That(text, Does.Contain("\"../Shared~/IsExternalInit.cs\"").And.Not.Contain(Path.GetDirectoryName(temp.Block)!.Replace(Path.DirectorySeparatorChar, '/')));
    }

    [Test]
    public void A_facts_file_with_the_same_facts_is_not_written_again() {
        using var temp = new TempState();
        var first = ProjectFacts.Of("Sample", [Samples.File("Ui/Screen.cs", Samples.Type("Screen"))]);

        Assert.Multiple(() => {
            Assert.That(temp.State.Save(first), Is.True);
            Assert.That(temp.State.Save(first), Is.False);
            Assert.That(temp.State.Save(first with { Files = [] }), Is.True);
        });
    }

    [Test]
    public void Many_writers_of_one_facts_file_leave_one_valid_file() {
        using var temp = new TempState();

        Parallel.For(0, 8, i => temp.State.Save(ProjectFacts.Of("Sample", [Samples.File($"Ui/Screen{i}.cs", Samples.Type("Screen"))])));

        var file = temp.State.FactsFileOf("Sample");
        Assert.That(Directory.GetFiles(Path.GetDirectoryName(file)!).Where(f => f.EndsWith(".facts.json", StringComparison.Ordinal)),
            Has.Exactly(1).Items);
        Assert.That(FactsText.Read(File.ReadAllText(file)).Files, Has.Count.EqualTo(1));
    }

    [Test]
    public void A_definition_file_with_the_name_of_another_id_fails() {
        using var temp = new TempState();
        temp.Save(Samples.Layers);
        var file = temp.State.Layout.DefinitionFile(TempState.Definition);
        File.Move(file, Path.Combine(Path.GetDirectoryName(file)!, "Other" + Umpire.Config.StateLayout.DefinitionExtension));

        Assert.That(() => temp.State.Files.Definitions, Throws.TypeOf<FormatException>().With.Message.Contains("file name"));
    }

    [Test]
    public void A_library_facts_file_can_have_any_name() {
        using var temp = new TempState();
        var file = Path.Combine(temp.Block, "Library.json");

        Assert.Multiple(() => {
            Assert.That(FactsFile.SaveLibrary(file, ProjectFacts.Of("Sample", [])), Is.True);
            Assert.That(FactsFile.SaveLibrary(file, ProjectFacts.Of("Sample", [])), Is.False);
            Assert.That(FactsFile.Read(file).Project, Is.EqualTo("Sample"));
        });
    }

    [TestCase("definition")]
    [TestCase("facts")]
    public void A_reader_waits_for_a_writer(string name) {
        using var temp = new TempState();
        temp.Save(Samples.Layers);
        var file = name == "definition" ? temp.State.Layout.DefinitionFile(TempState.Definition) : temp.State.FactsFileOf("Sample");
        var writer = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        File.SetLastWriteTimeUtc(writer.SafeFileHandle, DateTime.UtcNow.AddSeconds(1));
        var released = false;
        _ = Task.Delay(200).ContinueWith(_ => {
            Volatile.Write(ref released, true);
            writer.Dispose();
        }, TaskScheduler.Default);

        var app = temp.Load();

        Assert.That(Volatile.Read(ref released), Is.True, "The load returned while the writer held the file.");
        Assert.That(app.Trust.Problems, Is.Empty);
    }

    [Test]
    public void A_used_block_with_no_facts_in_state_gives_a_warning_that_it_was_not_checked() {
        using var state = new StateBlock();

        var report = StateCheck.Run(state.Files, new StateInput(state.Block) { Projects = ["App"] }, ModelChecks.All);

        var finding = report.Findings.Single();
        Assert.That(finding.Code, Is.EqualTo(DataCodes.NotChecked));
        Assert.That(finding.Severity, Is.EqualTo(Operations.Domain.Shared.FindingSeverity.Warning));
    }

    [Test]
    public void The_check_loads_the_facts_of_the_referenced_blocks_and_not_of_an_unrelated_block() {
        var root = TempFolder.Create();
        try {
            File.WriteAllText(Path.Combine(root, ".umpireconfig"), "");
            WriteBlock(root, "App", "Lib");
            WriteBlock(root, "Lib", null);
            WriteBlock(root, "Other", null);
            var state = Path.Combine(root, "State");
            SampleState.Save(state, TempState.Definition, Samples.Layers);

            var input = new StateInput(Path.Combine(root, "App")) { Selected = TempState.Definition };
            var app = StateModel.Load(StateFiles.At(state, root), input);

            var projects = app.Model.Inputs.Facts.Select(facts => facts.ProjectFacts.Project).Distinct().Order();
            Assert.That(projects, Is.EqualTo(new[] { "App", "Lib" }));
        } finally {
            TempFolder.Delete(root);
        }
    }

    static void WriteBlock(string root, string project, string? reference) {
        Directory.CreateDirectory(Path.Combine(root, project));
        File.WriteAllText(Path.Combine(root, project, ".umpireconfig"), "");
        var references = reference is null ? "" : $"\"references\":[\"{reference}\"],";
        var local = $"{{\"ref\":\"{project}.Own\",\"paths\":[\"{project}/Own.cs\"],\"tags\":[\"kind:class\"]}}";
        var text = $"{{\"version\":{ProjectFacts.CurrentFormat},\"id\":{{\"project\":\"{project}\"}},"
            + $"\"projectFile\":\"{project}/{project}.csproj\",{references}\"types\":[{local}]}}";
        var facts = Directory.CreateDirectory(Path.Combine(root, "State", "Facts")).FullName;
        Umpire.IO.SafeFile.Write(Path.Combine(facts, project + ".facts.json"), text, touches: true);
    }
}
