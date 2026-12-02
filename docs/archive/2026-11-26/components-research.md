# 通用组件审查与重构研究

状态：历史首轮研究，基线为 2026-11-26 的 `01d74af`。文中的“当前缺陷”“生产修复尚未实施”和文件行号描述该基线；后续实现与纠错见 [实施后审查](components-review.md)。研究测试和现有代码可能已经更新，不应照旧观察再次判断缺陷仍然存在。

`scripts/component` 的主要问题是执行生命周期、失败结果和状态所有权尚未形成完整契约。建议保留动作队列与层级状态机的轻量内核，拆开输入改键的策略和引擎适配，将行为树执行逻辑从 Godot 节点中分离，并先解决补间播放的完成与取消协议。

本研究承接 [CQRS 组合研究](cqrs-research.md)。组件内部的逐帧推进和执行游标不必全部转换为 Command、Query、System 或 Model；业务操作的入口、状态写入和完成事件仍由业务层组织。

交给协作模型实施时使用 [通用组件重构执行报告](components-plan.md)，其中已收敛默认契约、分批范围、验收和研究测试迁移规则。

## 1 范围与使用现状

| 项目 | 基线 |
|---|---|
| 审查日期 | 2026-11-26 |
| 游戏提交 | `01d74af` |
| 框架与引擎程序集 | GFramework 0.7.1，GodotSharp 4.7.2 |
| 研究范围 | 当前组件、直接调用者、现有测试、已安装框架的 XML 与反编译实现 |
| 状态 | 首轮审查及 12 项托管实验完成，生产修复尚未实施 |
| 修改范围 | 新增研究文档和隔离的特征实验；生产实现和上游仓库未修改 |

| 组件 | C# 文件数 | 行数含注释 | 当前接入情况 | 建议 |
|---|---:|---:|---|---|
| `action_queue` | 1 | 189 | 仅测试，生产侧没有实例化 | 保留纯逻辑内核，修复收尾与失败通知 |
| `hierarchical_state_machine` | 5 | 311 | 仅测试 | 保留现有形态，补拓扑和重入约束 |
| `behavior_tree` | 13 | 742 | 无业务调用和场景挂载；现有测试仅覆盖上下文与黑板 | 分离纯执行内核和 Godot 场景节点 |
| `tween_tree` | 6 | 325 | 无业务调用、场景挂载和专门测试 | 保留 Godot 专用编排，统一播放所有权 |
| `input_rebind` | 3 | 541 | UtilityModule 注册；尚无生产侧捕获调用链 | 优先收敛输入策略、校验和适配边界 |

共有 28 个 C# 文件、2108 行。输入改键目前只是注册了基础设施，不能据此认为完整改键功能已接入。行为树和动画树缺少执行测试，也不能用现有全项目测试通过代替它们的生命周期验收。

通用模板 `My-GFramework-Godot-Template` 中，`TweenTree` 和 `ParallelNode` 与本项目的差异主要是命名空间；HSM 的挂载与生命周期逻辑也相近。`ActionQueue` 在本项目增加了调度器入口，收尾结构仍相近。`Template-Studio` 同样包含这些组件。后续应按具体问题和版本回流补丁，避免整目录覆盖。

## 2 结论与证据分级

“已复现”指使用当前组件和实际框架类型的托管实验；“静态确认”指能给出完整代码交错或调用路径，但尚未由实验覆盖；“引擎待验”涉及 Godot 原生帧调度、对象释放和信号。契约选择单独列出，不将所有设计取舍归为缺陷。

以下优先级用于安排正式接入组件之前的工作。当前没有证据表明这些预备组件已经导致线上业务故障。

