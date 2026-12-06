using Umpire.Hosts.Web;
using Umpire.Kernels;
using ViewSpike.Host;

return await AppBuilder<ViewSpikeApp>.WithHost(new WebHost(args)).Run();
