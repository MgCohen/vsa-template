namespace Jobs.Infrastructure;

using Operations.Contracts.Requests;

public sealed class JobFindingsFile {
    readonly string? rootOfTheJobFolder;

    JobFindingsFile(string? path, string folder) {
        File = path;
        rootOfTheJobFolder = folder.Length == 0 ? null
            : Directory.Exists(folder) ? folder
            : Path.GetDirectoryName(Path.GetFullPath(folder))!;
    }

    public string? File { get; }

    public static JobFindingsFile Of(string findings, string bin, string folder) =>
        new(FindingsFile.PathOf(findings, bin), folder);

    public TReport Save<TReport>(TReport report) where TReport : JobReport {
        if (File is not null && rootOfTheJobFolder is not null) {
            FindingsFile.Write(File, rootOfTheJobFolder, report.Reported);
        }
        return report;
    }
}
