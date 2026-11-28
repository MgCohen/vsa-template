namespace Framework.Tests.Unity;

public sealed class PortableReferenceTests {
    const int UnityExtensionsMajorVersion = 8;

    [Test]
    public void Each_portable_project_uses_the_Microsoft_Extensions_version_of_Unity() =>
        Assert.Multiple(() => {
            foreach (var project in PortableProjects.Names) {
                var extensions = BuiltAssembly.OfPortable(project).References
                    .Where(reference => reference.Name.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal));

                Assert.That(extensions.Select(reference => reference.Version.Major),
                    Has.All.AtMost(UnityExtensionsMajorVersion), project);
            }
        });
}
