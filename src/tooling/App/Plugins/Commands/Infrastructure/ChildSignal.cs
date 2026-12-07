namespace Umpire.Cli.Plugins.Commands.Infrastructure;

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Umpire.IO;

static class ChildSignal {
    public static void Terminate(Process process) {
        if (OperatingSystem.IsWindows()) {
            return;
        }
        try {
            if (process.HasExited) {
                return;
            }
            var id = process.Id.ToString(CultureInfo.InvariantCulture);
            ProcessRunner.Run(ProcessRunner.Command("kill", ["-TERM", id]));
        } catch (Exception e) when (e is InvalidOperationException or Win32Exception) {
        }
    }
}
