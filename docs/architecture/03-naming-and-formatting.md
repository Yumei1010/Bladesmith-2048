# 03 命名与缩进规范

记录日期：2026-11-30。

状态：命名与缩进规则讨论稿。第 1 节记录现有工程约束，其余为助手建议，尚未确认为统一实施规范。本次不重命名生产代码、不修改格式配置，也不批量格式化。

已澄清的架构前提：UI 视图组件不发布自定义请求事件，`.Events.cs` 只负责事件订阅、退订与响应；命名建议遵守这一前提。

## 1 现有工程约束与差异

- [仓库一致性测试](../../tests/Bladesmith2048.Tests/RepositoryConsistencyTests.cs) 已检查脚本目录使用 `snake_case`、命名空间与目录一致。
- 当前项目的 C# 类型与脚本文件名主要使用 `PascalCase`；命名空间则保留与目录一致的小写段，不能直接套用全部 PascalCase 的命名空间规则。
- [.editorconfig](../../.editorconfig) 已指定 UTF-8，并包含分析器配置；尚未指定缩进宽度和大括号风格。
- [.gitattributes](../../.gitattributes) 已要求 Git 识别的文本文件使用 LF 换行。
- 私有普通字段主要使用 `_camelCase`；生产节点引用常使用 `Board`、`StartButton` 等 PascalCase 字段，而 [UI 模板](../../script_templates/UiPage/TemplatePage.Dependencies.cs) 使用 `_titleLabel`、`_startButton`。这一差异需要统一。
- 当前 C# 代码主要采用四空格缩进，但控制流存在省略大括号、嵌套语句连续缩进等不同写法。

## 2 命名建议

### 2.1 目录、文件与命名空间

| 对象 | 建议规则 | 示例 |
| --- | --- | --- |
| 业务脚本目录 | `snake_case`，按领域与职责组织 | `scripts/cqrs/chessboard/command` |
| C# 文件 | 与主要类型同名，使用 `PascalCase` | `SetChessboardRemainingCommand.cs` |
| partial 文件 | 类型名 + 职责后缀 | `TitleMenu.Signals.cs` |
| 命名空间 | 与项目内相对目录逐段一致 | `Bladesmith2048.scripts.cqrs.chessboard.command` |
| 场景与资源文件 | `snake_case`，保留文件格式的复合后缀 | `test_chessboard_page.tscn`、`chessboard_tile.schema.json` |
| 场景节点 | `PascalCase`，体现含义和必要的控件角色 | `StartButton`、`RemainingLabel`、`TileLayer` |

新增业务目录避免使用 C# 关键字。源代码目录命名需要兼容命名空间、Godot 资源路径与源生成器；场景和脚本的对应目录继续保持一致。

原始素材、Theme、StyleBox 及其他 Godot 资源的文件命名细节见 [素材资产与 Godot 资源命名](05-asset-and-resource-naming.md)，其中文件名与 Theme 内部类型、属性键分别约定。

每个生产消息类型原则上独立文件，便于搜索与组合，不为减少文件数把多个字段命令塞入同一文件。测试夹具等紧密关联的内部辅助类型可以随所属测试组织。

### 2.2 C# 标识符

| 对象 | 建议规则 | 示例 |
| --- | --- | --- |
| 类型、公开成员、属性、方法 | `PascalCase` | `ChessboardModel`、`Remaining`、`ResetBudget` |
| 接口 | `I` + `PascalCase` | `IInputBindingCommitter` |
| 私有实例字段 | `_camelCase` | `_remaining`、`_tileLayer` |
| 私有静态字段，包括 readonly | `_camelCase` | `_sharedCache` |
| 常量，包括私有常量 | `PascalCase` | `SwipeThreshold` |
| 参数、局部变量 | `camelCase` | `remaining`、`profileId` |
| 布尔属性与判断方法 | 使用自然的判断语义 | `IsEmpty`、`CanMove`、`HasNoElements`、`Allows` |
| 自定义 Task / ValueTask 方法 | 使用 `Async` 后缀 | `TryMoveAsync`、`ApplyProfileAsync` |
| 泛型参数 | 使用 `T` 或 `T` + 含义 | `TInput`、`TResult` |

