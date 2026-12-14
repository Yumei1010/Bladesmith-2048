# 03 命名与缩进规范

记录日期：2026-11-30。

更新日期：2026-12-14。

状态：已确认规范（2026-12-14）。第 1 节记录原核对时的工程约束，第 2—4 节为已确认的命名、格式与迁移约定，代码迁移见主题 08。

已澄清的架构前提：UI 视图组件不发布自定义请求事件，`.Events.cs` 只负责事件订阅、退订与响应；命名建议遵守这一前提。

## 1 现有工程约束与差异

- [仓库一致性测试](../../tests/Bladesmith2048.Tests/RepositoryConsistencyTests.cs) 已检查脚本目录使用 `snake_case`、命名空间与目录一致。
- C# 类型与脚本文件名主要使用 `PascalCase`，命名空间保留与目录一致的小写段。
- [.editorconfig](../../.editorconfig) 已指定 UTF-8，并包含分析器配置；尚未指定缩进宽度和大括号风格。
- [.gitattributes](../../.gitattributes) 已要求 Git 识别的文本文件使用 LF 换行。
- 私有普通字段主要使用 `_camelCase`；生产节点引用常使用 `Board`、`StartButton` 等 PascalCase 字段，而 [UI 模板](../../script_templates/UiPage/TemplatePage.Dependencies.cs) 使用 `_titleLabel`、`_startButton`。这一差异需要统一。
- 当前 C# 代码主要采用四空格缩进，但控制流存在省略大括号、嵌套语句连续缩进等不同写法。

## 2 命名规范

### 2.1 目录、文件与命名空间

| 对象 | 规范规则 | 示例 |
| --- | --- | --- |
| 业务脚本目录 | `snake_case`，按领域与职责组织 | `scripts/cqrs/chessboard/command` |
| C# 文件 | 与主要类型同名，使用 `PascalCase` | `SetChessboardRemainingCommand.cs` |
| partial 文件 | 类型名 + 职责后缀 | `TitleMenu.Signals.cs` |
| 命名空间 | 与项目内相对目录逐段一致 | `Bladesmith2048.scripts.cqrs.chessboard.command` |
| 场景与资源文件 | `snake_case`，保留文件格式的复合后缀 | `test_chessboard_page.tscn`、`chessboard_tile.schema.json` |
| 场景节点 | `PascalCase`，体现含义和必要的控件角色 | `StartButton`、`RemainingLabel`、`TileLayer` |

新增业务目录避免使用 C# 关键字。源代码目录命名需要兼容命名空间、Godot 资源路径与源生成器；场景和脚本的对应目录继续保持一致。

原始素材、Theme、StyleBox 及其他 Godot 资源的文件命名细节见 [素材资产与 Godot 资源命名](05-asset-and-resource-naming.md)，其中文件名与 Theme 内部类型、属性键分别约定。

每个生产消息类型独立文件，便于搜索与组合。测试辅助类型随所属夹具组织。

### 2.2 C# 标识符

| 对象 | 规范规则 | 示例 |
| --- | --- | --- |
| 类型、公开成员、属性、方法 | `PascalCase` | `ChessboardModel`、`Remaining`、`ResetBudget` |
| 接口 | `I` + `PascalCase` | `IInputBindingCommitter` |
| 私有普通实例字段（含注入服务） | `_camelCase` | `_remaining`、`_uiRouter` |
| 私有节点引用字段（`[GetNode]`） | `PascalCase`（与场景节点同名） | `StartButton`、`TileLayer` |
| 私有静态字段（含 `static readonly`） | `_camelCase` | `_sharedCache` |
| 常量（含私有 `const`） | `PascalCase` | `SwipeThreshold` |
| 参数、局部变量 | `camelCase` | `remaining`、`profileId` |
| 布尔属性与判断方法 | 使用自然的判断语义 | `IsEmpty`、`CanMove`、`HasNoElements`、`Allows` |
| 自定义 Task / ValueTask 方法 | 使用 `Async` 后缀 | `TryMoveAsync`、`ApplyProfileAsync` |
| 泛型参数 | 使用 `T` 或 `T` + 含义 | `TInput`、`TResult` |

自定义异步方法使用 `Async` 后缀；框架重写方法保留规定签名，Command / Query 保留消息类型命名。

缩写在复合词中按普通单词处理，例如 `Ui`、`Cqrs`、`Id`。保留外部 API 的既有名称，如 `GD`、`_Ready`、`_Input`，以及框架生成成员的名称。已有枚举和序列化名称的改动按兼容性迁移处理。

避免仅为缩短名称而使用 `mgr`、`ctx` 等缩写；局部算法中的 `row`、`col`、`index` 及循环计数可以采用上下文清楚的简短名字。业务标识符统一英文，中文可用于文档、注释及行为描述式测试名，保留当前测试写法。

### 2.3 CQRS 类型名表达操作和领域

