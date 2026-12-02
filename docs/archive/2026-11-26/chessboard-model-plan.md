# 棋盘模型重构执行方案

状态：历史执行方案，原基线为 2026-11-26。当前代码已具备不可变 `ChessboardTile`、规则方向快照、独立配方目录及相应测试；不再按本文从零重做。各阶段是否完整验收，需按具体代码和测试核对，不能由类型存在推定全部完成。当前 Model 边界与后续迁移见 [主题 04](../../architecture/04-model-responsibility-and-boundaries.md)和[迁移清单](../../architecture/08-migration-plan.md)。

本轮重构保留棋盘状态、规则预设、方块值对象、配方目录四个职责，优先消除 `ChessboardTile` 与 `ElementContent` 的重复实现，落实数据不变量，再改善规则预设的语义和不可变性。配方按等级筛选属于生成行为修正，单独安排实施与验收。

| 项目 | 内容 |
|---|---|
| 编写日期 | 2026-11-26 |
| 考察基线 | `feat/ui-infrastructure`，`113004f` |
| 编写时状态 | 方案待执行，各阶段尚未实施 |
| 审阅角色 | 本会话助手仅负责代码考察、方案编写及后续审阅 |
| 执行角色 | 接手实现任务的模型负责代码、测试与执行结果交接 |
| 当前优先级 | UI 重构暂缓，先讨论和推进棋盘模型的整理 |

本文是实现任务的交接依据。接手模型应根据用户下达的实现范围选择阶段；编写方案不代表这些改动已经完成，也不包含提交、合并或推送操作。

## 1 重构边界

本轮涉及 `scripts/model/chessboard/`，以及因其 API 调整需要同步修改的 CQRS、系统、测试和模块接线。目标是减少重复实现与可变状态泄漏，维持现有分层。

以下内容保持现有职责：

- `ChessboardModel` 保存一局棋的状态。
- `ChessboardProfile` 描述可复用的规则预设。
- `ChessboardTile` 承载单块等级、元素含量及派生属性。
- `TileRecipeCatalog` 作为 Utility，从 YAML 配置构建生成所需的只读投影。
- 几何、合并、生成、移动和开局系统维持现有协作方式。

本轮不涉及 UI 场景、标题页节点绑定、控制台 Host UI、阶段流程、温度、材料反应、计分和存档机制。规则预设迁入 YAML、棋盘迁入 ECS、增加领域模块也不在本轮范围内。

## 2 必须保持的架构和领域约定

### 2.1 分层约定

- View 通过 Godot signal 桥接命令，通过查询 DTO 和事件获取数据，不持有 Model。
- Command 高度原子化，允许命令嵌套调用命令；业务事件由 System 发送。
- System 承载业务判定与编排，系统之间不直接引用，通过命令、查询和 Model 中的领域状态协作。
- Model 是唯一运行时状态来源；写命令修改，查询读取。
- 嵌套写命令完成后再查询下一状态；事件在状态写入完成后发送。
- 被阻挡的移动不生成、不扣次数、不发送棋盘变化事件。
- 模块继续使用 Utility、System、Model、Config、State 五个模块。
- `scripts/system/<domain>/` 只放系统实现；保留 `events/` 复数目录。
- 异常消息使用英文，XML 注释与控制台输出使用中文。

`ChessboardTile` 是值对象，并非注册进架构的 IModel。元素读取、总量、纯度、相等比较，以及返回新值的操作可以保留在值对象中。本轮保留 `Merge` 的现有归属，不另建计算系统或策略接口。

### 2.2 领域约定

- Small、Medium、Large 对应等级 2、4、至少 8；正常随机生成只产出 2 或 4。
- 同等级方块允许跨矿种合并；成分逐元素累加。
- 纯度是派生值：`Fe / Total`，总量为 0 时取 0。
- 成分是隐藏属性，UI 查询继续输出显示等级，不增加成分展示。
- `TwoChance` 决定等级 2 的生成概率，其余情况生成等级 4。
- 尺寸支持范围仍为 2 到 16；四向、八向和内置预设 ID 保持不变。
- 切换同尺寸预设保留格子并重置次数；尺寸变化重建棋盘。
- 旧策划中的“总评分等于材料分加配件分”已经弃用，不作为实现依据。

## 3 当前类型和已确认问题

考察基线下，目录内有 4 个 C# 文件、5 个公开类型，以及一个私有嵌套配方类型。只有 `ChessboardModel` 继承 `AbstractModel`。

