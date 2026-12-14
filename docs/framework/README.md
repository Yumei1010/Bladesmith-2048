# 通用客户端架构规范（GFramework + Godot）

版本日期：2026-12-14（全套 4 大类 28 篇均已确认为规范）。

本目录沉淀一套**领域无关、按单一职责细拆、可跨项目直接复用**的客户端架构规范体系，面向基于 GFramework（.NET）+ Godot 的各类游戏项目（棋盘解谜、卡牌、AVG、Roguelike、动作模拟等）。

具体项目的品类选型、领域映射与存量迁移放在独立项目层（例如本仓库的 [Bladesmith-2048 项目选型卡](../project/project-profile.md) 与 [代码迁移清单](../architecture/08-migration-plan.md)），确保 `docs/framework/` 可整夹复制到任何新项目仓库直接复用。

## 如何复用本规范体系

1. **新项目启动**：将 `docs/framework/` 整夹复制到新仓库；
2. **创建项目选型卡**：参考 [project-profile.md](../project/project-profile.md)，在各个分品类选型矩阵中勾选本项目的档位（是否启用 ECS、恢复模式 1/2/3、表现耦合 1/2/3、全量快照 vs 增量、随机流模式等）；
3. **落入自动化防线**：按 [02 格式与 .editorconfig](04-engineering-and-quality/02-csharp-formatting-and-editorconfig.md) 配置格式规则，按 [06 静态守卫清单](04-engineering-and-quality/06-static-guardrails-and-consistency.md) 启用 `RepositoryConsistencyTests`。

## 每篇文档的统一结构

每篇只聚焦**一个独立架构主题**，按「**目的 → 硬性不变量 / 规则（及按品类选型矩阵）→ 常见反例与验收清单**」组织，便于代码审阅与按需直链。

---

## 规范总目录（4 大类 · 28 篇）

### 一、架构骨架与领域模型（`01-architecture/` · 6 篇）

| 编号 | 主题 | 核心内容 |
| --- | --- | --- |
| 01 | [六层逻辑架构与依赖访问权限矩阵](01-architecture/01-layers-and-dependency-matrix.md) | L1–L6 分层、平台服务 vs 业务 System、跨层访问权限表 |
| 02 | [模块装配顺序与五阶段应用生命周期](01-architecture/02-modules-and-application-lifecycle.md) | 7 模块单调安装顺序（含 `InfrastructureModule`）与 Phase 0–4 生命周期 |
| 03 | [三范式选型与共存规范（CQRS / Arch ECS / Node）](01-architecture/03-paradigms-cqrs-ecs-and-nodes.md) | Arch ECS Opt-in 选型与 CQRS/ECS 共存三条铁律 |
| 04 | [Model 权威状态、多聚合拆分与版本快照](01-architecture/04-model-authority-and-aggregates.md) | 单一权威源、结构约束 vs 业务策略、多 Model 判据、`StateVersion` 与 `Memento` |
| 05 | [领域计算与 System 编排边界](01-architecture/05-domain-algorithms-and-systems.md) | `scripts/domain/` 剥离、去 `System` 后缀、依赖显式传参与三类缓存策略 |
| 06 | [CQRS 消息分层、原子粒度与结果契约](01-architecture/06-cqrs-layering-and-contracts.md) | 高度原子化、三层消息边界、写入完整性与操作动词词典 |

### 二、执行内核、数据、存档与日志（`02-execution-and-data/` · 8 篇）

| 编号 | 主题 | 核心内容 |
| --- | --- | --- |
| 01 | [公共追踪管线与 `RequestId` 闭环](02-execution-and-data/01-tracing-pipeline-and-request-id.md) | 装饰 `ICommandExecutor`/`IAsyncQueryExecutor`、`AsyncLocal`、`IIdentifiableRequest` |
| 02 | [执行门（`OperationGate`）、并发策略与跨聚合协作](02-execution-and-data/02-operation-gate-and-concurrency.md) | 单聚合门 vs 会话根门、串行/忙拒模式、防自锁禁重入、无死锁跨领域协作 |
| 03 | [三档失败恢复、统一结果模型与取消边界](02-execution-and-data/03-failure-recovery-results-and-cancel.md) | Memento / 副本算后提交 / `Faulted` 三档模式、五终态与取消分界 |
| 04 | [五类数据边界、静态配置与框架 Settings 适配](02-execution-and-data/04-data-classification-config-and-settings.md) | 配置/运行态/缓存/设置/存档五分法、静态配置校验、`Applicator` 失败可观测 |
| 05 | [存档、读档、安全点与 Schema 版本迁移](02-execution-and-data/05-save-load-savepoints-and-migrations.md) | 独立 DTO、Savepoint 校验、`.tmp` 原子落盘、`schemaVersion` 迁移链与多 Model 恢复 |
| 06 | [确定性随机流与装饰随机隔离](02-execution-and-data/06-deterministic-random-streams.md) | 规则随机流 vs 装饰随机物理隔离、可序列化 PRNG 与单流/分流复现选型 |
| 07 | [运行日志分级、双端过滤、Trace 字段与会话文件管理](02-execution-and-data/07-logging-levels-trace-and-session-files.md) | 英文诊断、Appender 双端过滤、Command 双记/Query 单记、20 会话/10 MB/100 MB |
| 08 | [错误处理、异常单点记录与各层失败边界](02-execution-and-data/08-error-handling-and-failure-boundaries.md) | 三分法、处理边界单点记 `Error`、UI 三级初始化失败与控制台/故障回退边界 |

