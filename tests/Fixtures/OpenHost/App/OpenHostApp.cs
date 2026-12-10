namespace OpenHost;

using Umpire.Kernels;
using Umpire.Vsa;

public class OpenHostApp<THost> : App<VsaKernel> where THost : AppHost;
