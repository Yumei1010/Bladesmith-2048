# 早期棋盘规则拆分提案

归档日期：2026-12-02；原提案未记录日期。

状态：历史提案，保留最初的机制、规则与会话拆分思路。`ChessboardState`、`ChessboardSession` 等是当时的候选结构；当前实现已经采用 `ChessboardModel`、`ChessboardProfile` 和独立业务系统。文中“8 向尚未实现”等描述属于旧基线，不是当前待办。

## 设计出发点

`ChessboardState` 现在同时承担了四件事：

1. 格子数据（`int[16]`）
2. 方向几何（8 个方向的线表）
3. 挤压/合并算法
4. 生成方块

但你的规划里真正会变的是 **规则**，不是算法：

- 方向集合（4 向 / 8 向）
- 移动次数（100 次 / 无限）
- 以后可能有：生成概率、特殊方块、通关条件、计分

所以建议分成三层：

```
机制层   ChessboardState / BoardGeometry / TileSpawner
规则层   ChessboardRules / MoveDirectionSet / MoveBudget
应用层   ChessboardSession（编排）+ ChessboardModel（CQRS）
```

`ChessboardState` 不再知道“这局允不允许斜向”“还剩几次移动”，它只负责“给我一个方向，我挤压合并并返回有没有动”。

---

## 1. 推荐拆分

| 文件 | 职责 | 什么时候会变 |
|---|---|---|
| `ChessboardState.cs` | 格子数组、`Reset`、`Move(direction)`、`TrySpawn` | 核心机制变化（很少） |
| `BoardGeometry.cs` | 8 个方向的线表、方向向量、坐标判定 | 增加/修改方向时 |
| `TileSpawner.cs` | 空格选择、2/4 生成概率 | 生成规则变化时 |
| `ChessboardRules.cs` | 允许方向集合、移动次数、生成概率等**数据** | 新游戏模式时 |
| `ChessboardSession.cs` | 棋盘 + 规则 + 次数预算的编排 | 规则组合方式变化时 |
| `ChessboardSnapshot.cs` | 只含 `Cells` 的对外快照 | UI 需要新视图时 |
| `ChessboardModel.cs` | CQRS facade，命令/查询入口 | 接入层变化时 |

`LineMerger` 不建议再拆出去。它只有几十行，而且“单线合并”是 2048 最稳定的核心；4 向/8 向的差异在几何表，不在合并算法。

如果只想先做最小改动，第一阶段只拆两个：

- `BoardGeometry`（承载 8 向）
- `ChessboardRules` + `ChessboardSession`（承载次数限制和模式）

---

## 2. 8 方向怎么处理

关键原则：**几何层永远构建 8 个方向的线表，规则层只决定允不允许走**。

```csharp
public readonly record struct MoveDirectionSet(byte Mask)
{
    public bool Allows(MoveDirection direction) =>
        (Mask & (1 << (int)direction)) != 0;

    public static MoveDirectionSet FourWay => new(0b0000_1111);
    public static MoveDirectionSet EightWay => new(0b1111_1111);
}
```

`ChessboardState.Move` 不需要 `if (fourWay)` 之类的分支：

```csharp
foreach (var line in BoardGeometry.Lines[(int)direction])
    moved |= ApplyLine(line);
```

`ChessboardSession` 在调用前检查：

```csharp
if (!_rules.Directions.Allows(direction))
    return MoveOutcome.DirectionNotAllowed;
```

这样 4 向和 8 向只是两个 profile，不是两套代码。

> 当前工作区里已经出现 `scripts/enums/move_direction/MoveDirection.cs` 的 8 个值，但 `ChessboardState.VectorOf` 还只映射了 4 个方向（斜向会落到 `_ => (0, 1)`）。这是下一步要修的第一个点，否则 8 向线表实际是错的。

---

## 3. 移动次数限制放哪

**不要放进 `ChessboardState`**。次数是“一局会话”的规则，不是棋盘数据。

```csharp
public readonly record struct MoveBudget(int Remaining)
{
    public static MoveBudget Unlimited => new(-1);
    public bool IsUnlimited => Remaining < 0;
    public bool CanMove => IsUnlimited || Remaining > 0;
    public MoveBudget Consume() => IsUnlimited ? this : this with { Remaining = Remaining - 1 };
}
```

`ChessboardSession` 负责编排：

```csharp
public MoveOutcome TryMove(MoveDirection direction)
{
    if (!_rules.Directions.Allows(direction))
        return MoveOutcome.DirectionNotAllowed;

    if (!_budget.CanMove)
        return MoveOutcome.NoMovesLeft;

    if (!_board.Move(direction))
        return MoveOutcome.Blocked;

    _budget = _budget.Consume();
    _board.TrySpawn(_random, _rules.TwoChance);
    return MoveOutcome.Moved;
}
```

建议语义：

