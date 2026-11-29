namespace Umpire.Messages.Handlers;

using Umpire.Config;

public sealed record MessageChecks {
    public const string NoHandlerKey = "umpire.messages.no_handler";
    public const string OnlyDefaultKey = "umpire.messages.only_default";

    public MessageCheckLevel NoHandler { get; init; } = MessageCheckLevel.Warning;
    public MessageCheckLevel OnlyDefault { get; init; } = MessageCheckLevel.Info;

    public static MessageChecks From(UmpireConfig config) {
        if (config is null) {
            throw new ArgumentNullException(nameof(config));
        }
        var defaults = new MessageChecks();
        return new MessageChecks {
            NoHandler = LevelOf(config, NoHandlerKey, defaults.NoHandler),
            OnlyDefault = LevelOf(config, OnlyDefaultKey, defaults.OnlyDefault),
        };
    }

    static MessageCheckLevel LevelOf(UmpireConfig config, string key, MessageCheckLevel fallback) =>
        config.Value(key) switch {
            null => fallback,
            var text when Enum.TryParse<MessageCheckLevel>(text, ignoreCase: true, out var level)
                && Enum.IsDefined(typeof(MessageCheckLevel), level) => level,
            var text => throw new InvalidOperationException(
                $"{key} = \"{text}\" in {UmpireConfig.FileName} is not a check level. Use off, info, warning or error."),
        };
}
