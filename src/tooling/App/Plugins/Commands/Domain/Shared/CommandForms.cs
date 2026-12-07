namespace Umpire.Cli.Plugins.Commands.Domain.Shared;

using System.Reflection;
using Umpire.Cli.Plugins.Commands.Contracts.Requests;

public static class CommandForms {
    public static IReadOnlyList<ToolForm> Of(IEnumerable<Type> types) =>
        [.. types.Where(IsToolRequest)
            .Select(type => new ToolForm(type, FormOf(type)))
            .OrderBy(form => form.Form.Order)];

    static CommandForm FormOf(Type request) =>
        (CommandForm)request.GetProperty("Form", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;

    static bool IsToolRequest(Type type) =>
        !type.IsAbstract && !type.ContainsGenericParameters
        && type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IToolRequest<,>));
}
