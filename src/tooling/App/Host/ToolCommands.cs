namespace Umpire.Cli.Host;

using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Cli.Plugins.Commands.Contracts.Requests;
using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Serialization;
using Umpire.Utility;

public sealed class ToolCommands {
    public const string Help = "help";

    readonly IReadOnlyList<ToolForm> all;

    ToolCommands(IReadOnlyList<ToolForm> all) {
        this.all = all;
    }

    public IReadOnlyList<CommandForm> Forms => [.. all.Select(command => command.Form)];

    public static ToolCommands Of(IReadOnlyList<Type> types) => new(CommandForms.Of(types));

    public CommandForm Select(IReadOnlyList<string> line) => Find(line).Form;

    public Result<object> Request(IReadOnlyList<string> line, IServiceProvider services) {
        var found = Find(line);
        var key = TypeKeys.Of(found.Request, typeof(IRequest), services.GetRequiredService<AppTypes>())[0];
        var serializer = services.GetRequiredService<ISerializer>();
        var read = serializer.FromJson<IRequest>(new Serialized(key, ValuesOf(found.Form, line)));
        if (read.Error is { } error) {
            return error;
        }
        return (object)read.Value;
    }

    public bool CancelsOnSignal(IReadOnlyList<string> line) =>
        all.Count > 0 && Find(line).Request.GetInterfaces()
            .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IChildProcessRequest<>));

    static JsonObject ValuesOf(CommandForm form, IReadOnlyList<string> line) {
        if (form.Words is [Help]) {
            return new JsonObject { ["args"] = Array(line) };
        }
        var input = CommandInput.Parse(form, [.. line.Skip(form.Words.Count)]);
        var values = new JsonObject();
        if (form.TakesName) {
            values["name"] = input.Name;
        }
        foreach (var option in form.Options) {
            var name = KebabCase.ToPascal((option.Names.LastOrDefault(n => n.StartsWith("--", StringComparison.Ordinal))
                ?? option.Names[0]).TrimStart('-'));
            values[name] = option.Many ? Array(input.All(option)) : input.Value(option);
        }
        return values;
    }

    static JsonArray Array(IEnumerable<string> values) => [.. values.Select(value => (JsonNode)value)];

    ToolForm Find(IReadOnlyList<string> line) =>
        all.FirstOrDefault(command => command.Form.Selects(line))
        ?? all.FirstOrDefault(command => command.Form.Words is [Help])
        ?? throw new InvalidOperationException("The tool has no help request.");
}
