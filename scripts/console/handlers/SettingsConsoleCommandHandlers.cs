// 设置命令共享总线名解析与音量格式化，集中在一个文件便于维护。
#pragma warning disable MA0048

using GFramework.Core.Command;
using Bladesmith2048.scripts.console;
using Bladesmith2048.scripts.cqrs.audio.command;
using Bladesmith2048.scripts.cqrs.audio.command.input;
using Bladesmith2048.scripts.cqrs.graphics.command;
using Bladesmith2048.scripts.cqrs.graphics.command.input;
using Bladesmith2048.scripts.cqrs.setting.command;
using Bladesmith2048.scripts.cqrs.setting.command.input;
using Bladesmith2048.scripts.cqrs.setting.query;
using GFramework.Core.Abstractions.Architectures;

namespace Bladesmith2048.scripts.console.handlers;

/// <summary>音频总线参数的合法值与解析。</summary>
public static class AudioBusNames
{
    /// <summary>全部总线参数（小写）。</summary>
    public static readonly string[] All = ["master", "bgm", "sfx"];

    /// <summary>解析总线参数；非法时返回 null。</summary>
    public static string? Resolve(string arg) =>
        arg.ToLowerInvariant() switch
        {
            "master" => "master",
            "bgm" => "bgm",
            "sfx" => "sfx",
            _ => null
        };
}

/// <summary>查看当前设置快照。</summary>
public sealed class SettingsShowConsoleCommandHandler : ConsoleCommandHandler
{
    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        var view = await context.Architecture.SendQueryAsync(new GetCurrentSettingsQuery());
        context.Output.WriteLine($"language={view.Language}");
        context.Output.WriteLine($"display={view.ResolutionWidth}x{view.ResolutionHeight}, fullscreen={view.Fullscreen}");
        context.Output.WriteLine(
            $"volume master={Format(view.MasterVolume)} bgm={Format(view.BgmVolume)} sfx={Format(view.SfxVolume)}");
        return ConsoleCommandResult.Ok();
    }

    private static string Format(float volume) => volume.ToString("F2");
}

/// <summary>调一路音量（0..1）。</summary>
public sealed class SettingsVolumeConsoleCommandHandler : ConsoleCommandHandler
{
    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        if (args.Count != 2)
            return ConsoleCommandResult.Fail("用法: settings volume <master|bgm|sfx> <0..1>");

        var bus = AudioBusNames.Resolve(args[0]);
        if (bus is null)
            return ConsoleCommandResult.Fail($"未知总线: {args[0]}（可选 master/bgm/sfx）");

        if (!float.TryParse(args[1], out var volume) || volume is < 0f or > 1f)
            return ConsoleCommandResult.Fail($"音量必须是 0..1: {args[1]}");

        try
        {
            await context.Architecture.SendCommandAsync(bus switch
            {
                "master" => new ChangeMasterVolumeCommand(
                    new ChangeMasterVolumeCommandInput { Volume = volume }),
                "bgm" => new ChangeBgmVolumeCommand(
                    new ChangeBgmVolumeCommandInput { Volume = volume }),
                _ => new ChangeSfxVolumeCommand(
                    new ChangeSfxVolumeCommandInput { Volume = volume })
            });
            context.Output.WriteLine($"{bus} volume -> {volume:F2}");
            return ConsoleCommandResult.Ok();
        }
        catch (Exception exception)
        {
            return ConsoleCommandResult.Fail(exception.Message);
        }
    }

    public override IReadOnlyList<string> SuggestArguments(
        IArchitectureContext architecture,
        IReadOnlyList<string> args,
        string prefix)
    {
        return args.Count switch
        {
            0 => AudioBusNames.All.Where(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToArray(),
            1 => ["0.5", "0.8", "1.0"],
            _ => []
        };
    }
}

/// <summary>改窗口分辨率。</summary>
public sealed class SettingsResolutionConsoleCommandHandler : ConsoleCommandHandler
{
    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        if (args.Count != 2
            || !int.TryParse(args[0], out var width)
            || !int.TryParse(args[1], out var height)
            || width is < 320 or > 7680
            || height is < 240 or > 4320)
        {
            return ConsoleCommandResult.Fail("用法: settings resolution <宽> <高>（320..7680 × 240..4320）");
        }

