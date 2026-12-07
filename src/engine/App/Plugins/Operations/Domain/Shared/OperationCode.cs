namespace Operations.Domain.Shared;

public static class OperationCode {
    public const string Prefix = "UMP03";
    public const int RunGroup = 0;

    public static string Of(int group, int number) => $"{Prefix}{group:00}{number:00}";

    public static string Run(int number) => Of(RunGroup, number);
}