异步方法的规则不改变框架规定的重写签名。Command 与 Query 类型不因当前使用异步分发而增加 `Async` 后缀。

缩写在复合词中按普通单词处理，例如 `Ui`、`Cqrs`、`Id`。保留外部 API 的既有名称，如 `GD`、`_Ready`、`_Input`，以及框架生成成员的名称。已有枚举和序列化名称不因风格建议自动重命名。

避免仅为缩短名称而使用 `mgr`、`ctx` 等缩写；局部算法中的 `row`、`col`、`index` 及循环计数可以采用上下文清楚的简短名字。业务标识符优先英文，中文可用于文档、注释及行为描述式测试名，保留当前测试写法。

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

`View` 在上述读取投影中表示数据，不包含 Godot 节点。UI 类型继续使用 `Page`、`Panel`、`Menu` 等角色名；不要求标量查询为命名形式额外包装一个 DTO。

推荐统一操作词的含义：

- `Set`：写入调用方给定的明确目标值。
- `Reset`：恢复到定义好的初始值或默认状态。
- `Consume`：按业务语义消耗资源或预算。
- `Apply`：应用已有设置、规则或配置，应明确作用目标。
- `Toggle`：读取当前状态并取反；接收目标布尔值的操作应使用 `Set`。
- `Try`：把拒绝或无法完成作为可判断的正常结果，不以该词承诺所有异常都会被吞掉。

例如当前 `ToggleFullscreenCommand` 接收明确的 `Fullscreen` 值，执行的是设置目标状态；后续迁移时建议改为对应的 `Set` 名称，真正取反的操作才使用 `Toggle`。

上述新增名称均为示意；当前 `MoveCommand` 等类型未在本次改名。方法不要求重复所属类型已经清楚表达的全部领域前缀，例如 `ChessboardModel.ResetBudget()` 可以继续使用。

### 2.4 业务事件、节点信号与处理方法

| 对象 | 建议规则 | 示例 |
| --- | --- | --- |
| 已发生的业务事实事件类型 | 领域对象 + 事实或结果 + `Event` | `ChessboardChangedEvent` |
| 快照交付事件类型 | 领域对象 + 快照就绪语义 + `Event` | `ChessboardSnapshotReadyEvent` |
| 输入信号处理方法 | `On` + 来源及信号含义 | `OnStartButtonPressed` |
| 业务事件处理方法 | `On` + 业务事实 | `OnChessboardChanged` |

`On` 用于处理方法。Godot 节点自带信号的名称遵循其 API，例如按钮的 `Pressed`；不据此为 UI 视图新增自定义信号或 CLR 请求事件。

输入处理方法把交互桥接为业务命令，例如 `OnStartButtonPressed` 发送开始游戏命令。业务系统完成处理后发布相应事件，视图在 `.Events.cs` 订阅并响应。UI 视图不额外发布一个 `MoveRequested` 等请求事件，也不自行发布 `ChessboardChangedEvent`。

### 2.5 节点引用统一遵守私有字段规则

建议普通私有节点引用也使用 `_camelCase`，场景节点仍使用 PascalCase。例如 C# 字段 `_startButton` 对应场景节点 `StartButton`，信号绑定中的字段引用使用 `nameof(_startButton)`。

当前模板已采用下列写法：

```csharp
[GetNode]
private Button _startButton = null!;
```

默认路径推导依赖源生成器。迁移前应检查生成结果，并验证实际节点注入与信号绑定；必要时显式指定查找路径。跨场景实例边界时不能仅因名称相同就假定 `%唯一名` 可达。

字段重命名不强迫场景节点同步改变名称。涉及 Godot 导出属性、资源字段或序列化成员的改名，则需要单独检查现有资源和存档兼容性。

### 2.6 partial 文件沿用职责划分

建议继续使用 `<Type>.cs`、`.Dependencies.cs`、`.Properties.cs`、`.Signals.cs`、`.Events.cs` 的现有结构：

- 主文件放类型定义、生命周期入口及核心展示方法。
- `Dependencies` 放节点引用、注入依赖及依赖就绪处理。
- `Properties` 放局部展示字段与属性；暂不因后缀字面含义新增迁移。
- `Signals` 放 Godot 节点信号回调、输入处理和命令桥接，不声明或发布自定义请求事件。
- `Events` 仅放业务事件订阅、退订与响应处理，不承担事件发布。