| 编号 | 优先级 | 问题 | 证据级别与入口 |
|---|---|---|---|
| A1 | P1 | 失败事件订阅者抛错会阻止已有等待任务完成 | 已复现；[ActionQueue](../../../scripts/component/action_queue/ActionQueue.cs#L186) |
| A2 | P1 | 结束检查与空闲状态切换分属两个临界区，可能遗留无人执行的步骤 | 静态交错；[ActionQueue](../../../scripts/component/action_queue/ActionQueue.cs#L146) |
| H1 | P1 | 自挂载和祖先循环未被拒绝 | 已复现挂载，不启动循环；[HierarchicalStateMachine](../../../scripts/component/hierarchical_state_machine/HierarchicalStateMachine.cs#L117) |
| H2 | P2 | Enter 回调重入 Stop 后仍继续启动子机并通知切换 | 已复现；[HierarchicalStateMachine](../../../scripts/component/hierarchical_state_machine/HierarchicalStateMachine.cs#L188) |
| H3 | P2 | 运行中替换子机留下仍在运行的旧子机 | 已复现；[HierarchicalStateMachine](../../../scripts/component/hierarchical_state_machine/HierarchicalStateMachine.cs#L129) |
| I1 | P2 | 合法 JSON 中的 null 节点绕过错误处理并抛异常 | 当时已在 `InputBindingSnapshotFile.cs` 复现；该文件后续已拆分，当前相关职责见 [InputBindingSnapshotCodec](../../../scripts/component/input_rebind/InputBindingSnapshotCodec.cs) |
| I2 | P2 | 冲突预览范围与框架实际交换范围不同 | 已复现策略与存储边界；[InputRebindService](../../../scripts/component/input_rebind/InputRebindService.cs#L128) |
| I3 | P2 | 按设备捕获与框架的全局主绑定语义不一致 | 已复现策略与存储边界；[InputRebindService](../../../scripts/component/input_rebind/InputRebindService.cs#L134) |
| B1 | P2 | 一次并行任务场景下，已成功子节点被重复执行，缺少终态记忆与中止协议 | 静态推演，需确定节点语义；[ParallelNode](../../../scripts/component/behavior_tree/ParallelNode.cs#L47) |
| B2 | P2 | 动态增删子节点后，记忆下标可能跳过仍在执行的节点 | 静态确认；[SequenceNode](../../../scripts/component/behavior_tree/SequenceNode.cs#L28) |
| T1 | P1 接入前 | 重播、终止和释放缺少 PlayAsync 等待者的完成协议 | 引擎待验；[TweenTree](../../../scripts/component/tween_tree/TweenTree.cs#L87) |
| T2 | P2 | 基类引用调用 Play 绕过根节点的播放管理 | C# 静态确认；[TweenNode](../../../scripts/component/tween_tree/TweenNode.cs#L59) |

## 3 动作队列

### 3.1 先完成队列结果再处理观察者

A1 的触发链是：步骤失败，队列清理，`OnStepFailed` 订阅者抛异常，`idle.TrySetException` 无法执行。队列显示已空闲，之前保存的等待任务却一直未完成；异常通知反过来破坏了队列本身的完成协议。

修复时必须保证等待结果一定结算，并定义观察者异常的处理方式。只把事件换到 `TrySetException` 后仍不足以决定事件异常的去向；应明确隔离、记录还是另行交付，同时保留原步骤异常。完成源适合使用异步续体，避免用户续体在队列收尾栈内同步执行。

### 3.2 在同一临界区交接执行权

A2 可由以下代码交错直接推导，首轮不使用随机压力测试代替复现：

1. 执行线程在锁内看见 `_pending.Count == 0`，退出锁并跳出循环。
2. 入队线程取得锁，加入新步骤；此时 `_isRunning` 仍为 true，因此不启动执行器。
3. 执行线程再次取得锁，将 `_isRunning` 设为 false 并结束。

最终存在待执行步骤，却没有执行器；已有等待者还可能得到成功。失败后清空与最终收尾之间也存在类似窗口。

“没有剩余步骤”和“交还执行权”应在同一次持锁操作内完成；入队方必须能准确决定自己是否启动新一轮执行。不要简单在函数末尾再次调用 `RunAsync`，以免引入两个执行器或跨轮次的等待关系。

### 3.3 区分链的完成与队列空闲

当前同步失败的步骤可能在 `Enqueue` 返回前就已结束，之后的 `WaitUntilIdleAsync` 直接返回成功。空闲通知可以采用这种语义，但不应再被描述为可靠的步骤结果交付。

建议先选择一个清楚的用途：

- 有前置关系的演出步骤链：保留失败后丢弃剩余步骤的策略，提供一次链执行的结果。
- 独立请求的串行执行：每个请求应有自己的完成结果，一个失败不应默认删除其他请求。

当前组件优先定位为第一种，暂不增加通用调度器基类。业务 CQRS 的顶层隔离应独立设计，尤其不能将嵌套命令再次排入同一队列后等待自身。

调度器只决定步骤如何被调用，不保证任意异步步骤的所有续体都在 Godot 主线程。相邻 `MainThread` 的注释称 Godot 没有同步上下文，但安装的 GodotSharp 存在 `GodotSynchronizationContext`，本项目 `.editorconfig` 也要求保留同步上下文。这部分说明应与实际引擎验证一起更新。

## 4 层级状态机

### 4.1 保留纯逻辑实现并冻结运行拓扑

HSM 本身已经是纯 C#，无需再抽一层“核心”。主要缺少的是结构约束与生命周期契约。

`AttachSubMachine` 只检查子机是否属于其他父机，未拒绝自身或祖先。H1 的实验只检查形成的 Parent 图，不调用 `Start` 制造进程级栈溢出。修复应在挂载前完成环检测，并保证失败不改变任何已有关系。

H3 中，运行中覆盖 `_subMachines[state]` 不退出旧子机、不解除旧 Parent，也不进入新子机。最低成本的方案是运行期间禁止结构变更；若以后确有热替换需求，再提供显式替换操作，统一负责退出、解绑、绑定和进入。

注册、映射和转换也应统一身份规则。目前 `_states.Contains` 与 Dictionary 使用默认相等语义，`Transition.ShouldTransition` 却使用引用相等。建议对状态实例统一使用引用身份，并在启动前验证转换端点和挂载状态均已注册。若保留自动注册，应明确其规则。

### 4.2 规定生命周期回调中的重入行为

H2 中，父状态 `Enter` 调用 `Stop` 后，原来的 `ChangeState` 仍继续启动子机。结果是父机不运行、子机仍运行，并且切换事件仍被发出。

建议先采用易验证的契约：切换过程禁止递归调用 `Start`、`Stop` 和修改结构；回调中产生的状态切换意图进入显式的待处理槽，在当前切换完成后处理。也可以选择全部拒绝并抛英文异常，但不能任由半次切换继续执行。

`Enter`、`Exit` 或条件抛异常后的状态也要明确：停止机器并交付错误，或进入显式故障状态。首轮不承诺回滚任意用户回调的外部副作用。

父子转换优先级、重复 `Start` 是否表示重启、父状态是否同时接收 Process，均属于可选择的语义。现实现为先更新子机再检查本机转换，且只处理叶状态；不要在修复拓扑问题时顺带改变这些行为。

## 5 输入重绑定

### 5.1 分离捕获策略与引擎事件转换

当前服务同时负责动作发现、捕获会话、Godot 输入解析、冲突提示、存储修改及文件持久化。构造时不传动作集合还会直接读取全局 InputMap。它虽然实现 IUtility，但职责已经超过简单的工具包装。

建议保留唯一的框架绑定存储，将服务收敛为三个边界：

| 边界 | 职责 | 依赖 |
|---|---|---|
| 捕获与改键策略 | 会话、允许动作、设备范围、冲突决策、改键结果 | 基本类型与 IInputBindingStore |
| Godot 输入适配 | InputEvent 过滤、按键回显、摇杆阈值、事件消费、动作发现 | Godot 与公开的绑定转换能力 |
| 快照格式与仓储 | 完整校验、版本、编码、读取与保存错误 | 纯序列化与项目已有存储接口 |

不要为每个方法增加接口。先提供可直接接受 `InputBindingDescriptor` 的纯逻辑改键入口，再由 Godot 适配器调用它，才能直接测试成功、冲突和失败路径。

### 5.2 统一冲突范围和替换粒度

I2 的具体例子是：允许改键列表只有 `jump`，存储中还存在占用目标按键的 `ui_accept`。`FindConflict` 返回 null，随后实际框架 `SetPrimaryBinding(..., true)` 却可能交换 `ui_accept`。提示和实际修改范围不一致。

I3 的框架依据来自安装的 GFramework.Game 0.7.1 实现：交换时取动作整个绑定列表的第一个元素作为旧绑定，并非当前捕获设备的主绑定；新绑定插到列表头部，其他不同绑定继续保留。实际实验中，jump 原有键盘 Space 和手柄 0，改成 fire 占用的手柄 1 后，fire 的手柄绑定消失、改获 Space，jump 的旧手柄 0 则仍保留。因此不能直接推导“手柄改键会对称交换双方的旧手柄绑定”，也不能推导旧按键已经失效。

应先明确默认策略：以动作和设备为替换单位，保留其他设备绑定；禁止静默改动保留动作；返回所有实际受影响的动作。冲突预览与提交必须使用相同的等价判定和范围，不能只比较 Code、仅查询白名单，再交给全局交换完成提交。

这属于项目策略与框架现有能力的适配问题。上游可以考虑提供按设备替换和可观测的改键结果，但不宜直接修改现有 SetPrimaryBinding 的兼容语义。

后续执行方案复核还确认了原生写回边界：安装版本的 GodotInputBindingStore 写回快照时，后端逐动作清空事件再按描述符重建。描述符不能无损保存修饰键和设备细节，因此完整快照导入不能作为“无关动作保持原样”的依据。执行方案要求增加窄定向提交，只触及受影响动作和设备组，并用原始 InputEvent 验证；此项来自反编译实现，尚未原生运行验证。

### 5.3 在提交前完成结构校验

I1 中，`{"Actions":{"jump":null}}` 和绑定列表中的 null 都是合法 JSON，但前者在 LINQ 抛 ArgumentNullException，后者在 `FromDto` 抛 NullReferenceException，超出当前仅捕获 JsonException 的范围。实验也确认 `"Device":"999"` 可以成为未定义枚举值。当前未验证设备、种类、Code 和 AxisDirection 的一致性。

建议序列化入口返回明确的成功或错误信息；先验证整个快照，再执行导入。非法绑定不能默默过滤后变成“该动作无绑定”，因为 ImportSnapshot 的语义是替换当前绑定，部分或空快照可能清除其他动作。

文件层应定义损坏、版本不支持和 IO 失败的结果，并复用现有存储能力。格式校验与文件读写可以分开，暂不建立第二套通用存档框架。

本地工厂还复制了框架内部 Code 格式。安装的 GodotInputBindingCodec 使用 InvariantCulture，并在 PhysicalKeycode 为零时回退 Keycode；本地实现未完整沿用这些规则。实验将当前文化的负号设为 `~` 后，工厂生成 `joy-axis:0:~1`，偏离固定协议 `joy-axis:0:-1`。这里已复现的是本地编码变化，原生 codec 尚未调用。优先推动上游公开稳定的转换入口，短期适配应补格式一致性测试。修饰键和多个手柄的支持范围也应显式说明。

`RebindableActions` 直接暴露内部 List，实验可通过转型增删条目而改变 BeginCapture 的允许范围。应返回只读包装或不可变集合；它是状态所有权问题，不需要上升为安全权限系统。

## 6 行为树

### 6.1 补齐一次执行的生命周期

B1 的静态例子是 `Parallel(RequireAll)[发射一次并返回 Success, Wait(1秒)]`。当前每帧重新执行所有子节点，等待期间会反复发射。若要表示一次并行任务，应记住各子节点的终态，仅推进 Running 子节点；若要表示每帧响应式评估，应单独命名并规定动作幂等性，不能混用同一默认含义。

父节点提前失败或成功时，尚在 Running 的子树也没有统一中止入口。例如并行节点一边累计 Repeat 次数，另一边失败，下一次执行会接着使用上次计数。现有 `ResetWait`、`ResetRepeat` 不能替代向整棵子树传播的生命周期协议。

建议先定义 `Execute(context)`、`Abort(context)`、`Reset()` 的职责，再考虑是否需要 Enter/Exit 钩子。停止、重启、父节点短路和对象复用都必须落到同一套规则。黑板是否清空由明确的重启选项决定，不能隐式清除业务引用。

### 6.2 让执行图稳定且可测试

B2 的例子是 `Sequence[A,B,C]` 已在 C 上返回 Running；随后移除 B。下次执行时旧下标等于新长度，直接返回 Success，跳过仍在运行的 C。若子节点执行过程中移除自己，失败日志再次按下标读取子节点还可能越界。

优先选择运行期间冻结执行图、停止后重建，而不是在每次树修改时尝试修复全部游标。若动态编辑确有需求，应按节点身份保留活动位置，并明确被删除的 Running 节点怎样中止。

`ActionNode.SetAction` 和 `ConditionNode.SetCondition` 的两个委托槽还存在覆盖问题：先设置带上下文委托，再设置无参委托时，旧上下文委托仍有优先权。应只保留一个执行槽，或者每次设置时清除其他槽。

根节点目前只执行第一个子节点，多余子节点被静默忽略；嵌套 BehaviorTree 默认都 AutoTick，可能通过父树和自身 Process 重复推进。场景适配层应验证根和装饰器的子节点数量，并只允许一个帧驱动者。手动 Tick 应要求显式时间步，避免默认 delta 为零让等待节点永不推进。

### 6.3 分离执行内核和 Godot 场景适配

现有 IBehaviorNode 已经不依赖 Godot，但复合节点仍直接依赖 BehaviorNode 子列表。建议让 Sequence、Selector、Parallel、Repeat、Wait 的执行逻辑依赖 IBehaviorNode；Godot 节点只负责导出配置、转换 Callable、构造执行图和转发生命周期。

Blackboard 和 BehaviorContext 已是纯逻辑，保留即可。暂不增加强类型黑板键系统、行为树编辑器、异步节点和序列化图；先让真实的组合与中止路径能在普通 xUnit 中运行。

## 7 补间动画树

### 7.1 一个播放实例对应一个可终结的结果

T1 的 C# 侧缺口是 PlayAsync 只等待 Tween.Finished，Kill、Stop、替换播放和节点退出没有独立结果通道。结合安装的 GodotSharp 文档，Kill 会中止并使 Tween 失效，绑定节点释放也会终止 Tween；因此不能用 Finished 单独承担所有退出路径。

原生环境仍需验证旧等待者在这些场景下的具体行为。重构方向是由播放宿主持有一次播放的完成源或句柄，给出 Completed、Cancelled、Replaced、Failed 等可区别的结果，并确保只结算一次。停止若表示暂停，就必须提供恢复入口；若表示取消，就应完成等待者。

T2 则是 C# 方法隐藏问题：`((TweenNode)tree).Play()` 进入基类方法，调用虚拟 BuildTween，却不设置 TweenTree._current。它创建的补间不受根节点 IsPlaying、Stop、Kill 管理。应统一公开播放入口，或将片段节点的调试播放明确独立命名。

### 7.2 保留引擎能力并减少重复实现

Godot 已提供序列、并行和子补间能力。当前六种场景节点有可视化编排价值，可以保留，前提是有对应验收；暂不再实现通用动画调度器。

推荐根节点统一负责播放会话和生命周期，片段节点负责把配置追加到本次引擎补间。是否继续使用每节点独立 CreateTween 加 TweenSubtween，由原生实验决定：它影响绑定对象释放、构建中途失败的清理和多次播放，不能仅凭“一个 Tween 更少”替换。

空组合、错误目标路径、无效属性、默认 Variant、零时长以及构建到一半失败都应有明确结果，不能把没有执行动画报告为播放成功。

## 8 与业务域及 CQRS 的接入

```mermaid
flowchart LR
    Entry[业务 Command] --> System[业务 System]
    System --> ReadWrite[Query 和原子写 Command]
    ReadWrite --> Model[业务 Model]
    System --> Kernel[纯组件内核]
    System --> Event[业务完成事件]
    Event --> View[表现层]
    View --> Tween[Godot 动画播放宿主]
    Input[Godot 输入适配] --> Rebind[改键策略]
```

业务 Model 保存权威领域状态。HSM 当前状态、行为树游标、动画句柄属于其执行会话；若业务需要可恢复的工序阶段，应明确阶段由哪个领域 Model 持有，再让组件执行它，避免生成第二份无法同步的领域真相。

业务 System 组合组件能力，不要求每个组件都注册一个 System 和一个 Model。逐帧推进、每次黑板读取或每次补间更新也不必变成 CQRS 消息。输入设置的提交、重置和结果查询可以通过 CQRS 接入，底层仍复用唯一绑定存储。

事件应表达已经完成的业务事实。棋盘移动已经落库与移动动画已经结束是两个不同事实；不能为等动画而把业务原子命令放进演出队列。

## 9 协作实施顺序和验收

每批单独提交可审查的变更，不同时重写五个组件。

| 批次 | 实施范围 | 最低验收 |
|---|---|---|
| 1 队列稳定性 | 修复 A1、A2；明确空闲与结果的语义 | 观察者抛错仍结算等待；收尾交接下入队不遗失；失败链丢弃语义保持明确 |
| 2 状态机约束 | H1、H2、H3；统一身份和结构修改时机 | 自环与祖先环拒绝且图不变；重入行为确定；停止后所有活动后代均停止 |
| 3 改键策略 | 纯描述符提交入口、I1 至 I3、完整快照校验 | 键鼠与手柄互不误换；保留动作不被静默修改；无效快照不改变现有绑定 |
| 4 行为树内核 | 先实现统一中止与重置，再迁移复合节点 | 成功子任务不重复执行；失败中止 Running 子树；重启和图修改行为可重复验证 |
| 5 动画播放 | 统一播放句柄、取消与替换结果，补原生测试 | 每个等待者都能结束；经不同引用调用行为一致；节点释放和构建失败无遗留播放 |

队列和状态机已是纯逻辑，优先修复而非换库。行为树的价值在于补全执行契约并可测试；动画树的价值在于验证 Godot 适配。不要把两种树和 HSM 合成一个通用图执行框架。

可以并行实施队列、HSM 和输入改键，因为它们状态独立；行为树与动画树的原生验收共享测试宿主，应统一安排引擎版本和运行方式。

## 10 验证与上游回流

新增实验位于 [组件研究测试](../../../tests/Bladesmith2048.Tests/research/components)。它们记录当前缺陷行为，名称包含 Current 或 Observed；实验通过只说明现状被复现，并不表示缺陷已修好。生产修复时应将对应实验改为期望行为的回归测试，避免永久固化错误契约。

| 实验文件 | 数量 | 已观察到的行为 |
|---|---:|---|
| [ActionQueueResearchTests](../../../tests/Bladesmith2048.Tests/research/components/ActionQueueResearchTests.cs) | 2 | 失败观察者抛错后已有等待者未结算；同步失败后的迟到等待者得到成功 |
| [StateMachineResearchTests](../../../tests/Bladesmith2048.Tests/research/components/StateMachineResearchTests.cs) | 4 | 自环、祖先环被接受；运行中替换子机遗留旧执行；Enter 中停止后仍启动子机 |
| [InputBindingResearchTests](../../../tests/Bladesmith2048.Tests/research/components/InputBindingResearchTests.cs) | 6 | null 结构抛错；未知枚举被接受；白名单外交换；跨设备主绑定交换；编码受文化影响；动作名单别名可变 |

队列观察者实验从无同步上下文的工作线程释放允许内联续体的屏障，并检查观察者在放行调用内已执行。这样能区分当前版本的不可达结算代码与测试线程自身的调度延迟。A2 的收尾竞态只有静态交错证据，未混入已运行实验的计数。

```powershell
dotnet test tests/Bladesmith2048.Tests/Bladesmith2048.Tests.csproj --no-restore --filter FullyQualifiedName~research.components --verbosity minimal
dotnet test tests/Bladesmith2048.Tests/Bladesmith2048.Tests.csproj --no-restore --verbosity minimal
```

2026-11-26 的验证结果：

| 范围 | 通过 | 失败 | 跳过 |
|---|---:|---:|---:|
| 新增组件研究实验 | 12 | 0 | 0 |
| 全项目回归，含 CQRS 和组件研究 | 294 | 0 | 0 |

基线的 282 项全部保留通过。上述结果验证问题的现状和原有功能回归，不代表组件缺陷已修复。

行为树和动画树的原生验收需覆盖以下场景：一次性动作与慢任务并行、Running 时停止重启、运行图增删、嵌套根的单一驱动、播放替换、Kill、释放播放宿主、空组合和无效目标。首轮托管实验不覆盖这些 Godot 帧行为。

上游回流优先提交队列/HSM 的最小复现与修复、公开输入绑定转换和改键结果的 API 建议，以及行为树/动画树的生命周期规范。项目演出策略、允许改键动作、领域阶段和 UI 交互留在游戏侧。通用模板保留通过验收的内核与薄适配示例，避免复制一套缺少运行契约的完整组件目录。
