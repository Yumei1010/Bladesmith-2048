# 08 代码迁移清单

记录日期：2026-12-01。

更新日期：2026-12-14。

状态：全部七批已完成并通过验证（2026-12-14）。本清单完整记录迁移范围、验证数据及已知保留例外。

核对基线：下列差异保留原迁移准备时的记录。2026-12-07 补充 Ore 视图脚本与遗留场景移除情况。

2026-12-11 补充：[主题 10](10-domain-calculation-and-system-boundaries.md) 已确认纯算法无需强制注册为 System，以及 System 聚焦业务编排的方向；几何 / 合并计算的相关注册和调用已重新核对，尚未迁移。其他代码差异仍沿用各自原基线。

2026-12-14 补充：全部 9 篇规范文档（`01`–`07`、`09`、`10`）及可复用通用框架规范体系（`docs/framework/`）已确认定案；**核心验证闭环（第一批工程核对 + 可复用执行内核/双端日志/模块单调装配 + 第二批棋盘完整链路 + 第七批核心静态架构守卫）** 已实装并通过全量托管测试与 Godot 4.7.2 无头原生测试验证。

## 1 验证记录

### 历史基线（迁移前）

| 检查 | 结果 |
| --- | --- |
| 托管测试 | 346 项通过，失败和跳过均为 0 |
| Godot 原生测试宿主构建 | 通过，0 警告、0 错误 |
| Godot 原生测试 | 7/7 组通过，进程退出码 0 |

### 核心验证闭环结果（2026-12-14，第一批收尾 + 第二批棋盘链路 + 静态守卫）

| 检查 | 结果 |
| --- | --- |
| 主工程构建（`Bladesmith2048.csproj`） | 通过，0 警告、0 错误 |
| 托管测试（`Bladesmith2048.Tests`） | 379/379 通过（含执行内核、双端日志、7 项棋盘闭环契约、7 项新增静态架构守卫） |
| Godot 原生测试宿主构建（`Bladesmith2048.GodotTests`） | 通过，0 警告、0 错误 |
| Godot 4.7.2 无头原生测试 | 12/12 组通过（含旧版本快照防倒退、事件等待解除与滑块表现回归），进程退出码 0 |

### 第三、四、五、六批验证结果（2026-12-14，菜单导航 + 设置闭环 + 组件表现 + 命名/资源/格式统一）

| 检查 | 结果 |
| --- | --- |
| Godot 4.7.2 无头导入（`--headless --import`） | 0 报错，全部 UID 与 `.import` 完整 |
| 主工程构建（`Bladesmith2048.csproj`） | 通过，0 警告、0 错误 |
| 托管测试（`Bladesmith2048.Tests`） | 388/388 通过（新增 5 项设置闭环契约测试；9 项静态架构守卫全量生效） |
| Godot 原生测试宿主构建与运行（`GodotTests`） | 0 警告、0 错误，12/12 组通过（含 `Tile` 双实例样式隔离与 `NotificationThemeChanged` 缓存刷新实测） |

构建与测试命令统一维护在 [开发说明](../development.md)。每批记录实际执行的验证与结果。

## 2 按核对基线记录的差异

