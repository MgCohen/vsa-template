namespace ViewKit.Views;

using Microsoft.AspNetCore.Components;
using ViewKit.Presenters;

sealed class WebNavigator(NavigationManager navigation) : INavigator {
    public void GoTo(string path) => navigation.NavigateTo(path);
}