| 类型 | 当前职责 | 调整方向 |
|---|---|---|
| `ChessboardModel` | 格子、当前预设、当前剩余次数 | 保持集中存储，删除无调用者的可写缓冲区入口 |
| `ChessboardProfile` | 尺寸、方向、初始次数、生成概率及内置预设清单 | 区分初值和运行时状态，保护集合不可变性，补充校验 |
| `ChessboardTile` | 等级、元素数组、纯度、值操作 | 成为唯一的块成分公开入口 |
| `ElementContent` | 配方装配时的成分构建值 | 合并消除，迁移所有生产和测试调用 |
| `TileRecipeCatalog` | 配置解析、权重抽取、成分生成 | 保持 Utility，整理配置消费 |
| 私有 `TileRecipe` | 配方的内部表示 | 保持私有，适配成分构建和等级筛选 |

需要解决的问题：

1. `ChessboardTile` 与 `ElementContent` 重复维护元素数组、总量、复制修改、相等比较、哈希和文本输出。将两者放在同一文件没有消除这部分重复。
2. `new ChessboardTile(0, content)` 和 `ChessboardTile.Empty.With(element, positiveAmount)` 当前可以制造带成分的空格。历史中“非法状态已在类型上不可表示”的描述不符合实现。
3. `ElementContent` 将默认空值和全零数组判为相等，但它们的哈希计算过程不同；消除该类型后仍须验证方块的零成分相等与哈希契约。
4. `ChessboardModel.MutableCells` 无调用者，暴露了可直接改写内部数组的入口。
5. Profile 的 `Remaining` 表示初始次数，Model 的同名字段表示当前次数，容易混淆。
6. Profile 的 `Directions` 是 `IReadOnlyList`，这不保证传入列表不会被外部修改；域内查询又共享 Profile 引用。
7. Profile 的 `Validate()` 目前只检查尺寸。
8. 配方 YAML 含 `tier`，目录却没有按该字段筛选；任意等级都从全部可生成配方中抽取。当前大小档成分相同，掩盖了配置串用。
9. Catalog 的 `_recipes` 目前仅用于判断配置是否为空，另有 `_spawnable` 保存生成配方。

## 4 目标结构和接口

维持现有四文件布局：

```text
scripts/model/chessboard/
  ChessboardModel.cs
  ChessboardProfile.cs
  ChessboardTile.cs
  TileRecipeCatalog.cs
```

完成阶段一后，公开类型减少为四个，`ElementContent` 不再作为公开构造依赖。`TileRecipe` 继续是 Catalog 的私有实现。本轮不为整理路径新增顶层目录，也不把 Catalog 注册成 Model。

方块的目标接口形状如下，具体实现由执行模型完成：

```csharp
// 接口示意，不是可直接替换整个类型的实现。
public ChessboardTile(int tier);
public ChessboardTile With(Elements element, int amount);
public ChessboardTile Merge(ChessboardTile other);

// 供配方批量装配使用；复制传入内容，不保留可变缓冲区引用。
internal static ChessboardTile FromAmounts(int tier, ReadOnlySpan<int> amounts);
```

保留现有 `Tier`、索引器、`Total`、`HasNoElements`、`Purity`、`Empty`、档位常量及值比较能力。配方内部可以用私有数组装配成分，数组所有权由实现封装；不再另建包含一套完整值运算的公开 builder。

## 5 阶段零 确认基线

执行前先检查当前分支、工作区和文件内容。用户可能继续修改项目，不能直接假定代码仍停留在本文基线，也不能清理与任务无关的改动。

建议先运行：

```powershell
git status --short
git log -1 --oneline
dotnet build Bladesmith2048.csproj --no-restore --verbosity minimal
dotnet test tests/Bladesmith2048.Tests/Bladesmith2048.Tests.csproj --no-restore --verbosity minimal
```

若缺少恢复产物，按实际环境恢复依赖后继续。本文编写前的代码审阅中，测试基线是 220 项通过；构建存在 `ElementContent` 未实现 `IEquatable<T>` 的 MA0077 警告。执行模型需要记录自己的实际结果，测试数量变化不应靠保留无用途测试来避免。

为阶段一和阶段二记录一组固定种子、固定输入序列下的完整棋盘数据，包括等级和每种元素含量。仅比较总量不能发现成分变化，前后各运行一次同种子也不能证明旧行为得到保留。

### 随机消费顺序

`ChessboardSpawnSystem` 当前的关键表达式为：

```csharp
var tier = random.NextDouble() < twoChance
    ? ChessboardTile.SmallTier
    : ChessboardTile.MediumTier;
cells[empties[random.Next(emptyCount)]] = _recipes.RollTile(random, tier);
```

