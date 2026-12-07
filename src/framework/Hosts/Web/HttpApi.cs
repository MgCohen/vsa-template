namespace Umpire.Hosts.Web;

using Microsoft.AspNetCore.Builder;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Serialization;

static class HttpApi {
    internal const string NameKey = "name";

    static readonly string[] Methods = [HttpMethods.Get, HttpMethods.Post, HttpMethods.Delete];

    internal static void Map(WebApplication app, string pattern) =>
        app.MapMethods(pattern, Methods, (Func<HttpContext, Task<IResult>>)Handle);

    static async Task<IResult> Handle(HttpContext http) {
        var name = http.Request.RouteValues.TryGetValue(NameKey, out var route) ? route?.ToString() ?? "" : "";
        JsonObject values;
        try {
            values = await HttpValues.Read(http.Request, http.RequestAborted);
        } catch (Exception e) when (HttpValues.IsReadError(e)) {
            return Results.Problem(title: "request.not_valid", detail: e.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        var serializer = http.RequestServices.GetRequiredService<ISerializer>();
        var type = serializer.Find<IRequest>(name);
        var types = http.RequestServices.GetRequiredService<AppTypes>();
        if (type.Error is null && !MessageScan.IsHandled(types, type.Value)) {
            return Problem(new Error("request.not_found", $"The app has no handler for the request '{name}'."));
        }
        if ((type.Error ?? Admit(http, type.Value)) is { } refused) {
            return Problem(refused);
        }
        var request = serializer.FromJson<IRequest>(new Serialized(name, values));
        if (request.Error is { } notValid) {
            return Problem(notValid);
        }
        var bus = http.RequestServices.GetRequiredService<Bus>();
        var result = await bus.PublishObject(request.Value, http.RequestAborted);
        return result.Error is { } error ? Problem(error) : Results.Ok(result.Value);
    }

    static Error? Admit(HttpContext http, Type request) {
        var refused = HttpEffect.Admit(http.Request.Method, request);
        if (refused is not null) {
            http.Response.Headers.Allow = HttpEffect.MethodOf(request);
        }
        return refused;
    }

    static IResult Problem(Error error) {
        var status = error.Code == HttpEffect.WrongMethodCode ? StatusCodes.Status405MethodNotAllowed
            : error.Code.EndsWith(".not_found", StringComparison.Ordinal) ? StatusCodes.Status404NotFound
            : StatusCodes.Status400BadRequest;
        return Results.Problem(title: error.Code, detail: error.Message, statusCode: status);
    }
}
