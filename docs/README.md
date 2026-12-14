# 项目文档

更新日期：2026-12-14。

## 阅读顺序与当前工作

1. [通用客户端架构规范](framework/README.md)：面向 GFramework + Godot 的 4 大类 28 篇可复用通用框架规范套件（按单一职责细拆，可直接复制到新项目）。
2. [Bladesmith-2048 项目选型卡](project/project-profile.md)：声明本项目在通用规范各选型矩阵中的具体档位与领域映射。
3. [代码迁移清单](architecture/08-migration-plan.md)：核对现状差异、七批迁移计划与验收条件。
4. [开发说明](development.md)：环境、构建、测试、节点工具和本地导出模板。
5. [控制台设计](design/console.md)：已有命令服务及待接入的 Host UI。

## 规范与迁移

- [通用客户端架构规范（4 大类 28 篇）](framework/README.md)：领域无关的硬性不变量、分品类选型矩阵与验收清单。
- [本项目架构选型卡](project/project-profile.md)：Bladesmith-2048 的档位勾选与组件映射。
- [原单项目规范记录与迁移清单](architecture/README.md)：含前期讨论演进记录、[讨论清单](architecture/discussion-roadmap.md) 及 [代码迁移清单](architecture/08-migration-plan.md)。

## 历史资料

`archive/` 按原基线保存设计、实验和验收证据。当前实现状态结合后续审查、代码和迁移清单判断。

| 主题 | 资料 |
| --- | --- |
| 通用组件 | [实施后审查](archive/2026-11-26/components-review.md)记录修复与验证；[执行方案 §15](archive/2026-11-26/components-plan.md#15-执行状态汇总2026-11-26)保留原批次状态；[首轮研究](archive/2026-11-26/components-research.md)保留问题背景 |
| 棋盘 Model | [重构方案](archive/2026-11-26/chessboard-model-plan.md)：部分目标已体现在当前类型与测试，不从零重做；当前职责讨论见主题 04 |
| CQRS 组合 | [研究与实验](archive/2026-11-26/cqrs-research.md)：框架版本、并发、失败与状态所有权的实验依据 |
| 早期棋盘规则 | [初始拆分提案](archive/early-chessboard-rules.md)：保留已移除类型及候选结构的历史背景，不作为当前实现方案 |
| 跨项目架构样本 | [2026-12-11 研究记录](archive/2026-12-11/project-architecture-study.md)：AVG 模板、地牢、Twenty-four 与 yrdk.ymzc 的实际调用链、完成语义和适用边界；提供后续规范讨论所需的调用链与证据 |

## 工具说明

- [Godot 节点与分部类模板](../script_templates/Node/README.md)。
- [开发与导出说明](development.md)：包含当前保留模板的位置、用法和清理约定。

## 目录与产物约定

| 位置 | 内容 |
| --- | --- |
| `scripts/`、`global/` | 运行时代码与全局入口 |
| `scenes/`、`assets/`、`resource/` | 场景、原始素材与运行时配置资源 |
| `tests/` | 托管测试与独立 Godot 原生测试宿主 |
| `editor_tools/`、`script_templates/` | 编辑器辅助脚本与创建模板 |
| `docs/framework/` | 可跨项目复用的通用客户端架构规范套件（4 大类 28 篇） |
| `docs/project/` | 本项目的架构选型卡（`project-profile.md`） |
| `docs/architecture/` | 原单项目规范讨论记录与代码迁移清单 |
| `docs/design/` | 持续维护的功能设计与实施边界 |
| `docs/archive/` | 保留原始基线的旧方案、研究和审查记录 |
| `build/` | 当前只保留裁剪模板及必要配套文件，Git 忽略 |

两个 Windows 导出预设均排除测试、文档、编辑器工具、脚本模板和构建工具目录；运行时 YAML / JSON 仍从正常资源目录导出。测试目录保留原有 Godot 扫描与 UID 关系，打包范围通过导出规则控制。

`.godot/`、`bin/`、`obj/` 是生成目录；编辑器运行时保留其正在使用的缓存。当前 `build/` 只保留正在使用的自定义导出模板及必要配套文件，位于 `build/godot-4.7.2-mono/templates/`，另保留根目录的 `.gdignore`。

游戏尚在开发，游戏导出、引擎源码、编译工具链、增量缓存、验证报告和临时清理记录均不保留。`tools/` 已移除；模板目录保留裁剪配置和工具链元数据，不再引用已删除的重建脚本。

素材的 `.import` 文件、脚本的 `.uid` 文件以及许可证应随所属文件保留；不要因为体积小或名称类似缓存就删除。

## 状态与维护方式

- **已确认**：用户已明确的方向；具体细则仍按主题状态判断。
- **建议稿**：待讨论的设计。
- **已实施 / 已验证**：附实施范围、日期和验证证据。
- **历史资料**：保存原基线下的设计与实施记录。

架构索引汇总已确认方向，讨论清单组织待决问题，迁移清单管理实施任务。功能设计和历史证据通过链接关联。
