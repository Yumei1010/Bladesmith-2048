# 四个实际项目的架构样本研究

研究日期：2026-12-11。

研究范围：读取生产调用链、装配、相关规格和代表性测试源码，未构建、运行测试或启动游戏。下文的行为判断来自静态代码，交错风险来自控制流推导。

## 1 检出基线与证据范围

| 项目 | 分支 / HEAD | 检出情况 | 本轮重点 |
| --- | --- | --- | --- |
| My-GFramework-Godot-AVG-Template | `main` / `722835b9cfd3b1420b9223adac704545a048f62c` | 研究时工作区干净；GFramework 0.0.177 | 剧本调度、对话与分支等待、背景转场、存档接口 |
| My-Shattered-Pixel-Dungeon | `gemini-neon/m1-core-accelerated` / `d815c818a676816c4af3ab6dd40544d2d3cf14a9` | 研究时工作区干净；GFramework 0.7.1 | 会话根操作、算法内核、地牢业务与持久化接线、事件和线程边界 |
| Twenty-four | `main` / `1c65ee34fd784af0f19c876fbd463bc32e1fd6b3` | 研究时工作区干净；GFramework 0.0.177 | 选择器、计算模式、牌桌排序与布局、节点注册及动画 |
| yrdk.ymzc | `dev/Chapter123456` / `ee888e7be19b0aa3e31ab31052aa868e3464f118` | 工作区已有 CG 画廊等未提交修改；所读主链路以当前文件为准 | GDScript 指令解析、章节宿主、小游戏、演出完成与存读档 |

跨仓库链接按这些仓库与 Bladesmith 位于同一父目录组织，表中版本用于定位研究基线。

样本背景：

- AVG 模板的 [README](../../../../My-GFramework-Godot-AVG-Template/README.md) 记载其由 Twenty-four 经通用模板演化而来，两者具有共同的架构来源。
- 地牢项目的 [README](../../../../My-Shattered-Pixel-Dungeon/README.md) 记载其重建参考 Bladesmith。本研究重点比较执行边界的具体实现和回归用例。
- 地牢项目的 README、AGENTS 和部分架构 / 契约文档描述较早阶段，当前分支已包含随机、寻路、FOV、地牢玩法和存读档代码。新增部分的独立验收状态本轮未核对。
- `yrdk.ymzc` 的主要运行链由 GDScript 节点实现，比较重点是完成信号、状态归属和章节生命周期。

## 2 AVG 模板：用完整剧本流程观察职责和等待

### 2.1 剧本推进与对话

已读链路：

```text
StoryPage 输入 → StoryAdvanceCommand → StoryEngine.Advance
StoryEngine.PlayLoop → TalkPlayCommand → TalkSystem.PlayAsync
  → TalkPlayedEvent → TalkView 创建打字 Tween
  → Tween 完成发送 TalkSetRevealedCommand
  → 下一次推进输入结束 WaitForAdvance
```

源码入口：[StoryEngine](../../../../My-GFramework-Godot-AVG-Template/global/StoryEngine.cs) 的 `PlayLoop` / `Advance` / `WaitForAdvance`；[TalkSystem](../../../../My-GFramework-Godot-AVG-Template/scripts/system/talk_system/TalkSystem.cs) 的 `PlayAsync`；[TalkView](../../../../My-GFramework-Godot-AVG-Template/scripts/entities/talk_view/TalkView.cs) 的 `StartTypewriter`。

- 总体剧本进度与某一句对话的表现分开；打字 Tween 由 View 创建，叙事推进由引擎等待。这是有业务语义的分工。
- 正常路径中，`PlayAsync` 一直等待玩家推进；Stop 也会解除等待，但调用方未区分这两种终态。表现开始、文字显示完毕、允许下一句是不同的时点。
- 代码存在 `StoryEngine → TalkSystem → StoryEngine` 的双向系统引用，TalkSystem 直接读写 TalkModel；这些依赖与 Bladesmith 的消息协作约定不同。
- `StoryEngine` 同时继承 CanvasLayer 并实现 ISystem，合并了节点生命周期与剧本调度职责。

### 2.2 背景与分支的完成条件

