namespace Tests.Shared;

using System.Security.Cryptography;
using System.Text;

static class FeedInputs {
    static readonly string[] buildOutputFolders = ["artifacts", "bin", "obj", "node_modules"];

    // The check state of a block (State/) changes at each check run, also during the tests, and no package holds it.
    const string StateFolder = "State";

    public static string Hash(IReadOnlyList<string> packRoots, string packArguments) {
        var files = Files(packRoots);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Add(hash, packArguments);
        Add(hash, Dotnet.Run(Repo.Root, null, "--version").Output.Trim());
        foreach (var file in files) {
            Add(hash, file);
            var path = Repo.Path(file);
            hash.AppendData(File.Exists(path) ? SHA256.HashData(File.ReadAllBytes(path)) : [0]);
        }
        return Convert.ToHexString(hash.GetHashAndReset())[..10].ToLowerInvariant();
    }

    static List<string> Files(IReadOnlyList<string> packRoots) {
        var listed = ListFiles("--cached", "--others", "--exclude-standard");
        var ignored = ListFiles("--others", "--ignored", "--exclude-standard");
        return [.. Lines(listed).Concat(Lines(ignored).Where(file => !IsBuildOutput(file)))
            .Where(file => IsInput(file, packRoots) && !file.Split('/')[..^1].Contains(StateFolder))
            .Distinct()
            .Order(StringComparer.Ordinal)];
    }

    static DotnetResult ListFiles(params string[] options) {
        try {
            return Git.Run(Repo.Root, ["ls-files", "-z", .. options]).EnsureSuccess();
        } catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) {
            throw new InvalidOperationException(
                $"The hash of the local feed needs git in a clone of the repository ({Repo.Root}).", e);
        }
    }

    static IEnumerable<string> Lines(DotnetResult listed) =>
        listed.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries);

    static bool IsBuildOutput(string file) =>
        file.Split('/')[..^1].Any(folder => buildOutputFolders.Contains(folder) || folder.EndsWith('~'));

    static bool IsInput(string file, IReadOnlyList<string> packRoots) =>
        !file.Contains('/') || packRoots.Any(root => file.StartsWith($"{root}/", StringComparison.Ordinal));

    static void Add(IncrementalHash hash, string text) {
        hash.AppendData(Encoding.UTF8.GetBytes(text));
        hash.AppendData([0]);
    }
}