| 位置 | 当前行为 | 迁移事项 |
| --- | --- | --- |
| [棋盘页 Dependencies](../../scripts/ui/page/test_chessboard_page/TestChessboardPage.Dependencies.cs) | 原初始化直接发送 `GetChessboardQuery` 做首帧渲染 | **已完成（2026-12-14）**：改为 `RequestChessboardSnapshotCommand` → `ChessboardSnapshotReadyEvent` 事件闭环 |
| [棋盘页 Events](../../scripts/ui/page/test_chessboard_page/TestChessboardPage.Events.cs) | 原订阅无页面会话或状态版本判定 | **已完成（2026-12-14）**：补 `pageSessionId`、`MainThread.PostIfValid` 与 `StateVersion` 防旧快照倒退 |
| [棋盘视图](../../scripts/cqrs/chessboard/query/result/ChessboardView.cs)与[变化事件](../../scripts/cqrs/chessboard/events/ChessboardChangedEvent.cs) | 原事件共用的 `Cells` 是可变 `int[]` | **已完成（2026-12-14）**：`Cells` 与 `Movements` 改用 `ImmutableArray<T>` 并加静态守卫 |
| [标题菜单 Signals](../../scripts/ui/menu/title_menu/TitleMenu.Signals.cs)与[主页 Events](../../scripts/ui/page/main_page/MainPage.Events.cs) | 原菜单发布三个 CLR 请求事件，主页用匿名委托订阅并移动镜头 | **已完成（2026-12-14）**：已迁至 `NavigateMainPageSectionCommand` → `MainPageNavigationSystem` → `MainPageSectionChangedEvent`（`ChannelConstants.Ui`），`MainPage` 接入会话令牌与退树自动解绑，静态守卫临时白名单已清零 |
| [主音量命令](../../scripts/cqrs/audio/command/ChangeMasterVolumeCommand.cs)等设置命令 | 原同一命令直接改 Model 并调用 `ISettingsSystem.Apply`（内部吞应用异常） | **已完成（2026-12-14）**：全部 8 个设置入口命令转为纯路由；新建 `SettingsOperationGate`、`SettingsOrchestrationSystem`、细粒度原子写/Apply/持久化命令与快照/变更/结果事件，显式区分模型已更新与引擎应用成败 |
| [全屏命令](../../scripts/cqrs/graphics/command/SetFullscreenCommand.cs) | 原名为 `ToggleFullscreenCommand`，接收目标布尔值实际执行 Set | **已完成（2026-12-14）**：已改名为 `SetFullscreenCommand` / `SetFullscreenCommandInput` 并同步调用方 |
| [棋盘 Model](../../scripts/model/chessboard/ChessboardModel.cs) | 原 `Configure` 同时设置 Profile、重置预算和按需重建格子 | **已完成（2026-12-14）**：剥离预算重置至 `ChessboardStartSystem` 显式组合，新增 `StateVersion` 与 `ChessboardMemento` |
| [几何计算](../../scripts/domain/chessboard/ChessboardGeometry.cs)、[合并计算](../../scripts/domain/chessboard/ChessboardMerger.cs)、[生成计算](../../scripts/domain/chessboard/ChessboardTileSpawner.cs)与[合并命令](../../scripts/cqrs/chessboard/command/MergeChessboardCommand.cs) | 原三个纯计算类注册为 System 且带 `System` 后缀；几何缓存直接返回可变 `int[][]`，生成依赖后门方法注入 | **已完成（2026-12-14）**：已迁至 `scripts/domain/chessboard/` 并去 `System` 后缀，返回不可变线表与 `ChessboardSpawnResult`，Utility 由调用方显式传入 |
| [Tile](../../scripts/ui/chessboard/tile/Tile.cs)、[OptionPanel](../../scripts/ui/panel/option_panel/OptionPanel.cs) | 原主文件混有样式和动画实现；Tile 缺主题失效刷新，OptionPanel 退出未中止补间且无悬停句柄管理 | **已完成（2026-12-14）**：`OptionPanel` 动画全部迁入 `OptionPanel.Animations.cs`（退场幂等、单按钮悬停独占句柄、退出全清理）；`Tile` 补齐 `NotificationThemeChanged` 缓存失效防重入与退出清理；移除 21 个空占位分部 |
| [Tile 场景](../../scenes/ui/chessboard/tile/tile.tscn) | Ore 视图已暂时移除，目前使用 Tile 的 AnimationPlayer 与悬停动画 | 复用已有场景动画，核对输入、播放替换与退出处理；整体表现职责按第五批继续核对 |
| [.editorconfig](../../.editorconfig)、节点依赖分部和模板 | 原未配置完整缩进与大括号规则；模板使用 `_camelCase` 节点字段 | **已完成（2026-12-14）**：已补全 `.editorconfig` 分文件类型格式规则（保留 Godot 分析器抑制与 `addons/**` 排除），全部 8 个模板 `[GetNode]` 已统一 `PascalCase`、生产代码 `private static readonly` 已统一 `_camelCase` |
| `resource/theme/`、`resource/font/`、`resource/animation/`、`assets/audio/`、[菜单装饰](../../assets/texture/ui/menu/title_menu/title_menu_knife_decoration.png) | 原混在 `resource/style/`、缺主体前缀/完整角色后缀、`knife_0.png` 用途不清、空音频目录为 `music`/`sound` | **已完成（2026-12-14）**：已拆分为 `resource/theme/` 与 `resource/font/`，全部 26 项 `.tres`/`.res` 补齐主体前缀与完整角色后缀，`assets/audio/{bgm,sfx,ambience}` 已归位，`knife_0.png` 改名为 `title_menu_knife_decoration.png` 并通过 Godot 重新导入与静态守卫 |
| 生产代码与模板注释 | 原存在搬迁过程记录、失效首帧说明、整段教程与空分部占位示例 | **已完成（2026-12-14）**：清理全部 21 个空占位分部、失效首帧与搬迁注释，收口 `UiPage` 模板并明确研究测试边界 |

