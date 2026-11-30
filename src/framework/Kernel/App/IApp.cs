namespace Umpire.Kernels;

public interface IApp {
    AppState State { get; }

    Task<int> Completion { get; }

    void Stop(int exitCode = 0);
}
