namespace Umpire.Hosts.Web;

using System.Reflection;
using Microsoft.AspNetCore.Http;
using Umpire.Messages.Contracts;

static class HttpEffect {
    internal const string WrongMethodCode = "request.wrong_method";
    const string EffectMember = "Effect";
    const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    internal static string MethodOf(Type request) =>
        EffectOf(request) is Effect effect
            ? effect switch {
                Effect.Read => HttpMethods.Get,
                Effect.Delete => HttpMethods.Delete,
                _ => HttpMethods.Post,
            }
            : HttpMethods.Post;

    internal static Error? Admit(string method, Type request) {
        var expected = MethodOf(request);
        return HttpMethods.Equals(method, expected)
            ? null
            : new Error(WrongMethodCode, $"Send {request.Name} with {expected}, not {method}.");
    }

    static object? EffectOf(Type request) =>
        request.GetProperty(EffectMember, Statics)?.GetValue(null)
        ?? request.GetField(EffectMember, Statics)?.GetValue(null);
}