## 3 推荐迁移顺序

每批完成实现和对应验证后再进入下一批。行为修改、纯重命名和整段格式化分别组织差异。

### 第一批：收敛会影响实现的最小契约（规范决策已全部完成）

- [x] 确认职责方向与领域计算剥离（[主题 10](10-domain-calculation-and-system-boundaries.md)）：纯计算/纯规则算法独立放 `scripts/domain/<domain>/`、不注册 System 且去 `System` 后缀；几何缓存不可变，生成返回 `ChessboardSpawnResult` 并由调用方传入 Utility；System 聚焦编排且仅允许持有非业务执行态。
- [x] 确认 Command / Query 三层分层与访问边界（[主题 02](02-command-query-granularity.md)）及 Model 边界（[主题 04](04-model-responsibility-and-boundaries.md)）：入口命令仅路由、操作命令不发事件、原子读写唯一访问 Model；剥离 `Configure` 预算重置策略；移除空壳 `GridCellsModel`/`TilesModel`；`StateVersion` 按顶层有效变更递增 1。
- [x] 确认顶层执行门、并发串行与失败恢复（[主题 10](10-domain-calculation-and-system-boundaries.md)）：`ChessboardOperationGate` 串行排队、`AsyncLocal` 上下文防嵌套自锁、禁重入顶层入口、Gate 内提交后按序发事件；写前轻量 `ChessboardMemento` 异常自动回滚；写入前可取消、纯内存提交期不可打断；顶层入口产出 `Applied`/`NoChange`/`Rejected(reason)`/`Canceled`/`Failed`。
- [x] 确认日志与错误处理策略（[主题 09](09-logging-and-errors.md)）：三分法与单点异常记录、双端 Appender 过滤（控制台 Dev Debug/Release Info，文件常开 CQRS Trace）、`yyyyMMdd_HHmmss_fff_<pid>.log` 与 20 会话/10 MB/100 MB 容量、Command 双记录 + Query 单记录、UI 三级初始化失败、控制台边界及退出先收尾后 Flush/Dispose。
- [x] 确认业务事实 vs 本地展示状态边界、首次快照与三标识分工、载荷不可变及统一请求结果事件（[主题 01](01-ui-event-cqrs.md)）：`pageSessionId` 拦截旧会话回调、`requestId` 匹配回执、`stateVersion` 防旧快照倒退；完整快照优先且共享集合用 `ImmutableArray<T>`；所有顶层入口统一发轻量请求结果事件（方案 A）。
- [x] 确认 UI 主线程投递、初始化中途退出防呆、展示导航、动画期单槽输入预缓存及 Grid 扩缩方案（[主题 01](01-ui-event-cqrs.md) / [主题 06](06-ui-presentation-and-style-ownership.md)）。
- [x] 实施前工程核对（已实测验证）：GFramework 0.7.1 中 `ArchitectureServices` 在 `Configurator` 前缓存 `ICommandExecutor`/`IAsyncQueryExecutor`，但二者自动经 `CqrsRuntime` 的 `Legacy*DispatchRequest` 桥接调度；通过开放泛型 `IPipelineBehavior<TRequest, TResponse>`（`ExecutionTracingBehavior<,>`）配合 `ExecutionTraceScope`（`AsyncLocal`）与 `ITraceSummaryProvider` 已无侵入贯通全部顶层与嵌套 Command/Query 追踪（Command 双记、Query 单记），并同步落地双端过滤日志、文件容量上限、`OperationGate`、`InfrastructureModule` 与退出顺序修复。