赋值目标下标先于右侧表达式求值，因此实际随机消费顺序是：等级、空位、配方、逐元素伴生含量。现有类注释写的是另一种顺序；保持行为时以实际代码为准，可同步纠正注释。阶段一和阶段二不得因拆开表达式或改造构造路径而改变该顺序。

## 6 阶段一 收敛方块成分和模型入口

这是建议优先实施的最小范围。除拒绝原本违反领域约定的非法值外，保持有效棋盘的生成和合并行为。

### 6.1 统一方块构造

在 `ChessboardTile` 中统一封装元素数组，增加不依赖 `ElementContent` 的构造和内部批量工厂，迁移后删除 `ElementContent`。

需满足以下条件：

- 负等级、负元素含量不能进入方块。
- `new ChessboardTile(0)` 表示空格，与 `default` 相等。
- 批量构造的成分数量与元素布局一致；工厂复制数据，后续修改输入缓冲区不影响方块。
- 等级为 0 且存在正含量时拒绝构造，不能静默丢掉成分。
- `Empty.With(element, positiveAmount)` 抛出 `InvalidOperationException`；写入 0 可以返回空格。
- `With` 返回新值，保持原值不变。
- 非空同等级合并维持等级翻倍、元素累加；不同等级或空格参与合并时拒绝。
- 仅正常生成入口限制为 2 或 4；本阶段不额外收紧所有方块构造为这两个等级或新增等级体系。
- 所有公开构造和复制修改路径共同维护这些约束，不能只保护某一个构造器。

### 6.2 迁移配方装配

私有配方改用内部成分缓冲区保存基础数据；每次生成在独立缓冲区装配，并交由方块工厂产生结果。

保留原有配方抽取范围、枚举解析、伴生顺序及随机调用次数。现有伴生赋值行为在本阶段保持一致，配方按等级筛选留到阶段三。

以下路径统一迁移为新的块级接口：

- `TileRecipeCatalog` 的基础成分构建和生成。
- `Boards` 测试辅助方法。
- 方块、纯度、合并、生成、棋盘模型和种子相关测试中的构造调用。

可用 `rg -n 'ElementContent|CloneInternal' scripts global tests -g '*.cs'` 检查遗留引用。测试改为验证方块行为，删除只服务于已移除 builder 的独立测试；有价值的元素累加和不可变性断言迁入方块测试。

### 6.3 清理棋盘写入口

删除 `ChessboardModel.MutableCells`，保留当前写命令需要的状态修改方法。

`Allows` 和 `Index` 可核对用途，但它们不是本阶段必须删除的 API。`Rows`、`Cols`、`CellCount` 是从 Profile 派生的读取接口，继续保留。不要把这些属性另存为字段，也不要把当前次数拆成一个单独的 Model。

### 6.4 验收

- 生产代码和测试不再依赖 `ElementContent`。
- `ChessboardTile` 内部只维护一套成分读取、比较和修改实现。
- 默认空格、显式空格、非空无成分块的值语义正确；相等对象的哈希一致。
- 带成分的空格被拒绝，输入数组和原始方块的修改隔离得到验证。
- 同级跨矿种合并保留双方所有元素，纯度按合并结果计算。
- 一回合单块只合并一次，四向和八向的已有行为保持。
- 固定种子与固定输入的完整棋盘结果与阶段零基线一致。
- 完整测试通过，原有 MA0077 警告随类型移除消失，不新增屏蔽规则。

## 7 阶段二 明确规则初值和保护预设

本阶段可以在阶段一后独立实施。API 迁移、校验和集合防护应在同一可编译变更中完成。

### 7.1 区分初始次数与当前次数

将 `ChessboardProfile.Remaining` 重命名为 `InitialMoves`。保留 `ChessboardModel.Remaining` 和查询 DTO、事件中的当前次数字段。

需要迁移 Profile 的构造参数、`with` 表达式、Model 初始化和重置逻辑，以及读取初始预算的控制台描述。按引用逐个修改，不能全局替换所有 `Remaining`。

兼容现有语义：负数仍表示不限次数，0 表示没有可用次数，正数表示有限预算。本阶段不擅自把全部负数收紧为仅允许 -1。

### 7.2 保护方向集合

Profile 接收方向集合时复制并封装，外部保留原始 `List` 或数组后无法修改已创建的预设。对 `with { Directions = ... }` 也执行同样的复制，不能只保护普通构造路径。

对外集合不能通过向下转换取回内部可写数组或列表。内置 `FourWay`、`EightWay`、`All` 也需检查同类泄漏。保留 record 的使用方式，避免为方向列表另建一组层次化对象。

