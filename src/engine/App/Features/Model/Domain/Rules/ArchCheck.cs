namespace Umpire.CheckModel;

public abstract class ArchCheck {
    public abstract IReadOnlyList<Code> Codes { get; }

    public virtual bool OnCompile => true;

    public static void Run(IEnumerable<ArchCheck> checks, CheckInput input, Report report, bool compile) {
        foreach (var check in checks.Where(c => !compile || c.OnCompile)) {
            check.Check(input, report);
        }
    }

    public static void Run(IEnumerable<ArchCheck> checks, CheckInput input, TypeName type, Report report) {
        foreach (var check in checks.Where(c => c.OnCompile)) {
            check.Check(type, input, report);
        }
    }

    public abstract void Check(CheckInput input, Report report);

    protected virtual void Check(TypeName name, CheckInput input, Report report) {
    }

    public sealed record Code(string Id, string Title);
}