- **只有成功移动才扣次数**，被顶死/方向不允许不扣
- `NewGame` 重置预算
- `-1` 表示无限次，避免用 `int.MaxValue` 做哨兵
- `MoveOutcome` 区分 `Moved / Blocked / NoMovesLeft / DirectionNotAllowed`，命令层以后可以根据原因发不同事件

`ChessboardSnapshot` 可以继续保持只含 `Cells`。如果以后 UI 要显示剩余次数，再单独加一个 `GetChessboardStateQuery` 返回 `RemainingMoves / CurrentRules`，不要把规则字段塞回快照。

---

## 4. 动态切换规则

### 规则数据

```csharp
public sealed record ChessboardRules(
    MoveDirectionSet Directions,
    MoveBudget Budget,
    double TwoChance = 0.9)
{
    public static ChessboardRules Classic4Endless { get; } = ...
    public static ChessboardRules Classic4Limited100 { get; } = ...
    public static ChessboardRules EightWayEndless { get; } = ...
}
```

### 规则服务

新增一个 `ChessboardRuleService : IUtility`，由 `UtilityModule` 注册：

```csharp
public sealed class ChessboardRuleService : IUtility
{
    public ChessboardRules Current { get; private set; }
    public event Action<ChessboardRules>? Changed;

    public void Apply(ChessboardRules rules)
    {
        Current = rules;
        Changed?.Invoke(rules);
    }
}
```

默认 profile 可以根据环境选：

```csharp
var environment = architecture.Context.GetService<IEnvironment>();
var isDev = environment?.Name == GameConstants.Development;
```

项目里 `IEnvironment` 已经在架构启动时注册进容器，`GameEntryPoint.IsDev` 决定用 `GameDevEnvironment` 还是 `GameMainEnvironment`，所以这里不需要再传一堆布尔值。

### 开发环境切换

加一个 CQRS 命令：

```csharp
SetChessboardRulesCommand(SetChessboardRulesCommandInput input)
```

行为：

1. 校验 `IEnvironment.Name == Development`（生产环境直接忽略或抛）
2. 从 `ChessboardRuleService` 取 profile
3. `ChessboardModel.ApplyRules(rules)` → 更新 session 的规则与预算
4. 是否重开由你定：建议**热切换 + 重置预算**，棋盘不清空；需要干净局面时按 R

以后要接入调试面板，只需要在 dev 页面里发这个命令，不用改规则代码。

### 配置化

优先用现有的 `resource/schemas` + `resource/config`：

```json
{
  "x-gframework-config-path": "config/chessboard_rules",
  "type": "object",
  "required": ["id", "directions", "move_limit"],
  "properties": {
    "id": { "type": "string" },
    "directions": { "type": "string", "enum": ["four", "eight"] },
    "move_limit": { "type": "integer", "minimum": -1 },
    "spawn_two_chance": { "type": "number", "minimum": 0, "maximum": 1, "default": 0.9 }
  }
}
```

对应 YAML：

- `classic4_endless.yaml`
- `classic4_100_moves.yaml`
- `eight_way_endless.yaml`

注意安装顺序：`ConfigModule` 在 `ModelModule` 之后安装，但 `ChessboardModel.OnInit` 发生在所有模块安装完、架构初始化时，所以 `OnInit` 里可以通过 `Context.GetUtility<ConfigRuntime>()` 读配置；不要在 Model 构造函数里读。

---

## 5. 规则扩展的演进路径

**第一阶段：数据驱动**

- 方向集合
- 移动次数
- 生成概率
- 这些用 `ChessboardRules` 表达就够了，不需要插件系统。

**第二阶段：行为规则**

当出现“每 10 步生成一个炸弹”“连续合并奖励”“禁止某种合并”这类需要参与移动前后逻辑的规则时，再加：

```csharp
public interface IChessboardRule
{
    bool CanMove(ChessboardContext context, MoveDirection direction);
    void OnAfterMove(ChessboardContext context, MoveDirection direction);
}
```

`ChessboardSession` 按顺序执行额外规则，内置的方向/次数仍走 profile 快速路径。不要现在就上完整 pipeline，否则 4 向/100 次这种纯数据规则会被过度抽象。

---

## 6. 建议的落地顺序

1. **修 8 向几何**：补全 `VectorOf`，为 8 个方向建线表，加几何测试（线数量/对角线短边）。
2. **拆 `BoardGeometry`**：把线表/方向向量从 `ChessboardState` 移出去。
3. **加 `ChessboardRules` / `MoveBudget` / `ChessboardSession`**：State 保持纯机制，Session 编排。
4. **Model/Command 改走 Session**：`MoveCommand` 根据 `MoveOutcome` 决定是否发事件。
5. **加 `ChessboardRuleService` + dev 命令**：先代码 profile，后接 YAML。
6. **最后补 UI 的 8 向输入**（Q/E/Z/C 或 8 向拖拽）和可选的剩余次数显示。

以上步骤保留为原提案的历史顺序，当前迁移以架构规范与迁移清单为准。