`ChessboardTilesView.Profile` 可以继续共享引用，其前提是 Profile 的数据受到上述保护。格子仍由查询复制，不把 Model 内部数组暴露给查询调用者。

### 7.3 补充有效性校验

保留尺寸校验唯一入口 `ValidateEdges`，扩充 Profile 的 `Validate()`：

- `TwoChance` 必须是有限数且在 0 到 1 之间，包括两个端点。
- 方向集合不能为空、不能包含未定义枚举值；重复方向按无效配置拒绝。
- ID 不为空白。
- `InitialMoves` 保持上一节的现有数值语义。

`Configure` 必须在改写 Profile、预算或格子前完成校验。record 的 `with` 可以暂时构造待校验数据，但无效数据不能作为有效对局配置写入 Model。方向集合的复制保护则在赋值时完成。

### 7.4 验收

- 所有 Profile 初始预算引用迁移为 `InitialMoves`，运行时剩余次数字段保持原意。
- 原始方向列表修改、`with` 赋值后的原始数组修改都不会改变预设。
- 无效预设应用失败后，旧预设、次数和格子均未改变。
- 同尺寸切换保盘、重置预算；不同尺寸重建格子的行为保持。
- 三个内置预设 ID、查找结果及允许方向不变。
- 阶段零固定种子基线、几何测试和完整测试通过。

## 8 阶段三 修正配方等级筛选

本阶段包含有意的生成行为变化，应单独交付，不能混入阶段一的等价整理中。当前实现从全部等级的配方抽取，修正后从指定等级的候选池抽取，随机掷点的取值范围会改变；相同种子不保证与旧版本产生相同棋盘。

### 8.1 实现边界

- 继续由 `ChessboardSpawnSystem` 按 `TwoChance` 选择等级。
- Catalog 解析并保留配置的 `Tier`，按传入等级选择候选配方。
- 候选池内仅保留 `SpawnWeight > 0` 的行，按该池的总权重抽取。
- 没有对应等级的可生成配方时，明确报错；不能退回其他等级的配方。
- `RollTile` 的生成等级仅接受 SmallTier 和 MediumTier，正常生成不产出 8 及以上。
- YAML 保持唯一配置来源，继续使用 camelCase 键，不引入硬编码矿石配方兜底。
- Catalog 继续是 Utility，`TileRecipe` 继续私有，不新增配方 Model、阶段表或生成策略接口。
- 枚举解析等现有配置错误检查继续保留。

可以在此阶段清理仅用于空表判断的 `_recipes`，同时保留“没有配置”和“指定等级没有可生成配置”的明确错误。`Id`、`Ore` 的去留不作为本阶段任务，保留相关解析与语义，避免顺手丢掉未来阶段引用和外观所需信息。

### 8.2 验收

使用大小档成分明显不同的测试配置，验证 `RollTile(random, 2)` 不消费等级 4 的配方，反向同理。仅使用当前成分相同的八行真实配置不能覆盖这个问题。

需同时验证：

- 对应等级内的权重选择正确，零权重行不参与生成。
- 某等级候选池为空时明确失败，不跨等级兜底。
- `TwoChance = 1` 只生成 2，`TwoChance = 0` 只生成 4。
- 满盘返回 false，既不调用配方生成，也不消耗随机数。
- 新实现中，同种子、相同配置、相同输入得到相同完整结果。
- 仍保持等级、空位、配方、伴生的随机调用次序。
- 修改记录明确说明旧种子序列可能变化；不得把新旧棋盘差异描述为纯结构重构的无行为变化。

## 9 验证范围

| 测试位置 | 应覆盖内容 |
|---|---|
| `ChessboardTileTests` | 构造、空格不变量、复制隔离、元素读取、相等和哈希、合并 |
| `PurityTests` | 铁占比、零总量、跨成分合并 |
| `ChessboardModelTests` | 格子读写、配置失败的状态保护、尺寸及预算切换 |
| `ChessboardProfileTests` | 初值命名、有效性校验、方向集合防护及内置预设 |
| `ChessboardMergeSystemTests` | 挤压、合并次数、方向行为、成分保留 |
| `ChessboardSpawnSystemTests` | 2 和 4 概率端点、单块生成、满盘无随机消费 |
| `TileRecipeConfigTests` | 真实配置加载、按等级隔离、权重与错误路径 |
| `SeedSystemTests` | 完整元素序列的可复现性及阶段一二的前后兼容 |
| 现有回合、几何和仓库一致性测试 | 命令相关行为、尺寸及目录约束回归 |