产物：全部规范文档定案，执行内核与日志基础设施已落地并通过 `ExecutionKernelTests` / `SessionLoggingTests` 实测。

### 第二批：迁移棋盘完整链路（已完成核心验证闭环）

- [x] 增加 `RequestChessboardSnapshotCommand`、系统交付入口、`ChessboardSnapshotReadyEvent` 与轻量 `ChessboardRequestResultEvent`（覆盖 `Applied`/`NoChange`/`Rejected`/`Canceled`/`Failed`）。
- [x] 页面进场严格按「递增 `pageSessionId` → 屏蔽输入 → 订阅 → 等架构与展示资源就绪 → 请求快照」顺序执行；初始化中途退出或迟到主线程回调按 `MainThread.PostIfValid`（`IsInstanceValid && IsInsideTree && session == _pageSessionId`）拦截；旧版本快照不覆盖高版本状态。
- [x] 移除页面主动查询 `GetChessboardQuery` 与 `SendMoveAsync` 的 `try/finally CompleteMoveRequest` 等待逻辑，统一通过快照就绪、变化事件与请求结果事件闭环驱动，并保持单槽输入预缓存与重置立即打断清空。
- [x] 保护公共事件快照的集合所有权（`ChessboardView.Cells`、`Movements` 改用 `ImmutableArray<T>`），区分域内计算缓冲与共享事件快照。
- [x] 落实 `ChessboardOperationGate`（位于 `scripts/model/chessboard/` 并由 `UtilityModule` 注册）串行排队、`AsyncLocal` 上下文、内部无门步骤拆分（`ResetBoardAndSpawnInsideGateAsync` 使 `ApplyProfileAsync` 不重入顶层门）、写前 `ChessboardMemento` 自动回滚与门内按序发布事件，覆盖移动、重开、规则切换、快照请求及控制台入口。
- [x] 将 `SetChessboardRulesCommand` 的开发环境准入判定移入 `ChessboardStartSystem`，使入口命令保持纯粹路由并统一产出 `Rejected("EnvironmentNotAllowed")` 结果事件。
- [x] 补齐 `SetChessboardCellCommand`、`SetChessboardRemainingCommand`、`AdvanceChessboardVersionCommand`、`RestoreChessboardMementoCommand`、`GetChessboardRemainingQuery`、`CaptureChessboardMementoQuery`；保留整盘操作，派生属性不增加独立可写副本。
- [x] 按主题 10 将 `ChessboardGeometrySystem`、`ChessboardMergeSystem`、`ChessboardSpawnSystem` 迁至 `scripts/domain/chessboard/` 并去掉 `System` 后缀（`ChessboardGeometry`、`ChessboardMerger`、`ChessboardTileSpawner`），几何缓存改为 `ImmutableArray<ImmutableArray<int>>`，Utility 由调用方传入，移除测试注入后门并同步更新命令与测试。
- [x] 在 `ChessboardModel` 中新增按顶层有效变更递增 1 的 `StateVersion` 与轻量 `ChessboardMemento`；将 `Configure` 中的预算重置剥离至 `ChessboardStartSystem` 显式组合；移除未注册的空壳 `GridCellsModel` 与 `TilesModel`。

