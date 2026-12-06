namespace Umpire.Hosts.Web;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;

public sealed class ViewRouter<TLayout> : ComponentBase where TLayout : PageLayout {
    const string FirstHeading = "h1";

    protected override void BuildRenderTree(RenderTreeBuilder builder) {
        builder.OpenComponent<Router>(0);
        builder.AddComponentParameter(1, nameof(Router.AppAssembly), typeof(TLayout).Assembly);
        builder.AddComponentParameter(2, nameof(Router.Found), (RenderFragment<RouteData>)Found);
        builder.CloseComponent();
    }

    static RenderFragment Found(RouteData route) => builder => {
        builder.OpenComponent<RouteView>(0);
        builder.AddComponentParameter(1, nameof(RouteView.RouteData), route);
        builder.AddComponentParameter(2, nameof(RouteView.DefaultLayout), typeof(TLayout));
        builder.CloseComponent();
        builder.OpenComponent<FocusOnNavigate>(3);
        builder.AddComponentParameter(4, nameof(FocusOnNavigate.RouteData), route);
        builder.AddComponentParameter(5, nameof(FocusOnNavigate.Selector), FirstHeading);
        builder.CloseComponent();
    };
}