补充测试应验证数据约束和行为差异，避免仅重复实现分支。现有 `SeedSystemTests` 的同种子测试通过测试钩子注入 Random，不能单凭它声称生产 SpawnSystem 在初始化后重新设种子的链路也已验证。

每阶段在针对性验证后运行完整测试，不以旧测试数量作为完成标准。若新增了需要观察架构时序的改动，应补最小 CQRS 集成验证；`ChessboardTurnTests` 当前用辅助方法重现回合步骤，不能替代完整异步命令链路。

本轮不需要为了冒烟临时修改 UI 或 `AppState`。若实际需要引擎验证，先构建主项目，再运行项目已有的 headless 验证路径；将当前 UI 已知初始化问题与本轮变更的结果分别记录。

## 10 协作交接和完成条件

阶段一会同时影响 Tile、Catalog 和多个测试构造入口，宜由一个执行任务统一完成这一组迁移。阶段二在 Profile 与 Model 的预算引用上存在依赖；阶段三与阶段一共享 Catalog。多个模型接手时，应先明确文件责任和前置接口，避免同时改写同一文件。

每阶段交接应包含：

1. 实际基线和完成阶段。
2. 修改的文件、公开接口变化及调用迁移情况。
3. 领域行为是否变化，固定种子是否兼容。
4. 实际执行的构建、测试及结果，剩余警告或失败。
5. 与方案存在的差异，以及需要审阅者判断的具体问题。

审阅时重点核对：

- 方块成分是否只维护一套实现，所有输入路径是否受不变量保护。
- Profile 是否保持配置职责，当前次数是否仍只由 Model 保存。
- 查询是否泄漏 Model 的可变状态。
- 嵌套命令、系统协作和事件发送边界是否保持。
- 结构调整与生成行为修正是否分别验证。
- 是否存在无关 UI 改动、未经需要增加的抽象或双份状态。

只有实际执行并验证的阶段可以标记完成。阶段间可以分别审阅，不要求为了完成文档中的全部规划一次性修改所有代码。

## 11 参考依据和后续事项

本项目的直接参考：

- [棋盘模型目录](../../../scripts/model/chessboard)
- [域内棋盘查询结果](../../../scripts/cqrs/chessboard/query/result/ChessboardTilesView.cs)
- [棋盘合并系统](../../../scripts/system/chessboard/ChessboardMergeSystem.cs)
- [棋盘生成系统](../../../scripts/system/chessboard/ChessboardSpawnSystem.cs)
- [配方 Schema](../../../resource/schemas/chessboard_tile.schema.json)
- [测试目录](../../../tests/Bladesmith2048.Tests)
- [控制台计划](../../design/console.md)
- [早期规则拆分讨论](../early-chessboard-rules.md)

早期规则文档记录了探索方案，包含现已移除的 `ChessboardState` 等类型；其中类型布局不能覆盖本方案与当前已确认的架构约定。项目 `.pi/memory.md` 和 Pi 会话用于解释设计来由，完成状态仍以代码和验证结果为准。

外部本地参考项目及用途：

| 项目路径 | 框架版本 | 参考用途 |
|---|---|---|
| `E:\project\GitHub\Twenty-four` | 0.0.177 | 按共同状态组织 Model、命令写入与系统通知；Fraction 展示值对象自带运算 |
| `E:\project\GitHub\My-GFramework-Godot-AVG-Template` | 0.0.177 | 按独立业务状态划分模型，以及 Scene 到 System 再到 View 的事件流程 |
| `E:\project\GitHub\Template-Studio` | 0.7.1 | 定义目录与运行时状态分离、配置加载及 ECS 状态唯一来源 |
| `E:\project\GitHub\My-GFramework-Godot-Template` | 0.7.1 | 当前框架的模块注册、异步 CQRS 和配置接入 |

旧项目允许的系统直接读写 Model、跨系统引用等写法，与本项目当前约定不同。参考其职责划分时，继续采用本项目的原子命令、查询读取和系统事件边界。

以下事项保留为后续独立讨论：

- 阶段规则出现变化后，合并判定和产物计算是否进一步集中到合并系统。
- 胚料脱离格子并跨工序独立存在后，是否需要单独的工件状态或材料成分类型。
- 规则预设迁入 YAML 时，如何迁移内置清单和查找入口。
- 异步回合并发、旧版种子回放和数值溢出策略的专项设计。
- 当前控制台 `dev_only` 等 snake_case 键与 camelCase 加载约定的兼容问题。

这些事项不并入阶段一到阶段三，以免在整理棋盘模型时扩展为整个玩法框架的重写。
