using System;
using System.IO;
using Bladesmith2048.scripts.console;
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

namespace Bladesmith2048.Tests;

/// <summary>控制台命令 YAML 配置与生成类型测试。</summary>
public class ConsoleCommandConfigTests
{
    [Fact]
    public void 加载_全部命令条目()
    {
        var table = LoadRegistry().GetConsoleCommandTable();

        Assert.Equal(16, table.Count);
        Assert.True(table.ContainsKey("builtin.help"));
        Assert.True(table.ContainsKey("builtin.clear"));
        Assert.True(table.ContainsKey("builtin.echo"));
        Assert.True(table.ContainsKey("chessboard.rules.list"));
        Assert.True(table.ContainsKey("chessboard.rules.current"));
        Assert.True(table.ContainsKey("chessboard.rules.set"));
        Assert.True(table.ContainsKey("chessboard.new"));
        Assert.True(table.ContainsKey("chessboard.move"));
        Assert.True(table.ContainsKey("chessboard.cells"));
        Assert.True(table.ContainsKey("settings.show"));
        Assert.True(table.ContainsKey("settings.volume"));
        Assert.True(table.ContainsKey("settings.resolution"));
        Assert.True(table.ContainsKey("settings.fullscreen"));
        Assert.True(table.ContainsKey("settings.language"));
        Assert.True(table.ContainsKey("settings.reset"));
        Assert.True(table.ContainsKey("settings.save"));
    }

    [Fact]
    public void 字段解析_路径别名与handler正确()
    {
        var command = LoadRegistry().GetConsoleCommandTable().Get("chessboard.rules.set");

        Assert.Equal("rules set", command.Name);
        Assert.Equal("rules switch", command.Aliases);
        Assert.Equal("chessboard.rules.set", command.Handler);
        Assert.Equal("chessboard", command.Category);
        Assert.True(command.DevOnly);
        Assert.Equal(12, command.Order);
    }

    [Fact]
    public void 所有handler_都能在catalog中找到()
    {
        var table = LoadRegistry().GetConsoleCommandTable();

        foreach (var command in table.All())
            Assert.Contains(command.Handler, ConsoleCommandHandlerCatalog.Ids);
    }

    [Fact]
    public void 生成元数据_表名与路径正确()
    {
        Assert.Equal("console_command", ConsoleCommandConfigBindings.Metadata.TableName);
        Assert.Equal("config/console/commands", ConsoleCommandConfigBindings.Metadata.ConfigRelativePath);
        Assert.EndsWith("console_command.schema.json",
            ConsoleCommandConfigBindings.Metadata.SchemaRelativePath, StringComparison.Ordinal);
    }

    private static ConfigRegistry LoadRegistry()
    {
        var root = Path.Combine(FindRepoRoot(), "resource");
        var registry = new ConfigRegistry();
        var loader = new YamlConfigLoader(root)
            .RegisterTable<string, ConsoleCommandConfig>(
                ConsoleCommandConfigBindings.Metadata.TableName,
                ConsoleCommandConfigBindings.Metadata.ConfigRelativePath,
                ConsoleCommandConfigBindings.Metadata.SchemaRelativePath,
                static config => config.Id,
                StringComparer.Ordinal);

        loader.LoadAsync(registry).GetAwaiter().GetResult();
        return registry;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is { Parent: not null })
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "resource", "schemas")))
                return dir.FullName;

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("resource/schemas 目录未找到（仓库根）");
    }
}
