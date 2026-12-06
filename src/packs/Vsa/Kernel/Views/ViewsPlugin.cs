namespace Umpire.Vsa.Views;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Composition;
using Umpire.Vsa.Presenters;

public sealed class ViewsPlugin : Plugin {
    protected override void Configure(IServiceCollection services) =>
        services.AddScoped<INavigator, WebNavigator>();
}
