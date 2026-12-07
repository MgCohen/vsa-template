namespace Umpire.Cli.Features.Scaffold.Domain;

using System.Xml.Linq;
using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Files;
using Umpire.IO;

static class Templates {
    public const string App = "SampleApp";
    public const string Module = "SampleModule";
    public const string Request = "SampleAction";
    public const string Command = "SampleChange";
    public const string Plugin = "SamplePlugin";
    public const string Pack = "SamplePack";
    public const string VersionToken = "{{UmpireVersion}}";
    const string ResourcePrefix = "Templates/";
    const string InactiveSuffix = ".template";
    const string SourceVersion = "$(UmpireVersion)";
    const string SourceNUnitVersion = "$(UmpireNUnitVersion)";
    const string SourceNUnitAdapterVersion = "$(UmpireNUnitAdapterVersion)";
    const string SourceFolder = "$(UmpireFrameworkSourceDir)";
    const string PackagePrefix = "Umpire.";
    const string PackageReference = "PackageReference";
    const string Include = "Include";
    const string VersionName = "Version";
    const string VersionOverride = "VersionOverride";
    static readonly string[] projectOnlyMetadata = [
        Include,
        VersionName,
        "ReferenceOutputAssembly",
        "OutputItemType",
        "SetTargetFramework",
        "SkipGetTargetFrameworkProperties",
        "GlobalPropertiesToRemove",
        "AdditionalProperties",
        "Properties",
        "UndefineProperties",
        "Targets",
    ];
    static readonly string[] setupTemplates = [
        ".gitignore.template",
        ".umpireconfig",
        "Directory.Build.props.template",
        "nuget.config.template",
    ];

    public static IReadOnlyList<TextFile> Files(
        TemplateGroup group,
        IReadOnlyDictionary<string, string> names,
        string version) {
        var assembly = typeof(Templates).Assembly;
        var files = new List<TextFile>();
        foreach (var resource in Resources().Where(resource => GroupOf(PathOf(resource)) == group)) {
            var path = PathOf(resource);
            using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
            var content = TextFile.ToLf(reader.ReadToEnd())
                .Replace(VersionToken, version, StringComparison.Ordinal);
            var target = path.EndsWith(InactiveSuffix, StringComparison.Ordinal)
                ? path[..^InactiveSuffix.Length]
                : path;
            if (target.EndsWith(".csproj", StringComparison.Ordinal)) {
                content = ToPackageMode(content, version, target);
            }
            files.Add(new TextFile(Replace(target, names), Replace(content, names)));
        }
        return files;
    }

    public static IReadOnlyList<TextFile> WithCentralVersions(IReadOnlyList<TextFile> files, bool central) =>
        central
            ? [.. files.Select(file => file.Path.EndsWith(".csproj", StringComparison.Ordinal)
                ? new TextFile(file.Path, Edited(file.Content, file.Path, WithOverrides))
                : file)]
            : files;

    public static string SetupFile(string path, string version) =>
        Files(TemplateGroup.Setup, new Dictionary<string, string>(), version).Single(file => file.Path == path).Content;

    public static TemplateGroup GroupOf(string pathInTemplates) {
        var inModuleFolder = pathInTemplates.StartsWith($"App/Features/{Module}/", StringComparison.Ordinal)
            || Path.GetFileName(pathInTemplates).Contains(Module, StringComparison.Ordinal);
        return pathInTemplates.Contains(Request, StringComparison.Ordinal) ? TemplateGroup.Request
            : pathInTemplates.Contains(Command, StringComparison.Ordinal) ? TemplateGroup.Command
            : pathInTemplates.Contains(Plugin, StringComparison.Ordinal) ? TemplateGroup.Plugin
            : pathInTemplates.Contains(Pack, StringComparison.Ordinal) ? TemplateGroup.Pack
            : inModuleFolder ? TemplateGroup.Module
            : setupTemplates.Contains(pathInTemplates) ? TemplateGroup.Setup
            : TemplateGroup.App;
    }

    public static IEnumerable<string> All() => Resources().Select(PathOf);

    internal static string ToPackageMode(string content, string version, string path) {
        content = Edited(content, path, document => WithPackages(document, version));
        if (content.Contains("$(Umpire", StringComparison.Ordinal)) {
            throw new UmpireException(
                $"The template {path} has a source-mode property that the tool cannot change. "
                + "Report this error to the Umpire maintainers.");
        }
        return content;
    }

    static IEnumerable<string> Resources() =>
        typeof(Templates).Assembly.GetManifestResourceNames()
            .Where(r => r.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .OrderBy(PathOf, StringComparer.Ordinal);

    static string PathOf(string resource) => resource[ResourcePrefix.Length..].Replace('\\', '/');

    static string Replace(string text, IReadOnlyDictionary<string, string> sampleToNewName) {
        foreach (var (sample, name) in sampleToNewName) {
            text = text.Replace(sample, name, StringComparison.Ordinal)
                .Replace(Names.Kebab(sample), Names.Kebab(name), StringComparison.Ordinal);
        }
        return text;
    }

    static string Edited(string project, string path, Action<XDocument> edit) {
        var document = XmlFile.Parse(project) ?? throw new UmpireException(
            $"The template {path} is not valid XML. Report this error to the Umpire maintainers.");
        edit(document);
        return XmlFile.Text(document);
    }

    static void WithPackages(XDocument document, string version) {
        foreach (var attribute in document.Descendants().Attributes()) {
            attribute.Value = Packaged(attribute.Value, version);
        }
        foreach (var text in document.DescendantNodes().OfType<XText>()) {
            text.Value = Packaged(text.Value, version);
        }
        foreach (var reference in document.Descendants().Where(IsSourceReference).ToList()) {
            var file = Path.GetFileNameWithoutExtension(reference.Attribute(Include)!.Value.Replace('\\', '/'));
            reference.ReplaceWith(new XElement(
                reference.Name.Namespace + PackageReference,
                new XAttribute(Include, file),
                new XAttribute(VersionName, version),
                reference.Attributes().Where(attribute => IsPackageMetadata(attribute.Name)),
                reference.Nodes().Where(node => node is not XElement element || IsPackageMetadata(element.Name))));
        }
    }

    static bool IsPackageMetadata(XName name) => !projectOnlyMetadata.Contains(name.LocalName);

    static string Packaged(string value, string version) =>
        value.Replace(SourceVersion, version, StringComparison.Ordinal)
            .Replace(SourceNUnitVersion, ToolVersion.NUnit, StringComparison.Ordinal)
            .Replace(SourceNUnitAdapterVersion, ToolVersion.NUnitAdapter, StringComparison.Ordinal);

    static bool IsSourceReference(XElement element) =>
        element.Name.LocalName == "ProjectReference"
        && (string?)element.Attribute(Include) is { } include
        && include.StartsWith(SourceFolder, StringComparison.Ordinal)
        && include.EndsWith(".csproj", StringComparison.Ordinal)
        && Path.GetFileName(include.Replace('\\', '/')).StartsWith(PackagePrefix, StringComparison.Ordinal);

    static void WithOverrides(XDocument document) {
        foreach (var reference in document.Descendants().Where(IsPinnedReference)) {
            reference.ReplaceAttributes([.. reference.Attributes().Select(attribute => attribute.Name == VersionName
                ? new XAttribute(VersionOverride, attribute.Value)
                : attribute)]);
        }
    }

    static bool IsPinnedReference(XElement element) =>
        element.Name.LocalName == PackageReference
        && element.Attribute(Include) is not null
        && element.Attribute(VersionName) is not null;
}
