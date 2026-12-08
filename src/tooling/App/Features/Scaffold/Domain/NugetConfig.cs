namespace Umpire.Cli.Features.Scaffold.Domain;

using System.Xml.Linq;
using Umpire.Cli.Features.Scaffold.Domain.Setup;
using Umpire.Files;

static class NugetConfig {
    public const string FileName = "nuget.config";
    const string UmpireFeedKey = "umpire";
    const string Sources = "packageSources";
    const string Credentials = "packageSourceCredentials";
    const string Root = "configuration";

    public static string Write(string template, IReadOnlyList<string> sources) {
        if (sources.Count == 0) {
            return template;
        }
        var document = XDocument.Parse(template);
        UmpireFeed(document).ReplaceWith(SourceFeeds(sources, []));
        document.Descendants(Credentials).Remove();
        return TextFile.ToLf($"{document.Declaration}\n{document}\n");
    }

    public static bool HasFeeds(XDocument config, IReadOnlyList<string> sources) {
        var feeds = Feeds(config);
        return sources.Count == 0
            ? feeds.Any(feed => (string?)feed.Attribute("key") == UmpireFeedKey)
            : sources.All(source => Values(feeds).Contains(Path.GetFullPath(source)));
    }

    public static bool AddFeeds(XDocument document, string template, IReadOnlyList<string> sources) {
        if (document.Root is not { Name.LocalName: Root } root) {
            return false;
        }
        var unit = XmlText.Unit(root);
        var templateDocument = XDocument.Parse(template);
        var existing = Feeds(document);
        List<XElement> feeds = sources.Count == 0
            ? [UmpireFeed(templateDocument)]
            : SourceFeeds(
                [.. sources.Where(source => !Values(existing).Contains(Path.GetFullPath(source)))],
                existing.Select(feed => (string?)feed.Attribute("key")).OfType<string>().ToHashSet());
        var feedGroup = Group(root, Sources, unit);
        feeds.ForEach(feed => XmlText.AddAtEnd(feedGroup, feed, unit));
        if (sources.Count == 0 && !document.Descendants(Credentials).Elements(UmpireFeedKey).Any()) {
            var umpireCredential = templateDocument.Descendants(Credentials).Elements().Single();
            XmlText.AddAtEnd(Group(root, Credentials, unit), umpireCredential, unit);
        }
        return true;
    }

    static XElement Group(XElement root, string name, string unit) {
        if (root.Descendants(name).LastOrDefault() is { } group) {
            return group;
        }
        var added = new XElement(name);
        XmlText.AddAtEnd(root, added, unit);
        return added;
    }

    static List<XElement> Feeds(XDocument config) => [.. config.Descendants(Sources).Elements("add")];

    static HashSet<string> Values(IEnumerable<XElement> feeds) =>
        feeds.Select(feed => (string?)feed.Attribute("value"))
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    static XElement UmpireFeed(XDocument document) =>
        document.Descendants("add")
            .Single(e => (string?)e.Attribute("key") == UmpireFeedKey && e.Parent?.Name == Sources);

    static List<XElement> SourceFeeds(IReadOnlyList<string> sources, HashSet<string> usedKeys) {
        var keys = Enumerable.Range(1, sources.Count + usedKeys.Count)
            .Select(i => i == 1 ? UmpireFeedKey : $"{UmpireFeedKey}{i}")
            .Where(key => !usedKeys.Contains(key));
        return [.. sources.Zip(keys, (source, key) => new XElement(
            "add",
            new XAttribute("key", key),
            new XAttribute("value", Path.GetFullPath(source))))];
    }
}