[BackgroundSystem.Change](../../../../My-GFramework-Godot-AVG-Template/scripts/system/background_system/BackgroundSystem.cs) 先派发背景事件，再在需要等待时固定延迟 0.5 秒；[BackgroundView.Change](../../../../My-GFramework-Godot-AVG-Template/scripts/entities/background_view/BackgroundView.cs) 独立创建 0.5 秒 Tween，返回 Task 没有等待其结束。

这条链路通过相同的时长约定衔接业务和表现。系统等待固定时间，视图独立播放 Tween；资源缺失、Tween 替换和页面退出需要各自的完成或失败结果。

[BranchSystem.ShowAsync](../../../../My-GFramework-Godot-AVG-Template/scripts/system/branch_system/BranchSystem.cs) 使用 TaskCompletionSource 等待选择，然后发送字段命令更新分支；其顺序是先发送 BranchShownEvent，再订阅 BranchChosenEvent。如果显示事件的订阅者同步给出选择，该回复会早于完成订阅。这个交错说明应先建立完成观察者，再触发动作。

### 2.3 状态与存档的证据边界

[GetStoryStateQuery](../../../../My-GFramework-Godot-AVG-Template/scripts/cqrs/story/query/GetStoryStateQuery.cs) 返回的分支集合直接引用 Model 列表，而 [GetTachieStateQuery](../../../../My-GFramework-Godot-AVG-Template/scripts/cqrs/tachie/query/GetTachieStateQuery.cs) 会复制字典。两种返回值分别具有共享可变列表和独立字典的所有权语义。

[SaveSystem](../../../../My-GFramework-Godot-AVG-Template/scripts/system/save_system/SaveSystem.cs) 包含槽位 JSON 读写，但 SaveData 未保存当前指令下标，Restore 重新调用 LoadAndPlay。精确恢复播放现场需要补充指令位置、分支和演出状态的保存与恢复。

## 3 Twenty-four：原子能力组合与表现服务并存

### 3.1 选择器是可复用组合的正面样本

已读链路：

```text
SelectorAddElectCommand → SelectorSelectSystem.Add
  → 查询已选列表 / 容量
  → 判断重复、淘汰旧项、加入新项
  → ApplySelectorElectCommand 替换 Model 列表
  → SelectorSelectChangedEvent 通知取消与选中
```

源码入口：[SelectorSelectSystem](../../../../Twenty-four/scripts/system/selector/SelectorSelectSystem.cs)、[ApplySelectorElectCommand](../../../../Twenty-four/scripts/cqrs/selector/command/ApplySelectorElectCommand.cs)、[SelectorModel](../../../../Twenty-four/scripts/model/selector/SelectorModel.cs)。

- System 掌握容量与淘汰策略，原子写命令只负责替换列表；Add、Remove、Clear 和 SetCapacity 可以复用同一个写能力。
- 多个 System 围绕同一个 Model 提供能力。
- [GetSelectedIdsQuery](../../../../Twenty-four/scripts/cqrs/selector/query/GetSelectedIdsQuery.cs) 直接返回内部 List，调用方与 Model 共享同一个可变集合。
- 当前链路使用同步调用。采用异步组合时，需要重新定义读改写过程的执行边界。

### 3.2 布局和动画系统属于表现服务

[DeckLayoutSystem](../../../../Twenty-four/scripts/system/deck/DeckLayoutSystem.cs) 保存 Poker / Panel 映射，调整节点顺序、计算位置并发送动画命令；[PokerAnimationSystem](../../../../Twenty-four/scripts/system/poker/PokerAnimationSystem.cs) 持有节点、材质和 Tween，并直接修改表现对象。

这些 System 集中管理表现能力，依赖节点及其生命周期；选择器 System 则组织业务规则和模型写入。

`DeckLayoutFinishedEvent` 在目标位置命令派发后立即发送，动画代码只创建 Tween。该事件表示目标位置已派发，Tween 在之后继续播放。Bladesmith 应分别定义布局目标和动画完成事件的语义。

### 3.3 跨领域规则不宜隐含在视图是否存在中

当前 [CalculatorChangeModeCommand](../../../../Twenty-four/scripts/cqrs/calculator/command/CalculatorChangeModeCommand.cs) 写入模式并发事件；[Selector.Events](../../../../Twenty-four/scripts/entities/selector/Selector.Events.cs) 收到该事件后发送容量调整命令。