### 三、UI、表现耦合、输入与路由（`03-ui-and-presentation/` · 7 篇）

| 编号 | 主题 | 核心内容 |
| --- | --- | --- |
| 01 | [UI 事件驱动、首次快照与全量/增量同步选型](03-ui-and-presentation/01-ui-event-driven-and-sync-modes.md) | 纯事件更新、无自定义请求事件、不可变载荷、全量快照 vs 增量 + Resync |
| 02 | [UI 生命周期、主线程投递与统一请求回执](03-ui-and-presentation/02-ui-lifecycle-main-thread-and-results.md) | `pageSessionId`/`requestId`/`stateVersion` 三标识、三条件防呆、轻量 `RequestResultEvent` |
| 03 | [业务与表现耦合三模式](03-ui-and-presentation/03-presentation-coupling-modes.md) | 解耦即时提交（单槽预缓存）/ 演出门控等待（先观察后触发四终态）/ 帧驱动 |
| 04 | [三层状态机归属与通用异步组件生命周期](03-ui-and-presentation/04-state-machines-and-async-components.md) | 应用态 / 玩法态 / 局部表现态三层归属；行为树、补间树与任务队列宿主契约 |
| 05 | [UI 页面与组件分工、分部拆分、展示导航与动效控制权](03-ui-and-presentation/05-ui-components-navigation-and-animations.md) | 页面协调/组件自治、partial 拆分、展示导航命令/事件与视觉属性通道仲裁 |
| 06 | [主题装配、共享资源只读与动态容器布局](03-ui-and-presentation/06-ui-theming-resources-and-dynamic-layout.md) | 共享资源副本隔离、子节点 `_Ready` 顺序、`CanvasLayer`/`Node2D` 阻断与动态网格扩缩 |
| 07 | [UI 路由分层、跨设备输入与输入屏蔽栈](03-ui-and-presentation/07-ui-routing-input-and-blocker-stack.md) | 六层 UI 路由、设备追踪先于派发、令牌化输入屏蔽栈与手柄焦点恢复 |

### 四、工程规范与自动化防线（`04-engineering-and-quality/` · 7 篇）

| 编号 | 主题 | 核心内容 |
| --- | --- | --- |
| 01 | [C# 目录、标识符与 CQRS/事件命名规范](04-engineering-and-quality/01-csharp-naming-conventions.md) | `snake_case` 目录、`[GetNode]` `PascalCase`、普通私有 `_camelCase`、CQRS/事件命名 |
| 02 | [C# 缩进、大括号、布局与 `.editorconfig` 规范](04-engineering-and-quality/02-csharp-formatting-and-editorconfig.md) | 4 空格/2 空格、LF、Allman、强制大括号、成组特性同行与 120 软行宽 |
| 03 | [Godot 原始素材目录与文件命名规范](04-engineering-and-quality/03-godot-assets-directory-and-naming.md) | `assets/audio/{bgm,sfx,ambience}`、`snake_case` 用途命名与第三方许可证保护 |
| 04 | [Godot `.tres`/`.res` 资源角色后缀与 Theme 内部命名](04-engineering-and-quality/04-godot-resources-and-theme-naming.md) | `resource/{theme,material,font,animation,bus}`、全主体前缀+完整角色后缀与 Theme 键 |
| 05 | [注释、脚手架模板与双层文档维护规范](04-engineering-and-quality/05-comments-templates-and-docs.md) | 中注释/英诊断分工、不启 `CS1591`、按需 XML、模板精简与文档分层维护 |
| 06 | [自动化静态守卫与仓库一致性检查清单](04-engineering-and-quality/06-static-guardrails-and-consistency.md) | 编译期分析器 + 6 组 `RepositoryConsistencyTests` 反射与资产守卫清单 |
| 07 | [测试分层金字塔与行为验收规范](04-engineering-and-quality/07-testing-pyramid-and-verification.md) | 纯算法单测 / CQRS 内存闭环测试 / Godot 原生无头运行测试三层边界 |

---

## 配套项目层入口

- [Bladesmith-2048 项目选型卡](../project/project-profile.md)
- [Bladesmith-2048 代码迁移清单](../architecture/08-migration-plan.md)
- [原单项目规范讨论记录](../architecture/README.md)
