namespace Umpire.CheckModel;

using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Facts.Infrastructure.Json;

public static class FactsText {
    static readonly Regex VersionField = new(@"""version""\s*:\s*(?<value>\d+)", RegexOptions.Compiled);

    public static ProjectFacts Read(string text, string project = "", string? target = null) {
        var document = Document(text);
        return FactsReader.Read(document, project.Length > 0 ? project : document.Id.Project, target ?? document.Id.Target);
    }

    public static FactsDocument Document(string text) {
        var version = VersionField.Match(text) is { Success: true } match
            ? int.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture)
            : 0;
        if (version != ProjectFacts.CurrentFormat) {
            throw new FormatException(
                $"The facts file has the version {version}. This tool reads {ProjectFacts.CurrentFormat}.");
        }
        try {
            return JsonFiles.Default.Read<FactsDocument>(text) ?? throw new FormatException("The facts file is empty.");
        } catch (JsonException e) {
            throw new FormatException(e.Message, e);
        }
    }

    public static string Write(FactsDocument document) => JsonFiles.Default.Write(document);

    public static string Write(ProjectFacts facts) => Write(facts, new FactsId(facts.Project, facts.Target));

    public static string Write(ProjectFacts facts, FactsId id) => Write(FactsWriter.Document(facts, id));
}
