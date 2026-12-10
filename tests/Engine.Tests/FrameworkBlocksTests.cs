using Blocks.Slices.FindBlocks;
using Facts.Domain.Shared;
using Operations.Infrastructure;
using Tests.Shared;

namespace Engine.Tests;

[Parallelizable(ParallelScope.Self)]
public sealed class FrameworkBlocksTests {
    [Test]
    public void The_library_root_turns_the_library_paths_of_a_project_dll_into_files_on_the_disk() {
        var none = new Dictionary<string, ProjectSources>();

        var kernel = LibrarySources.With(none, AppContext.BaseDirectory, Repo.Path("src"))["Umpire.Kernels"];

        var app = Path.GetFullPath(Repo.Path("src", "framework", "Kernel", "App", "App.cs"));
        Assert.That(kernel.Files, Has.Some.EqualTo(app));
        Assert.That(kernel.Files, Has.All.Matches<string>(File.Exists));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task A_used_block_with_its_own_root_outside_the_job_uses_its_own_state(bool outside) {
        var root = TempFolder.Create();
        try {
            var job = Directory.CreateDirectory(Path.Combine(root, "Job")).FullName;
            var other = Directory.CreateDirectory(Path.Combine(outside ? root : job, "Other")).FullName;
            await File.WriteAllTextAsync(Path.Combine(job, ".umpireconfig"), "");
            await File.WriteAllTextAsync(Path.Combine(other, ".umpireconfig"), "");
            var state = Path.Combine(job, "State");
            var options = new RunOptions();
            options.Use(new CheckSettings([], [], ProjectChecks: true, state) { Root = job }, state);

            var own = options.StateOf(other);

            Assert.That(own, Is.EqualTo(Path.Combine(outside ? other : job, "State")));
        } finally {
            TempFolder.Delete(root);
        }
    }
}
