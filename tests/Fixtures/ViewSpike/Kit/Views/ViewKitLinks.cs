namespace ViewKit.Views;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using ViewKit.Presenters;

public static class ViewKitLinks {
    public static AppBuilder<TApp> WithViewKit<TApp>(this AppBuilder<TApp> builder) where TApp : App =>
        builder.WithServices(services => services.AddScoped<INavigator, WebNavigator>());
}
