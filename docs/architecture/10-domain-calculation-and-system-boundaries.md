# 10 领域计算与 System 的边界

记录日期：2026-12-11。

更新日期：2026-12-14。

状态：已确认规范（2026-12-14）。领域计算剥离、System 职责、顶层执行门、并发串行与部分失败恢复策略已全部确认，代码迁移按主题 08 实施。

## 1 已确认规范

纯计算、纯规则算法实现为独立领域类或纯计算组件（如放 `scripts/domain/<domain>/`），不强制注册为 System，且**不注册为架构 System 的类按 [主题 03](03-naming-and-formatting.md) 命名规范不带 `System` 后缀**。网格几何、寻路、合并推演与方块掷骰生成均适用这一原则。

业务 System 聚焦业务流程编排、跨原子步骤协调、顶层执行边界管理与领域事件发布；**业务 System 之间不互相直接引用**。

System 与执行协调设施**只允许持有非业务执行态**（如执行锁/租约、请求上下文），绝不持有第二份业务事实。

## 2 职责划分

| 场景 | 领域计算 | System 的业务职责 |
| --- | --- | --- |
| 网格几何 | 根据尺寸、方向构造遍历线表 | 为本次业务流程选择和使用计算结果 |
| 寻路 | 根据网格、起终点和通行条件计算路径 | 判断移动请求、采用路径并组织后续操作 |
| 合并推演 | 计算候选盘面、移动轨迹及合并结果 | 判断移动条件，协调合并、生成、次数扣除和事件发布 |

例如，哪些方块按规则合并由算法决定；本次移动是否执行、合并后是否生成、何时通知完成由业务流程决定。

Model 持有权威业务状态，Command / Query 提供状态读写能力，System 组织这些能力完成请求。领域算法提供可复用的计算结果。

## 3 算法实现与装配规范

- **纯同步调用**：领域算法采用同步纯方法，通过明确的输入和结构化结果交互，不依赖 Model、CQRS、Godot 或其他 System，便于独立单测；业务入口保持异步 CQRS 契约。
- **去掉 `System` 后缀与不可变缓存**：
  - 原 `ChessboardGeometrySystem` → `ChessboardGeometry`：按尺寸构建并缓存线表，对外返回**不可变只读线表**，不再裸露内部可变 `int[][]`。
  - 原 `ChessboardMergeSystem` → `ChessboardMerger`：就地处理调用方传入的工作缓冲并返回移动/合并轨迹，权威状态仍由原子写命令提交。
  - 原 `ChessboardSpawnSystem` → `ChessboardTileSpawner`：剥离为纯领域类，接收 `(cells, twoChance, Random, TileRecipeCatalog)`，返回结构化的 `ChessboardSpawnResult(Spawned, CellIndex, Tile)`；调用方据此执行单格写入，同时为 [主题 09](09-logging-and-errors.md) 的确定性复现 Trace 直接提供坐标与方块事实。
- **Utility 依赖由调用方传入**：`GameRandom` 与 `TileRecipeCatalog` 保持 `IUtility`，由 System 或可组合操作命令取得后按参数传入领域算法，不再在计算类上保留测试专用的依赖注入后门（如 `UseDependencies`）。
- **调用位置**：算法可由业务 System 直接调用，也可封装在可组合操作命令（如 `MergeChessboardCommand`、`SpawnChessboardTileCommand`）中复用于多个 System；不强迫每个纯算法都包一层命令。

## 4 顶层执行门、并发与失败恢复规范

围绕棋盘业务边界建立轻量执行协调设施 `ChessboardOperationGate`（持有非业务执行态，业务事实仍归 `ChessboardModel`）：

- **串行排队（方案 A）**：同一棋盘的所有顶层入口（移动、开新局、切规则、对外快照读取）经由同一个 `ChessboardOperationGate` 按到达顺序**串行排队**依次执行，确保玩家输入与控制台入口绝不交错损坏状态（动画期间是否屏蔽玩家输入归 UI 表现策略，不替代业务并发保护）。
- **嵌套免自锁与禁止顶层重入**：Gate 通过 `AsyncLocal` 维护当前执行上下文（同步承载 [主题 09](09-logging-and-errors.md) 的 `requestId`/`stepId` 追踪链）。
  - 内部嵌套的原子 Command / Query 识别到已在当前租约内，直接放行，绝不重新排队自锁。
  - **严禁在 Gate 内再次调用另一个顶层入口**（例如切规则需要重开棋盘时，调用内部无门编排方法而非重入顶层 `StartAsync`）；误重入直接抛出 `InvalidOperationException` 暴露编码错误。
