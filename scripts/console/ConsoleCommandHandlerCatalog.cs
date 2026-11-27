using Bladesmith2048.scripts.console.handlers;

namespace Bladesmith2048.scripts.console;

/// <summary>
///     YAML handler id 与 C# 实现的唯一映射表；新增 YAML 命令时必须在这里补 handler。
/// </summary>
internal static class ConsoleCommandHandlerCatalog
{
    /// <summary>创建一份新的 handler 映射。</summary>
    public static IReadOnlyDictionary<string, ConsoleCommandHandler> Create() =>
        new Dictionary<string, ConsoleCommandHandler>(StringComparer.Ordinal)
        {
            ["builtin.help"] = new HelpConsoleCommandHandler(),
            ["builtin.clear"] = new ClearConsoleCommandHandler(),
            ["builtin.echo"] = new EchoConsoleCommandHandler(),
            ["chessboard.rules.list"] = new RulesListConsoleCommandHandler(),
            ["chessboard.rules.current"] = new RulesCurrentConsoleCommandHandler(),
            ["chessboard.rules.set"] = new RulesSetConsoleCommandHandler(),
            ["chessboard.new"] = new NewConsoleCommandHandler(),
            ["chessboard.move"] = new MoveConsoleCommandHandler(),
            ["chessboard.cells"] = new CellsConsoleCommandHandler(),
            ["settings.show"] = new SettingsShowConsoleCommandHandler(),
            ["settings.volume"] = new SettingsVolumeConsoleCommandHandler(),
            ["settings.resolution"] = new SettingsResolutionConsoleCommandHandler(),
            ["settings.fullscreen"] = new SettingsFullscreenConsoleCommandHandler(),
            ["settings.language"] = new SettingsLanguageConsoleCommandHandler(),
            ["settings.reset"] = new SettingsResetConsoleCommandHandler(),
            ["settings.save"] = new SettingsSaveConsoleCommandHandler()
        };

    /// <summary>当前已注册的 handler id。</summary>
    public static IReadOnlyCollection<string> Ids => Create().Keys.ToArray();
}
