namespace Umpire.Vsa.Views;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

sealed class WebNavigator(NavigationManager navigation) : INavigator {
    public void GoTo(string path) => navigation.NavigateTo(path);
}
