# Bladesmith 2048

基于 Godot .NET 的 2D 游戏项目，目前处于玩法开发和架构规范整理阶段。

## 开始开发

使用 Godot 4.7.2 .NET 与 .NET 10 SDK，在 Godot 中导入 [project.godot](project.godot)。Android 目标另使用 .NET 9，具体配置以 [项目文件](Bladesmith2048.csproj) 为准。

```powershell
dotnet build Bladesmith2048.csproj
```

## 文档入口

- [项目文档总览](docs/README.md)：当前工作、阅读顺序和历史资料索引。
- [开发说明](docs/development.md)：构建、测试、节点模板和裁剪导出模板。
- [架构规范](docs/architecture/README.md)：已确认方向与各主题建议稿。
- [代码迁移清单](docs/architecture/08-migration-plan.md)：迁移批次及验收条件。

规范确认与代码实施分别记录，后续修改按具体主题的状态和迁移清单推进。
