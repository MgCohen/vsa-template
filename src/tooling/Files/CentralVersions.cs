namespace Umpire.IO;

using System.Xml.Linq;

internal static class CentralVersions {
    public const string PackagesFile = "Directory.Packages.props";
    const string BuildFile = "Directory.Build.props";
    const string Switch = "ManagePackageVersionsCentrally";

    public static IReadOnlyList<string> FileNames { get; } = [PackagesFile, BuildFile];

    public static IEnumerable<string> FilesAbove(string folder) {
        for (var current = new DirectoryInfo(Path.GetFullPath(folder)); current is not null; current = current.Parent) {
            foreach (var file in FileNames.Select(name => Path.Combine(current.FullName, name)).Where(File.Exists)) {
                yield return file;
            }
        }
    }

    public static bool Above(string folder) => FilesAbove(folder).Any(file => IsOn(XmlFile.Load(file)));

    public static string? PackagesFileAbove(string folder) =>
        FilesAbove(folder).FirstOrDefault(file => Path.GetFileName(file) == PackagesFile);

    public static bool IsOn(XDocument? document) =>
        document?.Descendants().Any(element =>
            string.Equals(element.Name.LocalName, Switch, StringComparison.OrdinalIgnoreCase)
            && string.Equals(element.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase)) ?? false;
}