        try
        {
            await context.Architecture.SendCommandAsync(new ChangeResolutionCommand(
                new ChangeResolutionCommandInput { Width = width, Height = height }));
            context.Output.WriteLine($"resolution -> {width}x{height}");
            return ConsoleCommandResult.Ok();
        }
        catch (Exception exception)
        {
            return ConsoleCommandResult.Fail(exception.Message);
        }
    }

    public override IReadOnlyList<string> SuggestArguments(
        IArchitectureContext architecture,
        IReadOnlyList<string> args,
        string prefix)
    {
        return args.Count switch
        {
            0 => ["1280", "1600", "1920"],
            1 => ["720", "900", "1080"],
            _ => []
        };
    }
}

/// <summary>切换全屏/窗口。</summary>
public sealed class SettingsFullscreenConsoleCommandHandler : ConsoleCommandHandler
{
    public override ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        if (args.Count > 1)
            return ValueTask.FromResult(ConsoleCommandResult.Fail("用法: settings fullscreen [on|off]"));

        var toggle = args.Count == 0
            ? null
            : args[0] switch
            {
                "on" => true,
                "off" => false,
                _ => (bool?)null
            };

        if (args.Count == 1 && toggle is null)
            return ValueTask.FromResult(ConsoleCommandResult.Fail($"未知参数: {args[0]}（可选 on/off）"));

        return ToggleAsync(context, toggle);
    }

    private async ValueTask<ConsoleCommandResult> ToggleAsync(
        ConsoleCommandContext context,
        bool? toggle)
    {
        try
        {
            var before = (await context.Architecture.SendQueryAsync(new GetCurrentSettingsQuery())).Fullscreen;
            var target = toggle ?? !before;

            await context.Architecture.SendCommandAsync(new ToggleFullscreenCommand(
                new ToggleFullscreenCommandInput { Fullscreen = target }));
            context.Output.WriteLine($"fullscreen -> {target}");
            return ConsoleCommandResult.Ok();
        }
        catch (Exception exception)
        {
            return ConsoleCommandResult.Fail(exception.Message);
        }
    }
}

/// <summary>切换语言（建议列表来自本地化资源目录）。</summary>
public sealed class SettingsLanguageConsoleCommandHandler : ConsoleCommandHandler
{
    /// <summary>支持的语言（与 resource/localization 目录一致）。</summary>
    private static readonly string[] Languages = ["zhs", "eng"];

    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        if (args.Count != 1)
            return ConsoleCommandResult.Fail("用法: settings language <zhs|eng>");

        var language = args[0].ToLowerInvariant();
        if (!Languages.Contains(language))
            return ConsoleCommandResult.Fail($"未知语言: {args[0]}（可选 zhs/eng）");

        try
        {
            await context.Architecture.SendCommandAsync(new ChangeLanguageCommand(
                new ChangeLanguageCommandInput { Language = language }));
            context.Output.WriteLine($"language -> {language}");
            return ConsoleCommandResult.Ok();
        }
        catch (Exception exception)
        {
            return ConsoleCommandResult.Fail(exception.Message);
        }
    }

    public override IReadOnlyList<string> SuggestArguments(
        IArchitectureContext architecture,
        IReadOnlyList<string> args,
        string prefix)
    {
        return args.Count > 0
            ? []
            : Languages.Where(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToArray();
    }
}

/// <summary>恢复默认设置并立即应用。</summary>
public sealed class SettingsResetConsoleCommandHandler : ConsoleCommandHandler
{
    public override ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        if (args.Count != 0)
            return ValueTask.FromResult(ConsoleCommandResult.Fail("用法: settings reset"));

        return RunAsync(context);
    }

    private async ValueTask<ConsoleCommandResult> RunAsync(ConsoleCommandContext context)
    {
        try
        {
            await context.Architecture.SendCommandAsync(new ResetAllSettingsCommand(new EmptyCommandInput()));
            context.Output.WriteLine("settings -> defaults");
            return ConsoleCommandResult.Ok();
        }
        catch (Exception exception)
        {
            return ConsoleCommandResult.Fail(exception.Message);
        }
    }
}

/// <summary>把当前设置写回存储。</summary>
public sealed class SettingsSaveConsoleCommandHandler : ConsoleCommandHandler
{
    public override ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        if (args.Count != 0)
            return ValueTask.FromResult(ConsoleCommandResult.Fail("用法: settings save"));

        return RunAsync(context);
    }

    private async ValueTask<ConsoleCommandResult> RunAsync(ConsoleCommandContext context)
    {
        try
        {
            await context.Architecture.SendCommandAsync(new SaveSettingsCommand());
            context.Output.WriteLine("settings saved");
            return ConsoleCommandResult.Ok();
        }
        catch (Exception exception)
        {
            return ConsoleCommandResult.Fail(exception.Message);
        }
    }
}

#pragma warning restore MA0048