不要求每个类型都生成全部 partial 文件；需要独立职责时可以继续拆分，脚本数量不构成限制。

交互动效和样式复杂时，建议按需增加 `.Styles.cs` 与 `.Animations.cs`，或提取组件局部的表现协作者，职责说明见 [UI 表现逻辑、动效与样式装配](06-ui-presentation-and-style-ownership.md)。

### 2.7 外部数据键是独立契约

C# 标识符风格不自动决定 JSON/YAML 键、配置 ID、控制台 handler ID、本地化键或存档字段的写法。它们需要匹配实际 Schema、加载器和已有数据。

当前矿石配置采用 `mustHave`、`spawnWeight` 等 camelCase 键，控制台 Schema 则包含 `dev_only`。本次记录差异，不进行风格化重命名；若要统一，应同步评估 Schema、生成类型、读取方式和数据兼容性。

## 3 缩进与布局建议

### 3.1 按文件类型明确缩进

| 文件类型 | 建议缩进 |
| --- | --- |
| 自有 C# 代码与 C# 模板 | 4 个空格，禁止 Tab |
| 自有项目 XML，如 `.csproj`、`.props` | 4 个空格 |
| 自有 JSON、YAML | 2 个空格，禁止 Tab |
| Markdown | 正文不额外缩进；列表嵌套和续行以 4 空格为约定，围栏代码按目标语言格式 |
| Godot 场景和资源文件 | 保持 Godot 编辑器生成格式，不套用 C# 格式化规则 |
| 第三方 addons 与生成代码 | 保留所属工具或上游格式，不纳入全仓人工重排 |

### 3.2 C# 大括号与控制流

建议采用 Allman 风格：类型、方法、控制流和多行初始化器的左大括号另起一行，大括号自身与所属语句对齐，块内容增加一级缩进。

`if`、`else`、`for`、`foreach`、`while` 等控制流即使只有一条语句也使用大括号。提前返回可以保留，用明确的块减少后续插入代码时的歧义。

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

简单属性和单一、简短的方法可以保留表达式体，不为一行纯转发表达式机械增加代码块。

### 3.3 换行与连续缩进

- 换行后的参数、链式调用和表达式增加一级缩进，即 4 空格。
- 不按前一行的方法名或参数列做手工空格对齐，避免名称改变后大面积重排。
- 参数列表需要展开时，每个参数单独一行；对象初始化器每个成员单独一行。
- 方法间使用一个空行；方法内部按逻辑步骤分段，不在每条语句后插空行。
- 建议以 120 字符作为软换行参考；长字符串、资源路径和文档链接不为满足长度而拆坏语义。

以下仅演示格式，使用当前已有命令类型：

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

## 4 配置落地与迁移建议

1. 讨论确定后，将缩进、换行、C# 大括号与命名中可自动检查的部分写入 `.editorconfig`；保留现有分析器配置，不通过覆盖配置丢失已有规则。
2. 语义类规则依靠代码审阅，例如 `Set` 和 `Toggle` 的区别、事件是否表达事实、命令名称是否清楚。
3. 格式迁移、符号重命名与业务行为变更分别处理；不在功能修改中顺带重排整仓。
4. 节点字段重命名同时检查注入、`nameof` 信号绑定和场景引用；公开或序列化名称改动另查数据兼容性。
5. 工具只针对自有代码运行，排除 addons 和生成输出。`script_templates/.editorconfig` 当前将模板标记为生成代码，模板格式需单独检查，不能假定普通格式化命令一定覆盖它们。

## 5 讨论记录

| 日期 | 记录 |
| --- | --- |
| 2026-11-30 | 开始讨论命名与缩进规范；核对现有配置、目录守卫和模板，提出本建议稿，尚未确认或实施批量迁移 |
| 2026-11-30 | 用户澄清 UI 视图不发布自定义事件，`.Events.cs` 仅负责订阅和响应；移除助手此前加入的 UI 操作请求 CLR 事件命名建议，并修正 `.Signals.cs` 职责 |
| 2026-12-01 | 将素材文件、`.tres` 资源角色及 Theme 内部名称的具体命名建议记录到主题 05 |
