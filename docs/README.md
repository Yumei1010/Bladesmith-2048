# 项目文档

## 规范与迁移

- [架构规范索引](architecture/README.md)：各主题的确认状态与讨论稿。
- [架构讨论清单](architecture/discussion-roadmap.md)：后续议题及尚待收敛的约束。
- [代码迁移清单](architecture/08-migration-plan.md)：现状差异、迁移批次与验收条件。
- [棋盘规则设计](chessboard-rules-design.md)：玩法与规则资料。

## 实施方案与研究记录

以下资料保留编写时的基线和状态；判断当前代码是否已经落地，应核对后续审查和实际实现。研究或方案不自动替代已确认规范。

| 主题 | 资料 |
| --- | --- |
| CQRS 组合 | [研究与实验](research/cqrs-composition/README.md) |
| 通用组件 | [首轮研究](research/components/README.md)、[实施方案](plan/ComponentsRefactor.md)、[实施后审查](research/components/ReviewAfterImplementation.md) |
| 棋盘 Model | [重构方案](plan/ChessboardModelRefactor.md) |
| 开发控制台 | [设计与阶段记录](plan/Console.md) |

## 工具说明

- [Godot 节点与分部类模板](../script_templates/Node/README.md)。
- [Godot 4.7.2 .NET 精简导出模板](../tools/godot/4.7.2-mono/README.md)。

## 目录与产物约定

| 位置 | 内容 |
| --- | --- |
| `scripts/`、`global/` | 运行时代码与全局入口 |
| `scenes/`、`assets/`、`resource/` | 场景、原始素材与运行时配置资源 |
| `tests/` | 托管测试与独立 Godot 原生测试宿主 |
| `editor_tools/`、`script_templates/` | 编辑器辅助脚本与创建模板 |
| `tools/` | 构建、导出和验证工具的可维护源码 |
| `build/` | 本地构建、验证报告和导出产物，Git 忽略 |

两个 Windows 导出预设均排除测试、文档、编辑器工具、脚本模板和构建工具目录；运行时 YAML / JSON 仍从正常资源目录导出。测试目录保留原有 Godot 扫描与 UID 关系，打包范围通过导出规则控制。

`.godot/`、`bin/`、`obj/` 是生成目录；编辑器运行时保留其正在使用的缓存。当前 `build/` 只保留正在使用的自定义导出模板及必要配套文件，位于 `build/godot-4.7.2-mono/templates/`，另保留根目录的 `.gdignore`。

游戏尚在开发，游戏导出、引擎源码、编译工具链、增量缓存、验证报告和临时清理记录均不保留；需要时通过构建、导出或验证工具重新生成。可维护的构建配置和脚本继续保留在 `tools/`。

素材的 `.import` 文件、脚本的 `.uid` 文件以及许可证应随所属文件保留；不要因为体积小或名称类似缓存就删除。
