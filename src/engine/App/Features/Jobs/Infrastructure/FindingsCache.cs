namespace Jobs.Infrastructure;

using Changes.Slices.FindBlockStamp;
using Jobs.Domain;
using Operations.Contracts.Requests;
using Operations.Domain.Shared;
using Operations.Infrastructure;

// The findings file as the cache of the block checks. The file keeps the stamp of each checked block. A block with the
// same stamp as in the last file gives its findings from the file again, so a block with a rule warning also skips its
// check. With no findings file, a block stamp is written only after a run with no finding above Info, as before.
public sealed class FindingsCache {
    readonly OperationLog log;
    readonly SavedFindings? last;
    readonly Dictionary<string, string> stamps = new(StringComparer.OrdinalIgnoreCase);

    FindingsCache(OperationLog log, string? path) {
        this.log = log;
        File = path;
        last = path is null ? null : FindingsFile.ReadSaved(path);
    }

    public string? File { get; }

    // A part of the run text of the block stamp: a stamp of a run with a findings file never skips a run with no file.
    // It has no path, so a stamp does not change with the folder of the clone.
    public string Run => File is null ? "none" : "file";

    public static FindingsCache Of(OperationLog log, string findings, string bin) => new(log, FindingsFile.PathOf(findings, bin));

    // True if the block can skip its check: the log gets the findings of the block from the last file.
    public bool Replay(string block, string stamp) {
        var key = Key(block);
        if (File is null) {
            log.Add([FindBlockStampCommand.Skipped(block)]);
            return true;
        }
        if (last is null || !last.Blocks.TryGetValue(key, out var saved) || saved != stamp) {
            return false;
        }
        log.Add(last.Findings.Where(f => IsOf(f, key)).Select(Restored));
        log.Add([FindBlockStampCommand.Skipped(block)]);
        stamps[key] = stamp;
        return true;
    }

    // True if the job can write the block stamp after the check of the block. Before: the count of findings before it.
    public bool CanStamp(string block, int before) {
        if (File is null) {
            return log.OnlyInfoSince(before);
        }
        var key = Key(block);
        return log.Findings.Skip(before).All(f => f.Severity == FindingSeverity.Info || f.Kind == FindingKind.Rule && IsOf(f, key));
    }

    // Keeps the value of the stamp that the job wrote, for the findings file. The write computes the value again, after
    // the check, so it can differ from the value that the job read before the check.
    public void Stamped(string block, string stamp) => stamps[Key(block)] = stamp;

    // Folder: the folder of the job. With no folder (no project and no block), the job writes no findings file.
    public TReport Save<TReport>(TReport report, string folder) where TReport : JobReport {
        if (File is not null && folder.Length > 0) {
            var root = Directory.Exists(folder) ? folder : Path.GetDirectoryName(Path.GetFullPath(folder))!;
            FindingsFile.Write(File, root, report.Reported, stamps);
        }
        return report;
    }

    // The mode of this run lowers the finding again, so a finding of the file gets back the severity before the mode.
    static Finding Restored(Finding finding) => finding.Lowered is { Reason: LoweredReason.Mode } lowered
        ? finding with { Severity = lowered.From, Lowered = null }
        : finding;

    static bool IsOf(Finding finding, string key) =>
        finding.Block is { } folder && string.Equals(Key(folder), key, StringComparison.OrdinalIgnoreCase);

    static string Key(string folder) => Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
}