- **事件发布顺序**：领域事件一律在状态提交完成后、释放 Gate 前按序发布，保证事件顺序与 `StateVersion` 严格一致。
- **写前轻量快照与异常自动回滚（方案 A）**：棋盘状态体积小（< 1 KB），顶层写操作进入 Gate 时对 `ChessboardModel` 备份一份轻量 `ChessboardMemento`；若中途任一步骤抛异常（如合并后生成失败），`catch` 边界直接将 Model 原子还原为写前快照，不发布任何虚假变化事件并按 [主题 09](09-logging-and-errors.md) 记录失败，不引入永久锁死本局的 `Faulted` 态（仅回滚本身也失败的极端故障才标记不可恢复）。
- **取消语义边界**：在真正进入写入/提交前收到取消时，中止操作并返回 `Canceled`（不改状态、不发事件）；进入纯内存写提交阶段后（微秒级）不中途打断，确保本次内存提交原子落完；页面退出等外部取消只取消 UI 侧等待，不撕裂已开始的棋盘事务。

## 5 当前代码迁移映射

2026-12-14 核对目标：

| 位置 | 当前实现 | 确认迁移方向 |
| --- | --- | --- |
| [ChessboardGeometry](../../scripts/domain/chessboard/ChessboardGeometry.cs)（原 `ChessboardGeometrySystem`） | 原按尺寸缓存可变 `int[][]`，注册为 System | **已迁移**：位于 `scripts/domain/chessboard/ChessboardGeometry.cs`，取消 System 注册，返回不可变只读线表 |
| [ChessboardMerger](../../scripts/domain/chessboard/ChessboardMerger.cs)（原 `ChessboardMergeSystem`） | 原无状态合并推演，注册为 System | **已迁移**：位于 `scripts/domain/chessboard/ChessboardMerger.cs`，取消 System 注册，保持合并规则与轨迹语义 |
| [ChessboardTileSpawner](../../scripts/domain/chessboard/ChessboardTileSpawner.cs)（原 `ChessboardSpawnSystem`） | 原依赖随机源与配方表的选格掷块，注册为 System | **已迁移**：位于 `scripts/domain/chessboard/ChessboardTileSpawner.cs`，取消 System 注册，由调用方传入 `Random` 与 `TileRecipeCatalog`，返回 `ChessboardSpawnResult` 供单格写入与复现 Trace |
| [MergeChessboardCommand](../../scripts/cqrs/chessboard/command/MergeChessboardCommand.cs) | 经 `GetSystem` 取几何与合并系统，算完写回 | 改为直接调用 `ChessboardGeometry` 与 `ChessboardMerger`，保留可组合操作语义 |
| [ChessboardMoveSystem](../../scripts/system/chessboard/ChessboardMoveSystem.cs) / [ChessboardStartSystem](../../scripts/system/chessboard/ChessboardStartSystem.cs) | 无并发门与回滚保护，`ApplyProfileAsync` 直接嵌套 `StartAsync` | 接入 `ChessboardOperationGate`、`ChessboardMemento` 回滚、内部无门步骤拆分与 `StateVersion` 提交 |

迁移范围和验收场景见 [代码迁移清单](08-migration-plan.md)。

## 6 讨论依据与记录

[四个实际项目的研究](../archive/2026-12-11/project-architecture-study.md) 提供了独立领域算法、执行门与业务编排的样本对照。消息与状态职责分别见 [主题 02](02-command-query-granularity.md) 和 [主题 04](04-model-responsibility-and-boundaries.md)。

| 日期 | 记录 |
| --- | --- |
| 2026-12-11 | 确认独立领域计算与 System 业务编排的职责方向；算法调用、缓存和执行边界继续讨论 |
| 2026-12-14 | 确认全篇规范：几何、合并、生成三个计算类全部剥离至 `scripts/domain/chessboard/`，不注册 System 且按主题 03 去掉 `System` 后缀；几何缓存不可变、生成返回结构化结果并由调用方传入 Utility；确立 `ChessboardOperationGate` 串行排队、`AsyncLocal` 上下文防自锁、禁止 Gate 内重入顶层入口、Gate 内提交后发事件、写前 `ChessboardMemento` 自动回滚及提交期不可打断的取消边界 |
