namespace Framework.Tests.Unity;

public sealed class KernelReflectionTests {
    static readonly string[] ReflectionBinders = [
        "Microsoft.Extensions.Configuration.Binder",
        "System.ComponentModel.Annotations",
        "System.ComponentModel.DataAnnotations",
    ];

    static readonly string[] CoreRuntimeProjects = ["Umpire.Kernels", "Umpire"];

    static readonly string[] ConfigurationAndLoggingLibraries = [
        "Microsoft.Extensions.Configuration",
        "Microsoft.Extensions.Configuration.Abstractions",
        "Microsoft.Extensions.Configuration.CommandLine",
        "Microsoft.Extensions.Logging",
        "Microsoft.Extensions.Options",
        "Microsoft.Extensions.Primitives",
    ];

    [Test]
    public void The_kernel_does_not_reference_a_reflection_binder() {
        var references = ReferenceNames("Umpire.Kernels");

        Assert.Multiple(() => {
            foreach (var binder in ReflectionBinders) {
                Assert.That(references, Has.No.Member(binder), $"Umpire.Kernels references {binder}");
            }
        });
    }

    [Test]
    public void The_core_runtime_does_not_reference_a_configuration_or_logging_library() =>
        Assert.Multiple(() => {
            foreach (var project in CoreRuntimeProjects) {
                var references = ReferenceNames(project);
                foreach (var library in ConfigurationAndLoggingLibraries) {
                    Assert.That(references, Has.No.Member(library), $"{project} references {library}");
                }
            }
        });

    static List<string> ReferenceNames(string project) =>
        BuiltAssembly.OfPortable(project).References.Select(reference => reference.Name).ToList();
}