大量细粒度消息需要在脱离当前文件夹时仍可辨识。建议类型名包含领域对象和操作目标，不依赖命名空间消除常见名称的歧义。

| 类型 | 建议形式 | 示例 |
| --- | --- | --- |
| 命令 | 动词 + 领域对象及目标 + `Command` | `SetChessboardRemainingCommand` |
| 查询 | `Get` + 领域对象及读取目标 + `Query` | `GetChessboardRemainingQuery` |
| 命令输入 | 命令类型名 + `Input` | `MoveChessboardCommandInput` |
| 读取投影 | 领域对象及内容 + `View`，沿用当前含义 | `ChessboardTilesView`、`SettingsView` |
| 业务系统 | 领域对象 + 业务能力 + `System` | `ChessboardMoveSystem` |
| 状态模型 | 领域对象 + `Model` | `ChessboardModel` |

`View` 表示读取投影数据，标量查询直接返回标量。UI 类型使用 `Page`、`Panel`、`Menu` 等角色名。

推荐统一操作词的含义：

- `Set`：写入调用方给定的明确目标值。
- `Reset`：恢复到定义好的初始值或默认状态。
- `Consume`：按业务语义消耗资源或预算。
- `Apply`：应用已有设置、规则或配置，应明确作用目标。
- `Toggle`：读取当前状态并取反；接收目标布尔值的操作应使用 `Set`。
- `Try`：用正常结果表达预期的拒绝或无法完成；异常按调用契约传播。

例如当前 `ToggleFullscreenCommand` 接收明确的 `Fullscreen` 值，执行的是设置目标状态；后续迁移时建议改为对应的 `Set` 名称，真正取反的操作才使用 `Toggle`。

表中给出候选类型名。方法名结合所属类型表达含义，例如 `ChessboardModel.ResetBudget()`。

### 2.4 业务事件、节点信号与处理方法

| 对象 | 建议规则 | 示例 |
| --- | --- | --- |
| 已发生的业务事实事件类型 | 领域对象 + 事实或结果 + `Event` | `ChessboardChangedEvent` |
| 快照交付事件类型 | 领域对象 + 快照就绪语义 + `Event` | `ChessboardSnapshotReadyEvent` |
| 输入信号处理方法 | `On` + 来源及信号含义 | `OnStartButtonPressed` |
| 业务事件处理方法 | `On` + 业务事实 | `OnChessboardChanged` |

`On` 用于处理方法，Godot 信号保留 API 名称，例如按钮的 `Pressed`。

输入处理方法把交互桥接为业务命令，例如 `OnStartButtonPressed` 发送开始游戏命令。业务系统完成处理后发布相应事件，视图在 `.Events.cs` 订阅并响应。UI 视图不额外发布一个 `MoveRequested` 等请求事件，也不自行发布 `ChessboardChangedEvent`。

### 2.5 节点引用字段统一 `PascalCase`，与场景节点同名

私有节点引用字段（`[GetNode]`）统一使用 `PascalCase`，与 Godot 场景节点名称保持完全一致，防止手写引用或路径时误写；普通私有字段与依赖注入字段（`[GetSystem]`、`[GetModel]`、`[GetUtility]` 等）继续使用 `_camelCase`。

例如场景节点为 `StartButton` 时，C# 字段声明为：

```csharp
[GetNode]
private Button StartButton = null!;
```

信号绑定中的字段引用使用 `nameof(StartButton)`。现有 UI 模板（如 `TemplatePage.Dependencies.cs` 中的 `_titleLabel`、`_startButton`）后续统一迁为 `PascalCase`（`TitleLabel`、`StartButton`）。

默认路径推导依赖源生成器。调整节点字段或绑定关系时，应检查生成结果并验证实际节点注入与信号绑定；必要时显式指定查找路径，跨场景实例边界时不能仅因名称相同就假定 `%唯一名` 可达。

Godot 导出属性、资源字段和序列化成员改名时，检查资源与存档兼容性。

### 2.6 partial 文件沿用职责划分

建议继续使用 `<Type>.cs`、`.Dependencies.cs`、`.Properties.cs`、`.Signals.cs`、`.Events.cs` 的现有结构：

- 主文件放类型定义、生命周期入口及核心展示方法。
- `Dependencies` 放节点引用、注入依赖及依赖就绪处理。
- `Properties` 放局部展示字段与属性。
- `Signals` 放 Godot 节点信号回调、输入处理和命令桥接，不声明或发布自定义请求事件。
- `Events` 仅放业务事件订阅、退订与响应处理，不承担事件发布。

partial 文件按实际职责创建和拆分。

交互动效和样式复杂时，建议按需增加 `.Styles.cs` 与 `.Animations.cs`，或提取组件局部的表现协作者，职责说明见 [UI 表现逻辑、动效与样式装配](06-ui-presentation-and-style-ownership.md)。

### 2.7 外部数据键是独立契约