该容量同步路径依赖 Selector 视图订阅者。若容量属于模式切换的业务规则，应纳入业务编排；若容量只限制当前界面的选择，应归入展示会话。

计算器还有 [CalculatorSystem](../../../../Twenty-four/scripts/system/calculator/CalculatorSystem.cs) 的模式注册表，以及 [AddMode](../../../../Twenty-four/scripts/entities/calculator/mode/AddMode.cs) 等独立计算类型。这些计算类型位于 entities 目录，运算本身使用牌面数据。现有 [BinaryModeTests](../../../../Twenty-four/tests/Time-To-Twenty-four.Tests/entities/calculator/mode/BinaryModeTests.cs) 等测试主要验证运算语义，不覆盖整个选择器、牌桌和 UI 闭环。

## 4 地牢项目：独立算法与会话执行边界

### 4.1 根操作管理执行与通知

已读链路：

```text
异步业务 Command → RunSessionSystem 根操作
  → RunOperationGate 获取互斥执行权
  → 校验 RunId / 生命周期 / 版本余量
  → 执行内部 Command / Query 或受管理的操作体
  → 固定本次结果与快照
  → 发布会话变化 / 请求结果
  → 释放执行权
```

源码入口：[RunOperationGate](../../../../My-Shattered-Pixel-Dungeon/scripts/system/run/RunOperationGate.cs)、[RunSessionSystem](../../../../My-Shattered-Pixel-Dungeon/scripts/system/run/RunSessionSystem.cs) 的 `ExecuteSerializedOperationAsync` / `ExecuteRootOperationAsync`。

- Gate 保存的是执行租约、阶段和延迟通知队列；业务身份、版本、生命周期仍由 Model 持有。这为“System 允许持有哪些非业务状态”提供了明确样本。
- 内部原子 Command / Query 不重新获取同一根操作执行权；执行体中误嵌套的外部入口会被识别并延迟发布拒绝结果。
- 根操作观察模型变更标记和显式 scope，区分写入前取消与部分写入失败。进行中的局在部分写入失败后转入 Faulted，封锁后续正常输入。
- 会话通知阶段仍持有执行权；结果事件已经派发后订阅者抛错，不再发送第二个终态结果。
- Gate 使用 SemaphoreSlim 实现互斥。注释中的 FIFO 语义缺少本轮验证，严格到达顺序和公平性需另行核对。

[RunContractDispatcherTests](../../../../My-Shattered-Pixel-Dungeon/tests/My-Shattered-Pixel-Dungeon.Tests/run/RunContractDispatcherTests.cs) 的 CT03 / CT04 / CT05 及后续 Rework 用例，分别针对快照隔离、顶层并发与内部组合、部分写入失败和重复终态通知。这些断言具体描述了各执行边界的预期行为。

### 4.2 算法内核没有被强制注册为 System

[GridPathfinder](../../../../My-Shattered-Pixel-Dungeon/scripts/world/pathfinding/GridPathfinder.cs) 接收尺寸、起终点和通行掩码，同步返回路径结果，不依赖 Godot、Model 或 CQRS。随机内核也有 [JavaRandomStream](../../../../My-Shattered-Pixel-Dungeon/scripts/world/random/JavaRandomStream.cs) / [RuleRandomContext](../../../../My-Shattered-Pixel-Dungeon/scripts/world/random/RuleRandomContext.cs) 等独立类型。

领域归属、状态拥有者和架构注册是三个设计选择。寻路类提供独立计算，随机内核拥有流内部状态；业务接入层决定随机流的单局归属和消费边界。

[GridTerrainAndPathfinderTests](../../../../My-Shattered-Pixel-Dungeon/tests/My-Shattered-Pixel-Dungeon.Tests/pathfinding/GridTerrainAndPathfinderTests.cs) 读取 R-001 原版参考夹具；[RandomSessionIntegrationTests](../../../../My-Shattered-Pixel-Dungeon/tests/My-Shattered-Pixel-Dungeon.Tests/random/RandomSessionIntegrationTests.cs) 覆盖单局绑定、安全点恢复与装饰随机隔离。两组测试分别覆盖算法一致性和业务接线。

