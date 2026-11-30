using System.Globalization;
using System.Xml.Linq;

const string Usage = "Usage: dotnet run scripts/testtimes/testtimes.cs -- <folder with .trx files> [number of rows]";
XNamespace ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";

if (args.Length == 0 || !Directory.Exists(args[0])) {
    Console.Error.WriteLine(Usage);
    return 1;
}
var rows = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 20;
var runs = Directory.EnumerateFiles(args[0], "*.trx", SearchOption.AllDirectories)
    .Select(ReadRun)
    .OrderByDescending(run => run.Wall)
    .ToList();
if (runs.Count == 0) {
    Console.Error.WriteLine($"No .trx file in {args[0]}.");
    return 1;
}
var results = runs.SelectMany(run => run.Results).ToList();

Console.WriteLine($"{results.Count} tests, {Seconds(Sum(results))} s of test time in {runs.Count} test projects.");
Console.WriteLine();
Console.WriteLine("Test projects (wall time of the project, sum of the test times, tests):");
foreach (var run in runs) {
    var wall = Seconds(run.Wall.TotalSeconds);
    Console.WriteLine($"  {wall,8} s {Seconds(Sum(run.Results)),8} s {run.Results.Count,6}  {run.Name}");
}
Console.WriteLine();
Console.WriteLine($"The {rows} slowest classes (sum of the test times, tests):");
foreach (var group in results.GroupBy(r => r.Class).OrderByDescending(Sum).Take(rows)) {
    Console.WriteLine($"  {Seconds(Sum(group)),8} s {group.Count(),6}  {group.Key}");
}
Console.WriteLine();
Console.WriteLine($"The {rows} slowest tests:");
foreach (var result in results.OrderByDescending(r => r.Duration).Take(rows)) {
    Console.WriteLine($"  {Seconds(result.Duration.TotalSeconds),8} s  {result.Class}.{result.Name}");
}
return 0;

TestResult.Run ReadRun(string file) {
    var root = XDocument.Load(file).Root!;
    var classes = root.Descendants(ns + "UnitTest").ToDictionary(
        test => (string)test.Attribute("id")!,
        test => (string?)test.Element(ns + "TestMethod")?.Attribute("className") ?? "");
    var results = root.Descendants(ns + "UnitTestResult")
        .Select(result => new TestResult(
            classes.GetValueOrDefault((string)result.Attribute("testId")!, ""),
            (string)result.Attribute("testName")!,
            Duration((string?)result.Attribute("duration"))))
        .ToList();
    var times = root.Element(ns + "Times");
    var wall = times?.Attribute("start") is null || times.Attribute("finish") is null
        ? TimeSpan.Zero
        : Time(times, "finish") - Time(times, "start");
    var name = Path.GetFileNameWithoutExtension(file);
    return new TestResult.Run(name.Contains('_') ? name[..name.IndexOf('_')] : name, wall, results);
}

static double Sum(IEnumerable<TestResult> results) {
    return results.Sum(r => r.Duration.TotalSeconds);
}

static DateTimeOffset Time(XElement times, string attribute) {
    return DateTimeOffset.Parse((string)times.Attribute(attribute)!, CultureInfo.InvariantCulture);
}

static TimeSpan Duration(string? text) {
    return text is null ? TimeSpan.Zero : TimeSpan.Parse(text, CultureInfo.InvariantCulture);
}

static string Seconds(double value) {
    return value.ToString("0.0", CultureInfo.InvariantCulture);
}

sealed record TestResult(string Class, string Name, TimeSpan Duration) {
    public sealed record Run(string Name, TimeSpan Wall, IReadOnlyList<TestResult> Results);
}
