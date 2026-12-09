using Tests.Shared;

namespace Rules.Tests;

static class StateFiles {
    public static Dictionary<string, string> Of(Workspace workspace, string folder = "State") {
        var state = Path.Combine(workspace.Src, folder);
        return Directory.EnumerateFiles(state, "*", SearchOption.AllDirectories)
            .ToDictionary(file => Path.GetRelativePath(state, file), File.ReadAllText);
    }
}
