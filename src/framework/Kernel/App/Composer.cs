namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;

public sealed class Composer {
    readonly Kernel kernel;
    readonly AppTypes types;
    readonly HostArguments arguments;
    readonly IReadOnlyList<ISettingsProvider> settings;
    readonly List<ICompositionStep> steps = [];

    public Composer(Kernel kernel, AppTypes types, HostArguments arguments, IReadOnlyList<ISettingsProvider> settings) {
        this.kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        this.types = types ?? throw new ArgumentNullException(nameof(types));
        this.arguments = arguments ?? throw new ArgumentNullException(nameof(arguments));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public Composer Then(ICompositionStep step) {
        steps.Add(step ?? throw new ArgumentNullException(nameof(step)));
        return this;
    }

    public Composer Then(IEnumerable<ICompositionStep> more) {
        if (more is null) {
            throw new ArgumentNullException(nameof(more));
        }
        foreach (var step in more) {
            Then(step);
        }
        return this;
    }

    public void Compose(IServiceCollection services) {
        if (services is null) {
            throw new ArgumentNullException(nameof(services));
        }
        new Core(arguments).Install(services, types);
        kernel.Install(services, types);
        var kernelServices = OpenDescriptors.ProjectFacts(services);
        var moduleSettings = new ModuleSettings(settings);
        foreach (var module in types.Modules) {
            module.Install(services, moduleSettings);
        }
        OpenDescriptors.Close(services, types, kernelServices);
        foreach (var step in steps) {
            step.Apply(services, types);
        }
        DefaultLogging.AddIfMissing(services);
    }
}
