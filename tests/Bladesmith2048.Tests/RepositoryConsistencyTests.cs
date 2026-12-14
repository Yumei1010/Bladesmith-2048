using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Bladesmith2048.scripts.console;
using GFramework.Core.Abstractions.Command;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Abstractions.Model;
using GFramework.Core.Abstractions.State;
using GFramework.Core.Abstractions.Systems;
using GFramework.Core.Abstractions.Utility;
using GFramework.Core.Model;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.UI;

namespace Bladesmith2048.Tests;

/// <summary>
///     仓库一致性自检：守护规范、配置与本地化数据不随时间漂移。
///     不依赖 Godot 运行时，纯反射 + 文件系统检查。
/// </summary>
public class RepositoryConsistencyTests
{
    private static readonly Assembly TemplateAssembly = typeof(global::Bladesmith2048.global.GameEntryPoint).Assembly;

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is { Parent: not null })
        {
            // 用 project.godot 而不是 csproj 识别仓库根：csproj 名字会被
            // tools/rename-project.ps1 改掉，硬编码项目名会让守卫在改名后直接抛异常
            if (Directory.Exists(Path.Combine(dir.FullName, "resource", "schemas")) &&
                File.Exists(Path.Combine(dir.FullName, "project.godot")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("仓库根目录未找到");
    }

    // ── 规范守护 ──────────────────────────────────────────────

    [Fact]
    public void 命令类_必须全部为_sealed()
    {
        var commandTypes = TemplateAssembly.GetTypes()
            .Where(static t => t is { IsClass: true, IsAbstract: false, IsInterface: false })
            .Where(static t => typeof(ICommand).IsAssignableFrom(t) ||
                               typeof(IAsyncCommand).IsAssignableFrom(t) ||
                               t.GetInterfaces().Any(static i =>
                                   i.IsGenericType &&
                                   (i.GetGenericTypeDefinition() == typeof(ICommand<>) ||
                                    i.GetGenericTypeDefinition() == typeof(IAsyncCommand<>))))
            .ToArray();

        Assert.NotEmpty(commandTypes);
        Assert.All(commandTypes, static t => Assert.True(t.IsSealed, $"命令类 {t.Name} 必须声明为 sealed"));
    }

    [Fact]
    public void 命令输入类_必须为_class_禁止_struct()
    {
        // 先按接口挑出所有命令输入，再断言它们不是值类型：
        // 若沿用 IsClass 预筛，struct 会先被过滤掉，这条守卫就永远是绿的
        var inputTypes = TemplateAssembly.GetTypes()
            .Where(static t => !t.IsAbstract && !t.IsInterface)
            .Where(static t => typeof(global::GFramework.Cqrs.Abstractions.Cqrs.Command.ICommandInput).IsAssignableFrom(t))
            .ToArray();

        Assert.NotEmpty(inputTypes);
        Assert.All(inputTypes, static t =>
        {
            Assert.False(t.IsValueType, $"命令输入 {t.Name} 禁止用 struct");
            Assert.True(t.IsSealed, $"命令输入 {t.Name} 必须声明为 sealed");
        });
    }

    [Fact]
    public void 事件类_必须全部为_sealed()
    {
        // 事件位于 scripts/cqrs/<domain>/events/（命名空间 ...cqrs.<domain>.events）
        var eventTypes = TemplateAssembly.GetTypes()
            .Where(static t => t is { IsClass: true, IsAbstract: false, IsPublic: true })
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.Contains(".cqrs.", StringComparison.Ordinal) &&
                               t.Namespace.EndsWith(".events", StringComparison.Ordinal))
            .ToArray();

        // 基线里没有事件类（事件随演示域一并移除），因此不能断言非空：
        // 新项目新增事件后，循环仍会强制它们 sealed
        Assert.All(eventTypes, static t => Assert.True(t.IsSealed, $"事件类 {t.Name} 必须声明为 sealed"));
    }

    [Fact]
    public void 查询类与查询输入_必须全部为_sealed_class()
    {
        var queryTypes = TemplateAssembly.GetTypes()
            .Where(static t => !t.IsAbstract && !t.IsInterface)
            .Where(IsQueryOrQueryInputType)
            .ToArray();

        Assert.NotEmpty(queryTypes);
        Assert.All(queryTypes, static t =>
        {
            Assert.False(t.IsValueType, $"查询或查询输入 {t.Name} 禁止用 struct");
            Assert.True(t.IsSealed, $"查询或查询输入 {t.Name} 必须声明为 sealed");
        });
    }

    [Fact]
    public void 共享事件_禁止暴露可变集合属性()
    {
        var eventTypes = TemplateAssembly.GetTypes()
            .Where(static t => t is { IsClass: true, IsAbstract: false, IsPublic: true })
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.Contains(".cqrs.", StringComparison.Ordinal) &&
                               t.Namespace.EndsWith(".events", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(eventTypes);

        var violations = new List<string>();
        var visited = new HashSet<Type>();
        foreach (var eventType in eventTypes)
        {
            CollectMutableEventProperties(eventType, eventType.Name, visited, violations);
        }

        Assert.True(violations.Count == 0,
            $"共享事件及其内嵌视图禁止暴露可变集合（T[] / List<T> / Dictionary<,>）：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void 领域算法目录_不继承AbstractSystem_无System后缀_零引用Godot与Model()
    {
        var domainTypes = TemplateAssembly.GetTypes()
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.StartsWith("Bladesmith2048.scripts.domain", StringComparison.Ordinal))
            .Where(static t => !t.Name.StartsWith("<", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(domainTypes);

        var violations = new List<string>();
        foreach (var type in domainTypes)
        {
            if (typeof(ISystem).IsAssignableFrom(type))
            {
                violations.Add($"{type.FullName}: 禁止继承 AbstractSystem / ISystem");
            }

            if (type.Name.EndsWith("System", StringComparison.Ordinal))
            {
                violations.Add($"{type.FullName}: 非 System 领域类型禁止以 System 结尾");
            }

            foreach (var referenced in EnumerateReferencedTypes(type))
            {
                if (IsGodotType(referenced))
                {
                    violations.Add($"{type.FullName}: 领域算法禁止引用 Godot 类型 {referenced.FullName}");
                }

                if (typeof(IModel).IsAssignableFrom(referenced))
                {
                    violations.Add($"{type.FullName}: 领域算法禁止引用 Model 类型 {referenced.FullName}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"scripts/domain 必须保持纯领域算法边界：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void Model子类_禁止持有Godot节点_System_Command或EventBus()
    {
        var modelTypes = TemplateAssembly.GetTypes()
            .Where(static t => t is { IsClass: true, IsAbstract: false })
            .Where(static t => typeof(AbstractModel).IsAssignableFrom(t))
            .ToArray();

        Assert.NotEmpty(modelTypes);

        var violations = new List<string>();
        foreach (var modelType in modelTypes)
        {
            foreach (var referenced in EnumerateMemberTypes(modelType))
            {
                if (typeof(global::Godot.Node).IsAssignableFrom(referenced) || IsGodotType(referenced))
                {
                    violations.Add($"{modelType.FullName}: Model 禁止持有 Godot 类型 {referenced.FullName}");
                }

                if (typeof(ISystem).IsAssignableFrom(referenced))
                {
                    violations.Add($"{modelType.FullName}: Model 禁止持有 System 类型 {referenced.FullName}");
                }

                if (IsCommandType(referenced))
                {
                    violations.Add($"{modelType.FullName}: Model 禁止持有 Command 类型 {referenced.FullName}");
                }

                if (typeof(IEventBus).IsAssignableFrom(referenced))
                {
                    violations.Add($"{modelType.FullName}: Model 禁止持有 EventBus 类型 {referenced.FullName}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"AbstractModel 子类不得反向依赖引擎节点/System/Command/EventBus：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void 业务System_禁止通过字段或属性直接引用其他业务System()
    {
        var systemTypes = TemplateAssembly.GetTypes()
            .Where(static t => t is { IsClass: true, IsAbstract: false })
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.StartsWith("Bladesmith2048.scripts.system", StringComparison.Ordinal))
            .Where(static t => typeof(ISystem).IsAssignableFrom(t))
            .ToArray();

        Assert.NotEmpty(systemTypes);

        var violations = new List<string>();
        foreach (var systemType in systemTypes)
        {
            foreach (var referenced in EnumerateMemberTypes(systemType))
            {
                if (referenced != systemType &&
                    typeof(ISystem).IsAssignableFrom(referenced) &&
                    referenced.Namespace is not null &&
                    referenced.Namespace.StartsWith("Bladesmith2048.scripts.system", StringComparison.Ordinal))
                {
                    violations.Add($"{systemType.FullName}: 禁止直接引用同层业务 System {referenced.FullName}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"业务 System 间必须经由 CQRS 或共享领域算法协作：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void Ui层_禁止直接引用Model或业务System()
    {
        var allowedInfraInterfaces = new HashSet<Type>
        {
            typeof(IUiRouter),
            typeof(ISceneRouter),
            typeof(ILocalizationManager),
            typeof(ISettingsSystem),
            typeof(IConsoleCommandService),
            typeof(IStateMachineSystem)
        };

        var uiTypes = TemplateAssembly.GetTypes()
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.StartsWith("Bladesmith2048.scripts.ui", StringComparison.Ordinal))
            .Where(static t => !t.Name.StartsWith("<", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(uiTypes);

        var violations = new List<string>();
        foreach (var uiType in uiTypes)
        {
            foreach (var referenced in EnumerateReferencedTypes(uiType))
            {
                if (typeof(IModel).IsAssignableFrom(referenced))
                {
                    violations.Add($"{uiType.FullName}: UI 层禁止直接引用 Model {referenced.FullName}");
                }

                if (typeof(ISystem).IsAssignableFrom(referenced) && !allowedInfraInterfaces.Contains(referenced))
                {
                    violations.Add($"{uiType.FullName}: UI 层禁止直接引用非白名单 System {referenced.FullName}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"UI 层仅允许经由 CQRS/事件与 L6 基础设施白名单接口交互：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void Ui层_禁止声明自定义CLR事件()
    {
        var uiTypes = TemplateAssembly.GetTypes()
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.StartsWith("Bladesmith2048.scripts.ui", StringComparison.Ordinal))
            .Where(static t => !t.Name.StartsWith("<", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(uiTypes);

        var violations = new List<string>();
        const BindingFlags declaredFlags = BindingFlags.DeclaredOnly | BindingFlags.Instance |
                                           BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        foreach (var uiType in uiTypes)
        {
            foreach (var evt in uiType.GetEvents(declaredFlags))
            {
                // Godot [Signal] 生成的桥接事件其委托带有 SignalAttribute，不属于自定义 CLR event
                if (evt.EventHandlerType?.GetCustomAttribute<global::Godot.SignalAttribute>() is not null)
                {
                    continue;
                }

                violations.Add($"{uiType.FullName}.{evt.Name}");
            }
        }

        Assert.True(violations.Count == 0,
            $"UI 层禁止声明自定义 CLR event（跨页/跨层请走框架事件总线，纯父子局部交互请用 Godot [Signal]）：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    private static bool IsCommandType(Type type) =>
        typeof(ICommand).IsAssignableFrom(type) ||
        typeof(IAsyncCommand).IsAssignableFrom(type) ||
        type.GetInterfaces().Any(static i =>
            i.IsGenericType &&
            (i.GetGenericTypeDefinition() == typeof(ICommand<>) ||
             i.GetGenericTypeDefinition() == typeof(IAsyncCommand<>)));

    private static bool IsQueryOrQueryInputType(Type type) =>
        typeof(global::GFramework.Cqrs.Abstractions.Cqrs.Query.IQueryInput).IsAssignableFrom(type) ||
        type.GetInterfaces().Any(static i =>
            i.IsGenericType &&
            (i.GetGenericTypeDefinition() == typeof(global::GFramework.Core.Abstractions.Query.IQuery<>) ||
             i.GetGenericTypeDefinition() == typeof(global::GFramework.Core.Abstractions.Query.IAsyncQuery<>) ||
             i.GetGenericTypeDefinition() == typeof(global::GFramework.Cqrs.Abstractions.Cqrs.Query.IQuery<>) ||
             i.GetGenericTypeDefinition() == typeof(global::GFramework.Cqrs.Abstractions.Cqrs.Query.IStreamQuery<>)));

    private static bool IsGodotType(Type type) =>
        type.Namespace is not null &&
        (string.Equals(type.Namespace, "Godot", StringComparison.Ordinal) ||
         type.Namespace.StartsWith("Godot.", StringComparison.Ordinal));

    private static void CollectMutableEventProperties(
        Type type,
        string path,
        HashSet<Type> visited,
        List<string> violations)
    {
        if (!visited.Add(type))
        {
            return;
        }

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var propType = prop.PropertyType;
            var propPath = $"{path}.{prop.Name}";
            if (IsMutableCollectionType(propType))
            {
                violations.Add($"{propPath}: 可变集合类型 {propType.Name}");
                continue;
            }

            if (propType.Namespace is not null &&
                propType.Namespace.StartsWith("Bladesmith2048.scripts.cqrs", StringComparison.Ordinal))
            {
                CollectMutableEventProperties(propType, propPath, visited, violations);
            }
        }
    }

    private static bool IsMutableCollectionType(Type type)
    {
        if (type.IsArray)
        {
            return true;
        }

        if (!type.IsGenericType)
        {
            return false;
        }

        var genericDef = type.GetGenericTypeDefinition();
        return genericDef == typeof(List<>) || genericDef == typeof(Dictionary<,>);
    }

    private static IEnumerable<Type> EnumerateMemberTypes(Type type)
    {
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance |
                                   BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        foreach (var field in type.GetFields(flags))
        {
            foreach (var t in UnwrapTypeTree(field.FieldType))
            {
                yield return t;
            }
        }

        foreach (var prop in type.GetProperties(flags))
        {
            foreach (var t in UnwrapTypeTree(prop.PropertyType))
            {
                yield return t;
            }
        }
    }

    private static IEnumerable<Type> EnumerateReferencedTypes(Type type)
    {
        foreach (var t in EnumerateMemberTypes(type))
        {
            yield return t;
        }

        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance |
                                   BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (var method in type.GetMethods(flags))
        {
            foreach (var t in UnwrapTypeTree(method.ReturnType))
            {
                yield return t;
            }

            foreach (var param in method.GetParameters())
            {
                foreach (var t in UnwrapTypeTree(param.ParameterType))
                {
                    yield return t;
                }
            }

            if (method.GetMethodBody() is { } body)
            {
                foreach (var local in body.LocalVariables)
                {
                    foreach (var t in UnwrapTypeTree(local.LocalType))
                    {
                        yield return t;
                    }
                }
            }
        }

        // 同时扫编译器生成的异步状态机/闭包嵌套类型，防止局部 GetModel<T>() / GetSystem<T>() 绕过成员检查
        foreach (var nested in type.GetNestedTypes(BindingFlags.NonPublic))
        {
            foreach (var t in EnumerateMemberTypes(nested))
            {
                yield return t;
            }
        }
    }

    private static IEnumerable<Type> UnwrapTypeTree(Type? type)
    {
        if (type is null)
        {
            yield break;
        }

        yield return type;

        if (type.HasElementType)
        {
            foreach (var inner in UnwrapTypeTree(type.GetElementType()))
            {
                yield return inner;
            }
        }

        if (type.IsGenericType)
        {
            foreach (var arg in type.GetGenericArguments())
            {
                foreach (var inner in UnwrapTypeTree(arg))
                {
                    yield return inner;
                }
            }
        }
    }

    [Fact]
    public void 语法糖注入_必须调用对应生成方法()
    {
        var root = FindRepoRoot();
        var checks = new (string Attribute, string Method)[]
        {
            ("GetNode", "__InjectGetNodes_Generated()"),
            ("BindNodeSignal", "__BindNodeSignals_Generated()"),
            ("GetSystem", "__InjectContextBindings_Generated()"),
            ("GetModel", "__InjectContextBindings_Generated()"),
            ("GetUtility", "__InjectContextBindings_Generated()")
        };

        var groups = new[] { "scripts", "global" }
            .Select(dir => Path.Combine(root, dir))
            .Where(Directory.Exists)
            .SelectMany(dir => Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .GroupBy(path =>
            {
                var name = Path.GetFileName(path);
                return new { Dir = Path.GetDirectoryName(path), Class = name[..name.IndexOf('.')] };
            });

        var violations = new List<string>();
        foreach (var group in groups)
        {
            // 去掉注释行，避免文档示例里的特性被当成真实用法
            var text = string.Join('\n', group.Select(path => string.Join('\n',
                File.ReadAllLines(path).Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)))));

            foreach (var (attribute, method) in checks)
            {
                var used = text.Contains($"[{attribute}]", StringComparison.Ordinal) ||
                           text.Contains($"[{attribute}(", StringComparison.Ordinal);
                if (used && !text.Contains(method, StringComparison.Ordinal))
                {
                    violations.Add($"{group.Key.Class}: 使用了 [{attribute}] 却未调用 {method}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"以下类漏调生成方法，注入字段会是 null：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void 系统目录_只允许_ISystem_实现()
    {
        // scripts/system/<domain>/ 只放 GFramework 系统；值类型与领域模型放 scripts/model/<domain>/
        var offenders = TemplateAssembly.GetTypes()
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.StartsWith("Bladesmith2048.scripts.system", StringComparison.Ordinal))
            .Where(static t => t is { IsClass: true, IsAbstract: false, IsPublic: true })
            .Where(static t => !typeof(global::GFramework.Core.Abstractions.Systems.ISystem).IsAssignableFrom(t))
            .Select(static t => t.FullName!)
            .ToArray();

        Assert.True(offenders.Length == 0,
            $"scripts/system 下只允许 ISystem 实现，以下类型应移到 scripts/model 或 scripts/entities：{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    [Fact]
    public void 执行门目录_只允许_sealed_IUtility_且以Gate结尾()
    {
        var gateTypes = TemplateAssembly.GetTypes()
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.StartsWith("Bladesmith2048.scripts.gate", StringComparison.Ordinal))
            .Where(static t => !t.Name.StartsWith("<", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(gateTypes);
        Assert.All(gateTypes, static t =>
        {
            Assert.True(t is { IsClass: true, IsAbstract: false, IsSealed: true },
                $"执行门 {t.FullName} 必须为 sealed class");
            Assert.True(typeof(IUtility).IsAssignableFrom(t),
                $"scripts/gate 下仅允许 IUtility 执行门，禁止放入非 Utility 类型 {t.FullName}");
            Assert.False(typeof(ISystem).IsAssignableFrom(t) || typeof(IModel).IsAssignableFrom(t),
                $"执行门 {t.FullName} 不得实现 ISystem 或 IModel");
            Assert.EndsWith("Gate", t.Name, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void 模型目录_只允许_IModel_与配对Memento()
    {
        var modelDirTypes = TemplateAssembly.GetTypes()
            .Where(static t => t.Namespace is not null &&
                               t.Namespace.StartsWith("Bladesmith2048.scripts.model", StringComparison.Ordinal))
            .Where(static t => !t.Name.StartsWith("<", StringComparison.Ordinal))
            .Where(static t => t.DeclaringType is null)
            .ToArray();

        Assert.NotEmpty(modelDirTypes);

        var offenders = modelDirTypes
            .Where(static t => !typeof(IModel).IsAssignableFrom(t) &&
                               !t.Name.EndsWith("Memento", StringComparison.Ordinal))
            .Select(static t => t.FullName!)
            .ToArray();

        Assert.True(offenders.Length == 0,
            $"scripts/model 下只允许 IModel 及其配对 Memento（纯领域值对象放 scripts/domain，配置目录放 scripts/data，执行门放 scripts/gate）：{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    [Fact]
    public void 命名空间_必须与目录一致()
    {
        var root = FindRepoRoot();
        var violations = new List<string>();

        foreach (var (dir, prefix) in new[]
                 {
                     (Path.Combine(root, "scripts"), "Bladesmith2048.scripts"),
                     (Path.Combine(root, "global"), "Bladesmith2048.global")
                 })
        {
            foreach (var path in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
            {
                if (path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
                {
                    continue;
                }

                var declaration = File.ReadLines(path)
                    .Select(static line => line.Trim())
                    .FirstOrDefault(static line => line.StartsWith("namespace ", StringComparison.Ordinal));
                if (declaration is null)
                {
                    continue; // GlobalUsings.cs 没有命名空间
                }

                // 关键字目录用 @ 转义（如 event/ → namespace ...@event），比较前去掉转义符
                var actual = declaration["namespace ".Length..].TrimEnd(';').Trim();
                var relativeDir = Path.GetRelativePath(root, Path.GetDirectoryName(path)!);
                var segments = relativeDir.Split(Path.DirectorySeparatorChar);
                var expected = prefix + (segments.Length > 1 ? "." + string.Join('.', segments.Skip(1)) : string.Empty);
                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                {
                    violations.Add($"{relativeDir}: {actual} 应为 {expected}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"命名空间必须与目录一一对应：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void 脚本目录_必须为_snake_case()
    {
        var root = FindRepoRoot();
        var offenders = Directory.GetDirectories(Path.Combine(root, "scripts"), "*", SearchOption.AllDirectories)
            .Where(static dir => !dir.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(static dir => Path.GetFileName(dir).Any(char.IsUpper))
            .Select(dir => Path.GetRelativePath(root, dir))
            .OrderBy(static dir => dir, StringComparer.Ordinal)
            .ToArray();

        Assert.True(offenders.Length == 0,
            $"目录名必须为 snake_case：{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    [Fact]
    public void 场景引用的脚本_必须存在且_uid_一致()
    {
        var root = FindRepoRoot();
        var violations = new List<string>();
        var assets = new[] { "scenes", "global", "resource" }
            .Select(dir => Path.Combine(root, dir))
            .Where(Directory.Exists)
            .SelectMany(dir => Directory.GetFiles(dir, "*.tscn", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(dir, "*.tres", SearchOption.AllDirectories)));

        foreach (var asset in assets)
        {
            foreach (var line in File.ReadLines(asset))
            {
                const string pathMarker = "path=\"res://scripts/";
                var pathAt = line.IndexOf(pathMarker, StringComparison.Ordinal);
                if (pathAt < 0)
                {
                    continue;
                }

                var pathStart = pathAt + "path=\"res://".Length;
                var pathEnd = line.IndexOf('"', pathStart);
                var resourcePath = line[pathStart..pathEnd];
                var scriptPath = Path.Combine(root, resourcePath.Replace('/', Path.DirectorySeparatorChar));
                var relative = Path.GetRelativePath(root, asset);

                if (!File.Exists(scriptPath))
                {
                    violations.Add($"{relative}: 脚本不存在 {resourcePath}");
                    continue;
                }

                const string uidMarker = "uid=\"uid://";
                var uidAt = line.IndexOf(uidMarker, StringComparison.Ordinal);
                if (uidAt < 0)
                {
                    continue;
                }

                var uidStart = uidAt + "uid=\"".Length;
                var uidEnd = line.IndexOf('"', uidStart);
                var expectedUid = line[uidStart..uidEnd];
                var uidFile = scriptPath + ".uid";
                if (!File.Exists(uidFile))
                {
                    violations.Add($"{relative}: 缺少 .uid {resourcePath}");
                    continue;
                }

                var actualUid = File.ReadAllText(uidFile).Trim();
                if (!string.Equals(actualUid, expectedUid, StringComparison.Ordinal))
                {
                    violations.Add($"{relative}: uid 不一致 {resourcePath}（场景 {expectedUid} / 文件 {actualUid}）");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"场景引用的脚本与 .uid 必须一致：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void 场景与资源引用的res路径_必须全部存在()
    {
        var root = FindRepoRoot();
        var violations = new List<string>();
        var assets = new[] { "scenes", "global", "resource" }
            .Select(dir => Path.Combine(root, dir))
            .Where(Directory.Exists)
            .SelectMany(dir => Directory.GetFiles(dir, "*.tscn", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(dir, "*.tres", SearchOption.AllDirectories)));

        foreach (var asset in assets)
        {
            foreach (var line in File.ReadLines(asset))
            {
                const string marker = "path=\"res://";
                var at = line.IndexOf(marker, StringComparison.Ordinal);
                if (at < 0)
                {
                    continue;
                }

                var start = at + marker.Length;
                var end = line.IndexOf('"', start);
                if (end <= start)
                {
                    continue;
                }

                var resourcePath = line[start..end];
                var fullPath = Path.Combine(root, resourcePath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(fullPath))
                {
                    violations.Add($"{Path.GetRelativePath(root, asset)}: 引用不存在 res://{resourcePath}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"场景与资源文件中的 res:// 引用必须存在：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void 资源目录_tres与res必须带主体前缀和完整角色后缀()
    {
        var root = FindRepoRoot();
        Assert.False(Directory.Exists(Path.Combine(root, "resource", "style")),
            "旧目录 resource/style 应已拆分为 resource/theme 与 resource/font");
        Assert.False(Directory.Exists(Path.Combine(root, "assets", "music")),
            "旧目录 assets/music 应已收拢至 assets/audio/bgm");
        Assert.False(Directory.Exists(Path.Combine(root, "assets", "sound")),
            "旧目录 assets/sound 应已收拢至 assets/audio/sfx");

        var rules = new (string SubDir, string[] AllowedSuffixes)[]
        {
            ("theme", ["_theme", "_style_box"]),
            ("material", ["_material"]),
            ("font", ["_font_variation"]),
            ("animation", ["_animation"]),
            ("bus", ["_bus_layout"])
        };

        var violations = new List<string>();
        foreach (var (subDir, allowedSuffixes) in rules)
        {
            var dir = Path.Combine(root, "resource", subDir);
            if (!Directory.Exists(dir))
            {
                continue;
            }

            var files = Directory.GetFiles(dir, "*.tres", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(dir, "*.res", SearchOption.AllDirectories));
            foreach (var file in files)
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                var relative = Path.GetRelativePath(root, file);
                if (stem.Any(char.IsUpper))
                {
                    violations.Add($"{relative}: 资源文件名必须为 snake_case");
                    continue;
                }

                var matched = allowedSuffixes.FirstOrDefault(suffix =>
                    stem.EndsWith(suffix, StringComparison.Ordinal) && stem.Length > suffix.Length);
                if (matched is null)
                {
                    violations.Add($"{relative}: 缺少主体前缀或完整角色后缀（允许：{string.Join(" / ", allowedSuffixes)}）");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"resource/{{theme,material,font,animation,bus}} 下资源命名必须符合规范：{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void 分部生成工具_必须位于Godot模板目录之外()
    {
        var root = FindRepoRoot();
        var templateDirectory = Path.GetFullPath(Path.Combine(root, "script_templates"));
        var scriptPaths = new[] { templateDirectory, Path.Combine(root, "editor_tools") }
            .Where(Directory.Exists)
            .SelectMany(directory => Directory.GetFiles(directory, "*.gd", SearchOption.AllDirectories));
        var entry = Assert.Single(scriptPaths, path => Regex.IsMatch(
            File.ReadAllText(path), @"(?m)^class_name\s+CreateNodePartials\s*$",
            RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1)));

        // Godot 在编辑器中直接跳过模板目录内 GDScript 的编译，语法检查返回成功也不代表可执行。
        // 此规则保护真实入口及它预加载的工具依赖，而不是限制正常的节点脚本模板。
        var templatePrefix = templateDirectory + Path.DirectorySeparatorChar;
        Assert.False(Path.GetFullPath(entry).StartsWith(templatePrefix, StringComparison.OrdinalIgnoreCase),
            $"可执行编辑器入口不能位于脚本模板目录：{entry}");

        var dependencies = Regex.Matches(File.ReadAllText(entry),
            "preload\\(\"(?<path>res://[^\"]+\\.gd)\"\\)",
            RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1));
        Assert.NotEmpty(dependencies);
        foreach (Match dependency in dependencies)
        {
            var resourcePath = dependency.Groups["path"].Value;
            var absolutePath = Path.GetFullPath(Path.Combine(root,
                resourcePath["res://".Length..].Replace('/', Path.DirectorySeparatorChar)));
            Assert.True(File.Exists(absolutePath), $"编辑器工具依赖不存在：{resourcePath}");
            Assert.False(absolutePath.StartsWith(templatePrefix, StringComparison.OrdinalIgnoreCase),
                $"可执行工具依赖不能位于脚本模板目录：{resourcePath}");
        }
    }

    [Fact]
    public void 脚本模板_必须使用占位符且禁止_ConfigureAwait()
    {
        var root = FindRepoRoot();
        var nodeDir = Path.Combine(root, "script_templates", "Node");
        var templates = Directory.GetFiles(nodeDir, "*.cs");

        Assert.NotEmpty(templates);
        foreach (var file in templates)
        {
            var text = File.ReadAllText(file);
            Assert.StartsWith("// meta-name:", text, StringComparison.Ordinal);
            Assert.Contains("_CLASS_", text, StringComparison.Ordinal);
            Assert.Contains("_BASE_", text, StringComparison.Ordinal);

            var code = string.Join(Environment.NewLine, File.ReadAllLines(file)
                .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            Assert.DoesNotContain("ConfigureAwait(false)", code, StringComparison.Ordinal);
        }

        var uiPageDir = Path.Combine(root, "script_templates", "UiPage");
        foreach (var file in Directory.GetFiles(uiPageDir, "*.cs"))
        {
            var code = string.Join(Environment.NewLine, File.ReadAllLines(file)
                .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            Assert.DoesNotContain("ConfigureAwait(false)", code, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Godot节点_ContextAware与Log必须成对()
    {
        var contextAwareTypes = TemplateAssembly.GetTypes()
            .Where(static t => t is { IsClass: true, IsAbstract: false })
            .Where(static t => t.GetCustomAttribute<ContextAwareAttribute>() is not null)
            .ToArray();

        Assert.NotEmpty(contextAwareTypes);
        Assert.All(contextAwareTypes, static t => Assert.True(
            t.GetCustomAttribute<LogAttribute>() is not null,
            $"类 {t.Name} 标注了 [ContextAware] 却缺少配对的 [Log]"));
    }

    // ── 配置与本地化数据守护 ──────────────────────────────────

    [Fact]
    public void 每个schema_都有对应配置目录与数据()
    {
        var root = FindRepoRoot();
        var schemaFiles = Directory.GetFiles(Path.Combine(root, "resource", "schemas"), "*.schema.json");

        Assert.NotEmpty(schemaFiles);
        foreach (var schemaPath in schemaFiles)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(schemaPath));
            var configPath = doc.RootElement.TryGetProperty("x-gframework-config-path", out var p)
                ? p.GetString()
                : Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(schemaPath));

            Assert.False(string.IsNullOrWhiteSpace(configPath), $"{Path.GetFileName(schemaPath)} 缺少配置目录声明");

            var dataDir = Path.Combine(root, "resource", configPath!.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(Directory.Exists(dataDir), $"schema 声明的配置目录不存在: {configPath}");
            Assert.NotEmpty(Directory.GetFiles(dataDir, "*.yaml"));
        }
    }

    [Fact]
    public void 本地化_各语言表结构一致()
    {
        var root = FindRepoRoot();
        var localizationRoot = Path.Combine(root, "resource", "localization");
        var languages = Directory.GetDirectories(localizationRoot);

        Assert.True(languages.Length >= 2, "至少应有两种语言用于演示/验证回退");

        // 各语言的表文件名集合应一致
        var tableSets = languages
            .Select(lang => (Lang: Path.GetFileName(lang),
                Tables: Directory.GetFiles(lang, "*.json")
                    .Select(Path.GetFileName)
                    .OrderBy(static n => n, StringComparer.Ordinal)
                    .ToArray()))
            .ToArray();

        var reference = tableSets[0];
        foreach (var (lang, tables) in tableSets.Skip(1))
        {
            Assert.True(reference.Tables.SequenceEqual(tables),
                $"语言 {lang} 的表文件与 {reference.Lang} 不一致：{string.Join(",", tables)}");
        }

        // 同表在不同语言下 key 集合应一致（防漏翻译）
        var tableNames = reference.Tables.Select(static n => Path.GetFileNameWithoutExtension(n)!).ToArray();
        foreach (var table in tableNames)
        {
            var keySets = languages.Select(lang =>
            {
                var path = Path.Combine(lang, $"{table}.json");
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                return (Lang: Path.GetFileName(lang),
                    Keys: doc.RootElement.EnumerateObject()
                        .Select(static kv => kv.Name)
                        .OrderBy(static k => k, StringComparer.Ordinal)
                        .ToArray());
            }).ToArray();

            var baseline = keySets[0];
            foreach (var (lang, keys) in keySets.Skip(1))
            {
                var missing = baseline.Keys.Except(keys, StringComparer.Ordinal).ToArray();
                var extra = keys.Except(baseline.Keys, StringComparer.Ordinal).ToArray();
                Assert.True(missing.Length == 0 && extra.Length == 0,
                    $"表 {table} 在 {baseline.Lang} 与 {lang} 的 key 集合不一致；缺失=[{string.Join(",", missing)}] 多余=[{string.Join(",", extra)}]");
            }
        }
    }

    [Fact]
    public void UiKey_枚举值数量与页面场景注册数一致()
    {
        var root = FindRepoRoot();
        var uiKeyCount = Enum.GetValues<global::Bladesmith2048.scripts.enums.ui.UiKey>().Length;

        var entryScene = File.ReadAllText(Path.Combine(root, "global", "game_entry_point.tscn"));

        // 只统计 UiPageConfigs 数组本身：每个已注册页面一个 SubResource。
        // 不能按「metadata/_custom_type_script 出现次数」算，那会把 GameSceneConfigs 也算进去。
        var assignment = Regex.Match(entryScene,
            @"UiPageConfigs\s*=\s*Array\[Object\]\(\[(?<list>.*?)\]\)",
            RegexOptions.Singleline | RegexOptions.ExplicitCapture,
            TimeSpan.FromSeconds(1));
        Assert.True(assignment.Success, "game_entry_point.tscn 缺少 UiPageConfigs 声明");

        var registeredCount = Regex.Matches(assignment.Groups["list"].Value, @"SubResource\(",
            RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1)).Count;

        Assert.True(uiKeyCount > 0, "UiKey 至少应有一个页面键");
        Assert.True(registeredCount > 0, "game_entry_point.tscn 应注册至少一个 UiPageConfig");
        Assert.Equal(uiKeyCount, registeredCount);
    }
}
