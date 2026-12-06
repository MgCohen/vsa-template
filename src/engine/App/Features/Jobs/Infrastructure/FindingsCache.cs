namespace Jobs.Infrastructure;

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

    // A part of the run text of the block stamp: a run with another findings file has another stamp.
    public string Run => File ?? "";

    public static FindingsCache Of(OperationLog log, string findings, string bin) => new(log, FindingsFile.PathOf(findings, bin));

    // True if the block can skip its check: the log gets the findings of the block from the last file.
    public bool Replay(string block, string stamp) {
        if (File is null) {
            return true;
        }
        var key = Key(block);
        if (last is null || !last.Blocks.TryGetValue(key, out var saved) || saved != stamp) {
            return false;
        }
        log.Add(last.Findings.Where(f => f.Block is { } folder && Key(folder) == key).Select(Restored));
        stamps[key] = stamp;
        return true;
    }

    // True if the job can write the block stamp after the check of the block. Before: the count of findings before it.
    public bool Stamps(string block, string stamp, int before) {
        if (File is null) {
            return log.OnlyInfoSince(before);
        }
        if (!log.Findings.Skip(before).All(f => f.Severity == FindingSeverity.Info || f.Kind == FindingKind.Rule && f.Block is not null)) {
            return false;
        }
        stamps[Key(block)] = stamp;
        return true;
    }

    public TReport Save<TReport>(TReport report, string folder) where TReport : JobReport {
        if (File is not null) {
            var root = Directory.Exists(folder) ? folder : Path.GetDirectoryName(Path.GetFullPath(folder))!;
            FindingsFile.Write(File, root, report.Reported, stamps);
        }
        return report;
    }

    // The mode of this run lowers the finding again, so a finding of the file gets back the severity before the mode.
    static Finding Restored(Finding finding) => finding.Lowered is { Reason: LoweredReason.Mode } lowered
        ? finding with { Severity = lowered.From, Lowered = null }
        : finding;

    static string Key(string folder) => Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
}
