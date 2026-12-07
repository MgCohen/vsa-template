using System.Runtime.CompilerServices;
using System.Xml.Linq;

var root = Path.GetDirectoryName(Here())!;
if (args is ["pack", ..] and not ["pack", _, _, ..]) {
    Console.Error.WriteLine("Usage: dotnet run solution.cs -- pack <solution file> <root folder>...");
    Environment.ExitCode = 1;
    return;
}
var pack = args is ["pack", var packFile, _, ..] ? Path.GetFullPath(packFile) : null;
string[] searched = args is ["pack", _, .. var packRoots] && pack is not null
    ? [.. packRoots.Select(packRoot => Path.Combine(root, packRoot))]
    : [root];
var output = pack ?? Path.Combine(root, "Umpire.slnx");
var outputFolder = Path.GetDirectoryName(output)!;

string[] builtByTheirTests = ["tests/Fixtures/"];
string[] fixturesWithOwnTests = ["tests/Fixtures/Notes/", "tests/Fixtures/PackVariant/App/Packs/Ecs/Tests/"];

var projects = searched
    .SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj", SearchOption.AllDirectories))
    .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
    .Where(path => !path.Split('/').Any(part => part.StartsWith('.') || part is "bin" or "obj"))
    .Where(path => pack is not null
        || fixturesWithOwnTests.Any(path.StartsWith) || !builtByTheirTests.Any(path.StartsWith))
    .Order(StringComparer.Ordinal)
    .ToList();

var solution = pack is null
    ? new XElement("Solution", projects.GroupBy(path => path[..path.IndexOf('/')]).Select(group =>
        new XElement("Folder", new XAttribute("Name", $"/{group.Key}/"), group.Select(Project))))
    : new XElement("Solution", projects.Select(Project));

Directory.CreateDirectory(outputFolder);
File.WriteAllText(output, solution.ToString().Replace("\r\n", "\n") + "\n");
Console.WriteLine($"{Path.GetFileName(output)}: {projects.Count} projects.");

XElement Project(string path) {
    var relative = Path.GetRelativePath(outputFolder, Path.Combine(root, path)).Replace('\\', '/');
    return new XElement("Project", new XAttribute("Path", relative));
}

static string Here([CallerFilePath] string path = "") => path;
