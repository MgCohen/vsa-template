using Umpire.Hosts.Web;
using Umpire.Kernels;
using SampleApp.Host;

return await AppBuilder<SampleAppApp>.WithHost(new WebHost(args)).Run();
