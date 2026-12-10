namespace Jobs.Infrastructure;

using Operations.Contracts.Requests;

// The findings file of one job: the report of the last run. Each run writes the file again.
public sealed class FindingsCache {
    readonly string? root;

    FindingsCache(string? path, string folder) {
        File = path;
        root = folder.Length == 0 ? null : Directory.Exists(folder) ? folder : Path.GetDirectoryName(Path.GetFullPath(folder))!;
    }

    public string? File { get; }

    // Folder: the folder of the job. Its root is the root of the paths that the job writes. With no folder (no project
    // and no block), the job writes no findings file.
    public static FindingsCache Of(string findings, string bin, string folder) =>
        new(FindingsFile.PathOf(findings, bin), folder);

    public TReport Save<TReport>(TReport report) where TReport : JobReport {
        if (File is not null && root is not null) {
            FindingsFile.Write(File, root, report.Reported);
        }
        return report;
    }
}
