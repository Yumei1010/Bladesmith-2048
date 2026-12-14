# 项目架构选型卡：Bladesmith-2048

更新日期：2026-12-14。

本文档是 [通用客户端架构规范](../framework/README.md)（4 大类 28 篇）在 **Bladesmith-2048** 项目中的具体适配声明（Project Profile）。通用硬性不变量直接继承自 `docs/framework/`，此处仅声明本项目在各选型矩阵中的档位、领域映射与特例。

> **跨项目复用提示**：新建其他 GFramework + Godot 项目时，完整复制 `docs/framework/`，再照本文结构重写一份新项目的 `project-profile.md` 即可。

## 1 通用选型矩阵勾选汇总

| 规范文档 | 选型项 | Bladesmith-2048 选定档位 | 说明与演进触发条件 |
| --- | --- | --- | --- |
| [三范式与 ECS](../framework/01-architecture/03-paradigms-cqrs-ecs-and-nodes.md) | 高频模拟范式（Arch ECS） | **不进入核心棋盘回合状态**（当前 `UseArch()` 仅作框架实验验证） | 2048 棋盘与锻造配方均为离散状态，主干走 CQRS + Model；若后续确认无大量连续实体模拟需求可移除空驱动 |
| [模块装配顺序](../framework/01-architecture/02-modules-and-application-lifecycle.md) | 模块安装顺序 | **`InfrastructureModule` 独立单调装配** | `Utility → Config → Infrastructure → Model → System → State` |
| [执行门与并发](../framework/02-execution-and-data/02-operation-gate-and-concurrency.md) | 并发门作用域与调度 | **当前单聚合门（`ChessboardOperationGate`）+ 模式 A 串行排队** | 覆盖玩家滑动/按键、控制台、规则切换与快照读取；未来引入多工序强一致联写时升级为会话根门 |
| [失败恢复模式](../framework/02-execution-and-data/03-failure-recovery-results-and-cancel.md) | 部分写入恢复 | **模式 1：写前轻量 `Memento` 自动回滚** | 整盘状态 < 1 KB，异常自动原子还原且不转 `Faulted` |
| [确定性随机流](../framework/02-execution-and-data/06-deterministic-random-streams.md) | 规则随机流复现 | **模式 A：单流确定性 + 决策留痕** | 规则随机流与装饰随机物理隔离；`Spawn` 固定在 Trace 记产出坐标与矿石成分；引入局中存读档时升级为可序列化 PRNG |
| [日志与会话文件](../framework/02-execution-and-data/07-logging-levels-trace-and-session-files.md) | 级别矩阵与容量上限 | **默认推荐值** | 控制台 Dev `Debug`/Release `Info`；文件双环境常开 CQRS `Trace`；Command 双记 + Query 单记；20 会话 / 单文件 10 MB / 总量 100 MB |
| [UI 事件同步](../framework/03-ui-and-presentation/01-ui-event-driven-and-sync-modes.md) | 视图同步粒度 | **模式 A：全量不可变快照** | 附 `StateVersion`（按有效顶层变更 `+1`）、`PreviousView` 与 `ImmutableArray<T>` 移动轨迹 |
| [UI 生命周期与回执](../framework/03-ui-and-presentation/02-ui-lifecycle-main-thread-and-results.md) | 顶层请求结果 | **统一轻量 `RequestResultEvent`** | 所有顶层入口统一发 `(RequestId, Operation, Outcome, Reason?)`，UI 零 `try/finally` 猜测 |
| [表现耦合模式](../framework/03-ui-and-presentation/03-presentation-coupling-modes.md) | 逻辑 vs 动画时序 | **模式 1：解耦即时提交 + 单槽输入预缓存** | 动画播动期保留最新 1 步方向；重置事件（`PreviousView == null`）立即打断动画并清缓冲 |
| [页面分工与导航](../framework/03-ui-and-presentation/05-ui-components-navigation-and-animations.md) | `MainPage` 房间漫游 | **展示导航命令/事件通道** | `NavigateMainPageSectionCommand` → `MainPageSectionChangedEvent` 驱动镜头锚点，移除 `TitleMenu` 三个 CLR 事件 |
| [主题与动态容器](../framework/03-ui-and-presentation/06-ui-theming-resources-and-dynamic-layout.md) | 棋盘 4×4 ↔ 5×5 扩缩 | **预建 25 格按 `(row, col)` 激活** | 保持 `AnimationPlayer` 轨道路径稳定；`Grid` 暴露动态活动格子序列；未来支持更大棋盘时升级为按需缓存 |

## 2 本项目核心领域与组件映射

| 架构层 | Bladesmith-2048 目标成员 | 现状差异与迁移批次 |
| --- | --- | --- |
| L3 权威 Model | `ChessboardModel`（含 `StateVersion`、`ChessboardMemento`，剥离 `Configure` 预算重置）；框架 `SettingsModel` | 移除空壳 `GridCellsModel`、`TilesModel`（第二批） |
| L4 纯领域算法（`scripts/domain/chessboard/`） | `ChessboardGeometry`（不可变线表缓存）、`ChessboardMerger`、`ChessboardTileSpawner`（返回 `ChessboardSpawnResult`） | 取消 System 注册并去掉 `System` 后缀，Utility 改为显式传参（第二批） |
| L2 业务 System | `ChessboardMoveSystem`、`ChessboardStartSystem`、设置编排 System、主页面导航协调器 | 接入 `ChessboardOperationGate`、迁入 `SetChessboardRulesCommand` 环境校验（第二、三、四批） |
| L6 基础设施（`InfrastructureModule`） | `ChannelEventBus`、追踪 `ICommandExecutor` / `IAsyncQueryExecutor`、`LocalizationManager`、`UiRouter`、`SceneRouter`、`SettingsSystem` | 从 `SystemModule` 拆出并调整安装顺序（结合迁移批次落地） |
| 资源与资产目录 | `resource/{theme,font,material,animation,bus}`、`assets/audio/{bgm,sfx,ambience}`；全量 `.tres`/`.res` 主体前缀 + 完整角色后缀 | 整理原 `resource/style/` 与空 `assets/music|sound`（第六批） |

## 3 实施与迁移入口

- 具体存量差异、七批迁移任务与验收条件见 [代码迁移清单](../architecture/08-migration-plan.md)。
- 历史多项目架构样本证据见 [四个实际项目的架构样本研究](../archive/2026-12-11/project-architecture-study.md)。
- 开发构建与测试命令见 [开发说明](../development.md)。