JSON/YAML 键、配置 ID、控制台 handler ID、本地化键和存档字段遵循各自的 Schema、加载器与数据契约。

矿石配置采用 `mustHave`、`spawnWeight` 等 camelCase 键，控制台 Schema 包含 `dev_only`。统一这些名称时，需要同步调整 Schema、生成类型、读取方式和既有数据。

## 3 缩进与布局规范

### 3.1 按文件类型明确缩进

| 文件类型 | 缩进规范 |
| --- | --- |
| 自有 C# 代码与 C# 模板 | 4 个空格，禁止 Tab |
| 自有项目 XML，如 `.csproj`、`.props` | 4 个空格 |
| 自有 JSON、YAML | 2 个空格，禁止 Tab |
| Markdown | 正文不额外缩进；列表嵌套和续行以 4 空格为约定，围栏代码按目标语言格式 |
| Godot 场景和资源文件 | 保持 Godot 编辑器生成格式，不套用 C# 格式化规则 |
| 第三方 addons 与生成代码 | 保留所属工具或上游格式，不纳入全仓人工重排 |

### 3.2 C# 大括号、特性与控制流

采用 Allman 风格：类型、方法、控制流和多行初始化器的左大括号另起一行，大括号自身与所属语句对齐，块内容增加一级缩进。

`if`、`else`、`for`、`foreach`、`while` 等控制流即使只有一条语句也必须使用大括号。提前返回可以保留，用明确的块减少后续插入代码时的歧义。

```csharp
if (remaining == 0)
{
    return;
}

foreach (var tile in tiles)
{
    RenderTile(tile);
}
```

简单单行属性和方法允许使用表达式体（`=>`）。

特性标记默认独占一行；对于成组声明的简短依赖注入或节点字段（如 `[GetNode]`、`[GetSystem]`），允许与字段声明同行书写（例如 `[GetNode] private Button StartButton = null!;`），同一文件内保持风格一致。

### 3.3 换行与连续缩进

- 换行后的参数、链式调用和表达式增加一级缩进，即 4 空格。
- 不按前一行的方法名或参数列做手工空格对齐，避免名称改变后大面积重排。
- 参数列表需要展开时，每个参数单独一行；对象初始化器每个成员单独一行。
- 方法间使用一个空行；方法内部按逻辑步骤分段，不在每条语句后插空行。
- 以 120 字符作为软换行参考，不设为强制编译警告；长字符串、资源路径和文档链接不为满足长度而拆坏语义。

使用现有移动命令的格式示例：

```csharp
private async Task SendMoveAsync(MoveDirection direction)
{
    await this.SendCommandAsync(
        new MoveCommand(
            new MoveCommandInput
            {
                Direction = direction
            }));
}
```

### 3.4 编码、换行与行尾

延续 UTF-8 和 LF 的工程方向。建议自有文本文件统一保留文件末尾换行、移除行尾空格；Markdown 使用段落或显式结构表达换行，不依赖行尾空格。

## 4 配置落地与迁移约定

1. 将缩进、换行、C# 大括号与命名中可自动检查的部分写入 `.editorconfig`；保留现有分析器配置，不通过覆盖配置丢失已有规则。
2. 语义类规则依靠代码审阅，例如 `Set` 和 `Toggle` 的区别、事件是否表达事实、命令名称是否清楚。
3. 格式迁移、符号重命名与业务行为变更分别处理；不在功能修改中顺带重排整仓。
4. 将 UI 模板及少数不一致的 `[GetNode]` 节点字段统一为 `PascalCase`，同步检查注入、`nameof` 信号绑定和场景引用；公开或序列化名称改动另查数据兼容性。
5. 工具只针对自有代码运行，排除 addons 和生成输出。`script_templates/.editorconfig` 当前将模板标记为生成代码，模板格式需单独检查，不能假定普通格式化命令一定覆盖它们。

## 5 讨论记录

| 日期 | 记录 |
| --- | --- |
| 2026-11-30 | 开始讨论命名与缩进规范；核对现有配置、目录守卫和模板，提出本建议稿，尚未确认或实施批量迁移 |
| 2026-11-30 | 用户澄清 UI 视图不发布自定义事件，`.Events.cs` 仅负责订阅和响应；移除助手此前加入的 UI 操作请求 CLR 事件命名建议，并修正 `.Signals.cs` 职责 |
| 2026-12-01 | 将素材文件、`.tres` 资源角色及 Theme 内部名称的具体命名建议记录到主题 05 |
| 2026-12-14 | 确认全篇命名与缩进规范：`[GetNode]` 私有节点字段统一 `PascalCase` 与场景节点保持一致；普通私有字段与 `private static readonly` 统一 `_camelCase`，`const` 为 `PascalCase`；采用 Allman + 控制流强制大括号 + 简单成员允许 `=>`；特性默认独占一行、成组简短注入/节点字段允许同行；保留中文行为测试名与 120 列软行宽参考 |
