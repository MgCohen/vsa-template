namespace Umpire.Cli.Host;

using System.Reflection;
using Umpire.Cli.Plugins.Commands.Contracts.Requests;
using Umpire.Cli.Plugins.Commands.Domain.Shared;

public sealed class ToolCommands {
    public const string Help = "help";

    readonly IReadOnlyList<ToolCommand> all;

    ToolCommands(IReadOnlyList<ToolCommand> all) {
        this.all = all;
    }

    public IReadOnlyList<CommandForm> Forms => [.. all.Select(command => command.Form)];

    public static ToolCommands Of(IReadOnlyList<Type> requests) =>
        new([.. requests.Where(IsToolRequest).Select(ToolCommand.Of).OrderBy(command => command.Form.Order)]);

    public CommandForm Select(IReadOnlyList<string> line) => Find(line).Form;

    public object Request(IReadOnlyList<string> line) => Find(line).Create(new ToolCall(line, Forms));

    public bool CancelsOnSignal(IReadOnlyList<string> line) =>
        all.Count > 0 && Find(line).Request.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IChildProcessRequest<>));

    static bool IsToolRequest(Type type) =>
        !type.IsAbstract && !type.ContainsGenericParameters && type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IToolRequest<,>));

    ToolCommand Find(IReadOnlyList<string> line) =>
        all.FirstOrDefault(command => command.Form.Selects(line))
        ?? all.FirstOrDefault(command => command.Form.Words is [Help])
        ?? throw new InvalidOperationException("The tool has no help request.");

    sealed record ToolCommand(Type Request, CommandForm Form, Func<ToolCall, object> Create) {
        public static ToolCommand Of(Type request) {
            var map = request.GetInterfaceMap(request.GetInterfaces()
                .First(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IToolRequest<,>)));
            var form = Target(map, "get_Form").CreateDelegate<Func<CommandForm>>();
            var from = Target(map, "From").CreateDelegate<Func<ToolCall, object>>();
            return new(request, form(), from);
        }

        static MethodInfo Target(InterfaceMapping map, string name) =>
            map.TargetMethods[Array.FindIndex(map.InterfaceMethods, m => m.Name == name)];
    }
}
