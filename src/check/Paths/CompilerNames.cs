namespace Umpire.Utility;

internal static class CompilerNames {
    public static bool IsGenerated(string typeName) => typeName.StartsWith("<", StringComparison.Ordinal);
}
