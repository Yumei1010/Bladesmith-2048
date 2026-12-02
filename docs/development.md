# 开发说明

更新日期：2026-12-02。

## 环境与构建

项目使用 Godot 4.7.2 .NET、`Godot.NET.Sdk/4.7.2`、GFramework 0.7.1。桌面目标为 `net10.0`；Android 条件目标为 `net9.0`，需要对应 SDK。版本依据为 [Bladesmith2048.csproj](../Bladesmith2048.csproj)。

从仓库根执行：

```powershell
dotnet build Bladesmith2048.csproj
```

首次构建会恢复 NuGet 依赖。通过 Godot 导入 [project.godot](../project.godot)，完成资源扫描和 C# 构建后运行主场景。NuGet 来源见 [NuGet.Config](../NuGet.Config)。

## 测试

托管测试验证纯逻辑、框架契约及仓库一致性：

```powershell
dotnet test tests/Bladesmith2048.Tests/Bladesmith2048.Tests.csproj --verbosity minimal
```

Godot 原生测试使用独立宿主，覆盖节点、输入、补间和生命周期，不启动完整游戏：

```powershell
dotnet build tests/Bladesmith2048.GodotTests/Bladesmith2048.GodotTests.csproj --verbosity minimal
& 'C:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --headless --path tests/Bladesmith2048.GodotTests
```

按实际安装位置替换 Godot 可执行文件路径。已恢复依赖时可增加 `--no-restore`；清空 `obj/` 后先恢复依赖。

本文整理未重新运行测试。[迁移清单](architecture/08-migration-plan.md)及[历史审查](archive/2026-11-26/components-review.md)中的数量只表示各自日期的验证结果，不能当作本次测试结果。

## 节点与分部类模板

从 [节点模板说明](../script_templates/Node/README.md)创建主脚本，在场景树选中对应节点后运行 `CreateNodePartials`。工具补充 Dependencies、Properties、Signals、Events、Styles、Animations 六类分部，只创建缺失文件。

模板骨架位于 `script_templates/Node/partials/`，可执行工具位于 `editor_tools/node_partials/`。具体操作、职责和 `_run` 错误说明集中维护在模板 README，本页不复制完整教程。

## Windows 裁剪导出模板

保留的模板位于本机工作区：

```text
build/godot-4.7.2-mono/templates/
    windows_release_x86_64.exe
    windows_release_x86_64.console.exe
    release.manifest.json
    windows-x64-compat.gdbuild
    toolchain.json
    TEMPLATE-USAGE.md
    GODOT-LICENSE.txt
    GODOT-COPYRIGHT.txt
    LLVM-LICENSE.txt
```

在 Godot 导出界面选择 `Windows Desktop 2D Mono 4.7.2`，取消 `Export With Debug`。其 Release 模板路径已在 [export_presets.cfg](../export_presets.cfg) 中配置，Debug 继续使用官方模板。实际导出时才生成 `build/windows-2d/Bladesmith2048.exe`。

该模板用于 Compatibility / OpenGL，保留 .NET、2D、UI、动画、Shader、音频和高级文本能力；具体禁用项以 `.gdbuild` 为准。核心 3D / XR API 为兼容官方 GodotSharp 而保留，不将它描述为完全移除 3D。

模板 SHA256：`43517254e43e7872ec71c3b6da9a3c507551e720434d7ef02678f020d2cbe9ba`。构建清单固定了 Godot 提交 `ed1daf0bf001b61586d9930840f2f1394092c079`、工具链版本、参数及原始验证结论。

`build/` 被 Git 忽略，克隆仓库不会自动得到模板。换电脑时复制整个模板目录并保留许可。当前不保留构建脚本、引擎源码、编译器和 SCons 环境；若要重建，需要依据构建清单、裁剪配置和工具链元数据重新准备流程。

## 资源与产物管理

- 当前 `build/` 仅保留模板与必要配套文件，另有根目录 `.gdignore`；不保留游戏导出、验证程序、原始报告、下载包或编译缓存。
- 两个 Windows 导出预设均排除测试、文档、编辑器工具和脚本模板等开发目录；运行时 YAML / JSON 继续从资源目录导出。
- 主项目通过 `DefaultItemExcludes` 排除 `build/**`，避免把外部引擎或测试夹具源码编入游戏。
- 编辑器运行时保留其正在使用的 `.godot/` 缓存。`.uid`、`.import` 和许可证随所属文件维护，不作为普通临时文件清除。
- 目录职责与命名细节见 [文档总览](README.md)和[资源命名建议](architecture/05-asset-and-resource-naming.md)。
