namespace Umpire.CheckModel;

public abstract class ArchCheck {
    public abstract IReadOnlyList<Code> Codes { get; }

    public virtual bool OnCompile => true;

    public static void Run(IEnumerable<ArchCheck> checks, Architecture app, Report report, bool compile) {
        foreach (var check in checks.Where(c => !compile || c.OnCompile)) {
            check.Check(app, report);
        }
    }

    public static void Run(IEnumerable<ArchCheck> checks, Architecture app, TypeName type, Report report) {
        foreach (var check in checks.Where(c => c.OnCompile)) {
            check.Check(type, app, report);
        }
    }

    public virtual void Check(Architecture app, Report report) {
        foreach (var type in app.Types) {
            Check(type.Name, app, report);
        }
    }

    protected virtual void Check(TypeName name, Architecture app, Report report) {
    }

    public sealed record Code(string Id, string Title);
}