验收：真实分发链路中的写入先于通知；无效移动不生成、不扣次数、不伪报变化但产出拒绝结果事件；首帧无需视图查询；旧快照和退出后的回调不更新新会话；共享载荷不能被订阅者改写；中途异常自动回滚无残留。

先实施首次展示的事件闭环，再补执行顺序、载荷与生命周期边界。

### 第三批：迁移菜单导航（已完成）

- [x] 移除 `TitleMenu` 的三个 CLR 请求事件及 `MainPage` 的相应匿名委托订阅与直接字段引用，清零 `RepositoryConsistencyTests` 临时白名单。
- [x] 按 [主题 06](06-ui-presentation-and-style-ownership.md) 已确认的方案 A 落地展示导航通道：新增 `MainPageSection`、`NavigateMainPageSectionCommand`/`Input`、`MainPageNavigationSystem`（不持有任何 Godot 节点）与 `MainPageSectionChangedEvent`（`ChannelConstants.Ui`）；`MainPage.Events.cs` 订阅事件经 `MainThread.PostIfValid` 与 `UnRegisterWhenNodeExitTree` 驱动镜头平移，`_UnhandledInput` 返回主视图亦经导航命令保持状态一致。
- [x] 统一核查开始游戏（`IUiRouter.PushAsync`）、返回主菜单（`ui_cancel` → 导航命令）、打开与关闭设置弹窗（`ShowOptionPanelCommand` / `HideOptionPanelCommand`）入口，保留原有交互结果。

验收：继续、图鉴、选项、返回及打开棋盘均可用；UI 不发布自定义请求事件；反复打开、关闭页面不累积订阅。

### 第四批：迁移设置链路（已完成）

- [x] 将音量（Master/BGM/SFX）、分辨率、全屏、语言、重置、保存及快照入口全部改为纯路由命令并交由 `SettingsOrchestrationSystem`（配 `SettingsOperationGate`）统一编排，拆出 `WriteAudioSettingsCommand`、`WriteGraphicsSettingsCommand`、`WriteLocalizationSettingsCommand`、`ResetSettingsDataCommand`、`ApplySettingsSectionCommand` 与 `PersistSettingsCommand`。
- [x] 继续唯一复用现有 `SettingsModel<ISettingsDataRepository>`、存储仓库与三个 Godot 应用器，零第二套可写状态。
- [x] 通过 `SettingsSnapshotReadyEvent`、`SettingsChangedEvent`（`EngineApplied` + `ApplyError`）与 `SettingsRequestResultEvent`（`ModelUpdated` + `EngineApplied`）明确区分“模型目标值已修改”与“引擎已成功应用”。
- [x] 实测核对框架 `SettingsSystem.Apply<T>()` 吞异常后，由 `ApplySettingsSectionCommand` 经 `ISettingsModel.AllApplicators()` 直接触发匹配分组应用器并捕获真实异常返回 `SettingsApplyResult`；同时保留[设置研究测试](../../tests/Bladesmith2048.Tests/research/cqrs/SettingsCqrsResearchTests.cs)标注历史观测与现行生产契约的边界。
- [x] 经 [SettingsClosedLoopTests.cs](../../tests/Bladesmith2048.Tests/SettingsClosedLoopTests.cs) 覆盖控制台与 UI 共用入口，验证恢复默认全组应用、保存与跨会话重载往返。
- [x] 本地化服务（`ILocalizationManager`）与 UI 路由（`IUiRouter`）按 L6 基础设施白名单保留直入展示依赖，业务逻辑严格走命令与事件。

