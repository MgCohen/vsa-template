namespace Engine.Tests;

static class EngineConsole {
    public static string Built(string folder) =>
        File.Exists(Path.Combine(folder, "umpire-engine.dll")) ? folder : throw new AssertionException(
            $"The test needs the build output of Engine.Console at {folder}. Build Umpire.slnx first.");
}
