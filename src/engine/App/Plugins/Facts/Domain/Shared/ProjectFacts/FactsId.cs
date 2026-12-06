namespace Umpire.CheckModel;

public sealed record FactsId(string Project, string? Target = null) {
    const char Separator = '.';

    public string Name => Target is null ? Project : Project + Separator + Target;
}