验收：设置真实生效、失败有可观测结果；界面中的已生效事实以事件更新，输入草稿保持本地；不存在第二套可写设置状态。

### 第五批：整理组件表现与样式装配（已完成）

- [x] 将 `Tile` 的局部样式与动画、`OptionPanel` 的入场/退场/悬停补间拆入所属分部（新建 `OptionPanel.Animations.cs`）；主文件仅保留生命周期与公开入口。
- [x] 复用已有 `AnimationPlayer`、动画资源和轨道，由分部管理播放、替换与退出生命周期。
- [x] 明确共享资源只读与实例副本的边界：`Tile` 克隆局部 `StyleBoxFlat` 不污染共享主题，接入 `NotificationThemeChanged` 缓存失效与 `_isApplyingStyle` 防重入保护，并由 `TileGenerateNativeTest` 在 Godot 4.7.2 真引擎中实测通过。
- [x] 明确同一视觉属性控制权与退出复位：`OptionPanel` 按按钮维护独占 `_hoverTweens`、`_isExiting` 幂等与 `_animationGeneration` 防迟到回调，退出树统一 `StopAnimations()`；`TitleMenu`/`OptionPanel` 异步就绪补齐 `_pageSessionId` 校验。
- [x] 公共静态外观继续由 Theme / 场景资源定义，组件按需应用局部细节。
- [x] 核查 `MainPage` 中 `WorldLayer (CanvasLayer)` / `Node2D` 节点树边界：各房间与背景按独立场景/节点显式配置样式，不依赖页面根 Theme 跨 `CanvasLayer`/`Node2D` 隐式透传。
- [x] 清理 `Grid`、`GridCell`、`Tile`、`TitleMenu`、`MainPage`、`OptionPanel` 及三间子菜单共计 21 个纯空占位分部文件（含 `.cs.uid`）及废弃模板注释，仅按真实职责保留分部。

验收：组件能够独立展示；两个实例互不污染样式；反复点击、动画替换和页面退出无迟到修改或表现残留。

### 第六批：统一名称、资源与格式（已完成）

- [x] 将 `UiPage` 模板及 `Node` 全部 8 个脚本模板中的 `[GetNode]` 私有节点字段统一为 `PascalCase`（与场景节点同名），同步 `nameof` 与信号回调示例；生产代码 `private static readonly` 统一 `_camelCase`，类常量保持 `PascalCase`。
- [x] 统一命令语义：`ToggleFullscreenCommand`/`Input` 改名为 `SetFullscreenCommand`/`Input`，`MoveCommand`/`Input` 改名为 `MoveChessboardCommand`/`Input` 并同步全部引用与 `.cs.uid`。
- [x] 按规范拆分并迁移资源目录：将 `resource/style/` 内容按类型迁入 `resource/theme/` 与 `resource/font/`，将空的 `assets/music/`、`assets/sound/` 整理为 `assets/audio/{bgm,sfx,ambience}`。
- [x] 全部 `.tres`/`.res` 资源统一为“主体前缀 + 完整角色后缀”（如 `button_rounded_<state>_style_box.tres`、`tile_dev_normal_style_box.tres`、`space_grotesk_bold_font_variation.tres`、`tile_hover_h_animation.res`），将 `knife_0.png` 改名为 `title_menu_knife_decoration.png`；保留 `project_theme.tres`、`project_bus_layout.tres` 和上游字体名称及许可证。
- [x] 全部资源改名同步了 7 个 `.tscn` 场景、`.import`、`TileTestResources.cs` 与 UID 映射，并通过 `Godot --headless --import` 二次扫描 0 报错验证。
- [x] 保留已有分析器配置，在 `.editorconfig` 补充 C# 四空格、Allman、强制大括号（`:suggestion`）、LF 与行尾规则；JSON / YAML 2 空格、XML 4 空格、GDScript Tab、`.tscn`/`.tres` 保持原生格式、`addons/**` 标为生成代码；不开启 `CS1591`。
- [x] 单独检查并同步了 `script_templates/` 下所有 `.cs` 模板与 `.cs.template`；GDScript 保持独立缩进规则。
- [x] 按纯命名/模板统一、资源目录与后缀迁移、`.editorconfig` 与资源静态守卫拆分独立提交；在 `RepositoryConsistencyTests` 新增 `res://` 路径全存在校验与资源角色后缀校验。

