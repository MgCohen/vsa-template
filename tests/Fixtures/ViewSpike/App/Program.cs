using Umpire.Hosts.Web;
using Umpire.Kernels;
using ViewKit.Views;
using ViewSpike.Host;

return await AppBuilder<ViewSpikeApp>.WithHost(new WebHost(args)).WithViewKit().Run();
