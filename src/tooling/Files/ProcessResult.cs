namespace Umpire.IO;

internal sealed record ProcessResult(int ExitCode, string Output, string Errors) {
    public bool Succeeded => ExitCode == 0;

    public string Text => Output + Errors;
}