验收：全量构建及仓库一致性检查通过；真实场景中的节点注入、信号绑定与资源加载正确；改名后重新导入成功。

### 第七批：注释与规范守卫收尾（已完成）

- [x] 随所属批次及本批收尾清理失效注释（[GetChessboardQuery.cs](../../scripts/cqrs/chessboard/query/GetChessboardQuery.cs) 首帧说明、[UiKey.cs](../../scripts/enums/ui/UiKey.cs) 搬迁记录、`Grid`/`GridCell` 废弃注释与 21 个空分部占位示例）。
- [x] 保留数值单位、特殊值、快照所有权、执行顺序和兼容原因；未按注释行数做机械删改。
- [x] `script_templates/UiPage/` 模板收口为带 `pageSessionId` 与 `PascalCase` `[GetNode]` 的最小骨架并指向 `script_templates/Node/README.md`，保留 `Node` 模板 `meta-*` 元数据。
- [x] 将可稳定判断的规则加入仓库检查（`RepositoryConsistencyTests` 已新增 9 项静态守卫：查询与输入 `sealed class`、共享事件载荷不可变、`scripts/domain/` 纯洁性、`Model` 禁反向依赖、业务 `System` 禁互引、UI 越权拦截含局部/异步状态机变量、UI 禁自定义 CLR 事件且零临时白名单、`res://` 引用全存在及资源完整角色后缀校验）；配合 `ChessboardClosedLoopTests`、`MainPageNavigationTests`、`SettingsClosedLoopTests` 与 `GodotTests` 验证真实行为契约。
- [x] 更新 [架构规范总览](README.md) 与本清单的实施状态，列明已迁移范围、保留例外与验证结果；在 [CqrsDispatchResearchTests.cs](../../tests/Bladesmith2048.Tests/research/cqrs/CqrsDispatchResearchTests.cs)、[ChessboardCqrsResearchTests.cs](../../tests/Bladesmith2048.Tests/research/cqrs/ChessboardCqrsResearchTests.cs) 与 [SettingsCqrsResearchTests.cs](../../tests/Bladesmith2048.Tests/research/cqrs/SettingsCqrsResearchTests.cs) 明确区分历史框架观测与现行生产契约。

## 4 已登记的保留例外与后续事项

- 原 `tile.tscn` 与 `ore/ore.tscn` 的重复场景 UID 问题已随旧 Ore 场景移除解决（2026-12-07）。
- `Tile` 当前按 `Render` 释放并重建；是否引入对象池复用留待后续性能实测决定，相关注释已与真实行为保持一致。
- `Grid` 4×4↔5×5 动态扩缩暂缓至引入 5×5 玩法时按 [主题 06](06-ui-presentation-and-style-ownership.md) 预建 25 格方案实施。
- Godot 音频/图形/本地化应用器（`GodotAudioSettings`/`GodotGraphicsSettings`/`GodotLocalizationSettings`）在无头托管测试中以记录型应用器验证契约，实际音频总线与窗口切换效果在完整引擎运行时另行手测验收。
- 此前暂存的克莱因蓝技术蓝图风 UI 探索（`83b6965`）与架构迁移互不冲突，可按需继续收口或推广至主页面。

## 5 完成结论

全部七个迁移批次已于 2026-12-14 实施完毕并通过全量回归（主工程与原生宿主均 0 警告 0 错误、Godot `--headless --import` 0 报错、托管测试 388/388 通过、Godot 4.7.2 无头原生测试 12/12 通过）。
