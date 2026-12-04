namespace Umpire.CheckModel;

using System.Text.RegularExpressions;

public static class FactsText {
    static readonly Regex VersionField = new(@"""version""\s*:\s*(?<value>\d+)", RegexOptions.Compiled);

    public static ProjectFacts Read(string text, string project = "", string? target = null) {
        var version = VersionField.Match(text) is { Success: true } match ? int.Parse(match.Groups["value"].Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
        if (version != ProjectFacts.CurrentFormat) {
            throw new FormatException($"The facts file has the version {version}. This tool reads {ProjectFacts.CurrentFormat}.");
        }
        return FactsReader.Read(JsonReader.Read<FactsDocument>(text), project, target);
    }
}
