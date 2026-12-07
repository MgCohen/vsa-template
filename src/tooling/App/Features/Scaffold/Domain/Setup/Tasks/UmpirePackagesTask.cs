namespace Umpire.Cli.Features.Scaffold.Domain.Setup.Tasks;

using System.Xml.Linq;
using Umpire.Engine.Versions;
using Umpire.Files;
using Umpire.IO;

sealed class UmpirePackagesTask : SetupTask {
    const string NetSdk = "Microsoft.NET.Sdk";
    const string NetWebSdk = "Microsoft.NET.Sdk.Web";
    const string WebPackage = "Umpire.Web";
    const string VsaPackage = "Umpire.Vsa";
    const string EnginePackage = "Umpire.Engine";
    const string DefaultTarget = "net10.0";

    public override string Id => "umpire-packages";

    public override SetupResult Plan(SetupContext context) {
        var project = context.RootProject;
        var first = $"<Project Sdk=\"{NetSdk}\">, or <Project Sdk=\"{NetWebSdk}\"> for a web app";
        if (XmlFile.Parse(context.Read(project)) is not { Root: { } root } document) {
            return new SetupResult.ByHand($"{project} is not valid XML. Make its first line {first}.");
        }
        if (root.Elements().Any(IsRemovedSdkElement)) {
            return new SetupResult.ByHand($"{project} adds the Umpire SDK with an <Sdk> element. "
                + "The Umpire SDK does not exist any more. Remove the <Sdk> element.");
        }
        if (root.Attribute("Sdk") is not { } sdk) {
            return new SetupResult.ByHand($"{project} has no Sdk attribute. Make its first line {first}.");
        }
        var given = sdk.Value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var parts = given.Select(NetSdkOf).ToList();
        if (parts.Any(part => part is null)) {
            return new SetupResult.ByHand($"The Sdk of {project} is not valid. Make its first line {first}.");
        }
        var unit = XmlText.Unit(root);
        var changed = !parts.SequenceEqual(given);
        if (changed) {
            sdk.Value = string.Join(';', parts);
            if (!root.Descendants().Any(IsTarget)) {
                XmlText.AddAtStart(root, GeneralSettings(), unit);
            }
        }
        changed |= WithPackages(context, root, unit, parts.Contains(NetWebSdk));
        return changed
            ? new SetupResult.Change(new TextFile(project, XmlFile.Text(document)))
            : new SetupResult.Done();
    }

    static bool WithPackages(SetupContext context, XElement root, string unit, bool web) {
        var missing = MissingPackages(root, web);
        if (missing is []) {
            return false;
        }
        var central = UsesCentralVersions(context);
        var group = new XElement("ItemGroup", missing.Select(id => Reference(id, context.Version, central)));
        XmlText.AddAtEnd(root, group, unit);
        return true;
    }

    static string? NetSdkOf(string part) {
        var name = part.Split('/', StringSplitOptions.TrimEntries)[0];
        return string.Equals(name, VersionSlots.RemovedWebSdk, StringComparison.OrdinalIgnoreCase) ? NetWebSdk
            : string.Equals(name, VersionSlots.RemovedSdk, StringComparison.OrdinalIgnoreCase) ? NetSdk
            : name.Length == 0 ? null
            : part;
    }

    static IReadOnlyList<string> MissingPackages(XElement root, bool web) {
        var ids = root.Descendants()
            .Where(element => element.Name.LocalName == "PackageReference")
            .Select(element => (string?)element.Attribute("Include") ?? "")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var hasPack = ids.Contains(VersionSlots.CorePackage) || ids.Contains(WebPackage)
            || (!web && ids.Contains(VsaPackage));
        return [
            .. hasPack ? Array.Empty<string>() : [web ? WebPackage : VsaPackage],
            .. ids.Contains(EnginePackage) ? Array.Empty<string>() : [EnginePackage],
        ];
    }

    static bool IsTarget(XElement element) => element.Name.LocalName is "TargetFramework" or "TargetFrameworks";

    static XElement GeneralSettings() => new("PropertyGroup",
        new XElement("TargetFramework", DefaultTarget),
        new XElement("Nullable", "enable"),
        new XElement("ImplicitUsings", "enable"));

    static XElement Reference(string id, string version, bool central) {
        var reference = new XElement("PackageReference", new XAttribute("Include", id),
            new XAttribute(central ? "VersionOverride" : "Version", version));
        if (id == EnginePackage) {
            reference.Add(new XAttribute("PrivateAssets", "all"));
        }
        return reference;
    }

    static bool UsesCentralVersions(SetupContext context) =>
        CentralVersions.FileNames.Any(file => CentralVersions.IsOn(XmlFile.Parse(context.Read(file))))
        || CentralVersions.Above(Path.GetDirectoryName(Path.GetFullPath(context.Block))!);

    static bool IsRemovedSdkElement(XElement element) =>
        element.Name.LocalName == "Sdk" && VersionSlots.IsRemovedSdk((string?)element.Attribute("Name"));
}