### 4.3 新增玩法的依赖与通知边界

[DungeonGameplaySystem](../../../../My-Shattered-Pixel-Dungeon/scripts/system/dungeon/DungeonGameplaySystem.cs) 直接取得 RunSessionSystem，并在操作体中直接访问多个 Model。它与架构文档中的兄弟系统依赖限制和消息访问约定存在差异，需要在迁移时明确采用的规则。

此外，通用会话结果在根操作内通知，DungeonSnapshotReadyEvent / DungeonStateUpdatedEvent 则在该系统等待根操作返回之后发送；RequestDungeonSnapshotAsync 自身直接读取状态。因此，地牢快照读取、域事件投递和根操作通知具有不同的排序边界。不可变载荷的所有权和事件投递顺序应分别设计。

[RunPersistenceSystem.SaveActiveRunAsync](../../../../My-Shattered-Pixel-Dungeon/scripts/system/persistence/RunPersistenceSystem.cs) 在根操作内检查 AwaitingInput、无挂起动作、英雄存活和随机栈深度 1，再捕获存档并调用存储接口。这些条件共同定义了该游戏允许保存的业务安全点。

[ProjectPage.Events](../../../../My-Shattered-Pixel-Dungeon/scripts/ui/page/project_page/ProjectPage.Events.cs) 将事件处理延迟到主线程，并再次检查节点有效、进树状态和请求标识。该页面展示了事件到节点更新之间的线程与生命周期适配。

## 5 yrdk.ymzc：用章节、小游戏和存档观察跨生命周期协作

### 5.1 指令解析与章节宿主

已读链路：

```text
CommandParser.execute_command → EventParser.work
  → 先观察 ChapterTool.event_completed
  → event_requested → 章节事件管理器选择处理器
  → 执行演出 / 小游戏 → completed
  → ChapterTool.event_completed → 解析器继续下一条
```

源码入口：[CommandParser](../../../../yrdk.ymzc/scene/command_parser/command_parser.gd)、[EventParser](../../../../yrdk.ymzc/scene/command_parser/parser/event_parser.gd)、[EventBaseManager](../../../../yrdk.ymzc/scene/chapter/template/chapter_manager/event_base_manager.gd)、[ChapterBase](../../../../yrdk.ymzc/script/core/chapter/chapter_base.gd)。

- 主解析器决定指令顺序，章节宿主提供资源与具体演出。章节特有事件通过处理器表扩展。
- EventParser 在发出请求前建立完成观察者，防止同步完成早于 await；[BackgroundParser](../../../../yrdk.ymzc/scene/command_parser/parser/background_parser.gd) 也采用该顺序。
- 完成信号位于 ChapterTool，依赖顺序执行。并行播放或跨章节等待需要请求匹配、取消和释放机制。
- [SignalPromise](../../../../yrdk.ymzc/global/signal/signal_promise.gd) 实现了提前订阅。将它用作公共等待设施前，需要验证 ID 过滤、断连和节点退出语义。

背景路径另有明确对照：[ChapterTool.change_background](../../../../yrdk.ymzc/global/tool/chapter_tool.gd) 在配置要求等待时 await 实际 Tween.finished，再发送完成信号。该完成条件对应实际 Tween 的结束；资源失败、Tween 替换和退出需要另外结算。

### 5.2 小游戏规则、表现结束和章节分支是三个边界

[rules.gd](../../../../yrdk.ymzc/scene/chapter/minigames/rules.gd) 用 RefCounted 类型保存局部游戏状态，提供 reset / tick / 操作方法；规则可在没有场景贴图的情况下推进时间。[rules_test.gd](../../../../yrdk.ymzc/scene/chapter/minigames/tests/rules_test.gd) 直接实例化规则，验证引导前不计时、超时、重复操作、阶段前置和重开等语义。

[chapter_minigame.gd](../../../../yrdk.ymzc/scene/chapter/minigames/chapter_minigame.gd) 的 check_result 先把规则终态转成表现结果，再通过 acknowledge 发出 resolved；[ChapterMinigameBridge.play](../../../../yrdk.ymzc/scene/chapter/minigames/bridge.gd) 创建游戏、等待结果、隐藏回收并返回字典；[Chapter6GamePlayManager](../../../../yrdk.ymzc/scene/chapter/sixth/chapter6/chapter_manager/chapter_6_game_play_manager.gd) 再决定继续剧情、死亡提示或重试。

