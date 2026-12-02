using Umpire.Cli;
using Umpire.Cli.Host;
using Umpire.Kernels;

return await AppBuilder<UmpireTool>
    .WithHost(new ToolHost(args))
    .WithModules(ToolModules.All())
    .WithSettings(new NoSettings())
    .Run();