规则判胜、结果演出确认和章节接续分别由规则对象、小游戏节点和章节管理器负责。

Bridge 先调用 start，再等待 resolved，因此同步终止和宿主退出是需要补充的等待场景。结果使用字典，迁入 C# 时应定义成功、失败、取消和启动错误的类型。

### 5.3 存档恢复面对的是一组事实

[SaveManager.save_data](../../../../yrdk.ymzc/global/manager/save_manager.gd) 组装指令位置、分支、文本回顾、背景、立绘、道具与音频状态；有旧数据时先深复制，再只在存档副本上写槽位。存档页另有轻量索引与 slot_index_revision，避免仅为列表展示反复读取完整历史。

同文件的 jump_to_readed 构造内存恢复数据，复用整章重载链路；[CommandParser.archive_load](../../../../yrdk.ymzc/scene/command_parser/command_parser.gd) 恢复表现和道具，并处理重播台词造成的回顾重复。

索引、缓存、剧情位置和表现恢复各有生命周期。slot_index_revision 标记存档列表变更，世界状态版本需要另行定义。文件写入原子性、损坏恢复和全章节恢复正确性超出本轮核对范围。

## 6 对 Bladesmith 规范讨论的影响

| 讨论问题 | 实际样本 | 需要确定的设计 |
| --- | --- | --- |
| System 的拆分 | 选择器、表现系统、地牢会话与算法 | 各职责的依赖、生命周期和装配方式 |
| 原子 Command 的复用 | 共享列表写入、剧本字段命令 | 复用场景、写入约束和完整业务边界 |
| 状态归属 | Model、规则对象、注册表、Gate | 权威事实、局部规则状态、缓存和执行信息的拥有者 |
| 载荷所有权 | 内部列表引用、不可变快照 | 修改权限、消费者隔离和历史结果稳定性 |
| 完成条件 | 背景延时、布局事件、小游戏确认 | 请求接受、状态完成、表现完成和保存成功的区别 |
| 业务与 UI 协作 | 模式事件经视图更新容量 | 必须成立的业务规则与本地展示策略分别由谁执行 |
| 并发与失败 | 根操作、通知回调、部分写入测试 | 保护范围、请求排序、嵌套入口和失败恢复 |
| 生命周期与恢复 | 对话等待、章节重载、小游戏回收 | 取消、迟到结果识别和恢复所需状态 |

这些设计问题与现有 [架构规范](../../architecture/README.md) 衔接，由各主题记录讨论结论。

## 7 设计建议与下一步讨论

基于样本提出以下建议：

1. **按领域职责实现计算，按使用方式决定注册。** 地牢的独立算法和 yrdk 的无场景规则对象，可以通过明确输入输出复用；需要服务生命周期、替换或共享时再确定装配方式。
2. **System 的边界应明确依赖和承诺。** 节点注册表与会话执行门都是状态，但生命周期、线程要求和故障后果完全不同；需要分别定义共享范围、线程要求和故障处理。
3. **完整流程的定义应覆盖失败和完成语义。** 读、算、写、发事件只是成功路径；业务拒绝、无变化、写入后异常、通知失败、页面退出和表现取消分别由谁结算，需要成为可检查的契约。

建议下一轮直接以 Bladesmith 的“移动、重开、规则切换”三条现有链路讨论以下问题：

- 哪个范围保证业务状态读取和修改的顺序，哪些请求可以进入；内部步骤如何复用而不重复排队？
- 合并与生成返回哪些结果；Model 保存哪些事实，哪些中间结果直接通过参数 / 返回值交付？
- 棋盘变化事件承诺哪一时点；移动已完成但 Tween 仍在播放时，下一输入属于业务排队还是页面表现策略？
- 拒绝、无变化、取消与部分失败分别如何结束调用和 UI 等待；需要哪些真实闭环用例作为验收依据？

后续规范按“实际用例 → 当前调用链 → 状态 / 完成 / 失败边界 → 设计与代价 → 验收场景”组织。讨论结论写入对应主题，实施任务进入迁移清单。
