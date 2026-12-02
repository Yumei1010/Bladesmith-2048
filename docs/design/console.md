# 控制台基础设施（Console）

更新日期：2026-12-02。

状态：命令服务与配置已实现，游戏内 Host UI 尚未接入；后续交互设计为建议。当前配置有 16 条命令，核对来源为 YAML、Handler Catalog、SystemModule 和 autoload 配置。文中的早期测试数字保留为阶段记录，不表示本次重新执行测试。

---

## 1. 目标

做一个开发期使用的游戏内控制台：

- 命令元数据放在 `resource/config` 的 YAML 里，方便 AI/人工 review、增删和 diff
- 命令行为由 C# handler 实现，YAML 不承载可执行逻辑
- 控制台依赖架构，能通过 CQRS 读写游戏状态
- Host 层最终是全局 autoload，视觉层级在 `UiLayers.Debug`（200），高于 UiRoot（100）
- 交互参考 Minecraft：输入部分命令时显示候选列表，支持键盘、鼠标滚轮、手柄切换

---

## 2. 分层

```
global/console/ConsoleRoot            ← 阶段二：autoload，输入/UI/候选列表
        │
        ▼
scripts/system/console/ConsoleCommandSystem
        │  读取 YAML、校验 handler、解析、补全、执行
        ▼
scripts/console/                       ← 阶段一：纯命令内核
        │  Parser / Matcher / Descriptor / Suggestion / Handler
        ▼
CQRS Commands / Queries
```

约束：

- 控制台可以依赖架构；领域层不反向依赖控制台
- 控制台不是 `UiPage`，不进 UiRouter 的 Push/Pop 栈
- Kernel 不依赖 Godot，可脱离引擎单测
- Host 只负责输入与渲染，不实现业务命令

---

## 3. 当前进度（阶段一）

### 已完成

#### 配置层

- `resource/schemas/console_command.schema.json`
- `resource/config/console/commands/*.yaml`（当前 16 条命令）

YAML 字段：

| 字段 | 用途 |
|---|---|
| `id` | 稳定主键 |
| `name` | 输入路径，可含空格，如 `rules set` |
| `aliases` | 逗号分隔的别名，如 `"rules switch"` |
| `description` | 说明 |
| `usage` | 用法 |
| `category` | 帮助分组 |
| `handler` | C# handler 的稳定 id |
| `dev_only` | 是否只在 Development 注册 |
| `order` | 排序 |
| `hidden` | 是否从 help 隐藏 |

> 框架限制：schema 数组生成 `IReadOnlyList<string>`，YAML 反序列化会失败，所以 `aliases` 先用逗号分隔字符串。以后需要数组时再补自定义 converter。

#### 命令内核

`scripts/console/`：

- `ConsoleCommandDescriptor`
- `ConsoleCommandParser`（空白分词、引号、转义、token 位置）
- `ConsoleCommandMatcher`（命令路径补全 + 参数补全委托）
- `ConsoleSuggestion`
- `ConsoleCommandResult`
- `IConsoleOutput`
- `IConsoleCommandService`
- `ConsoleCommandContext`
- `ConsoleCommandHandler`
- `ConsoleCommandHandlerCatalog`

#### 架构 System

`scripts/system/console/ConsoleCommandSystem.cs`：

- 在 `SystemModule` 注册
- `OnInit` 读取 `ConfigRuntime` + `GetConsoleCommandTable()`
- 校验 `handler` 是否存在、命令名是否重复
- 只注册 `dev_only` 允许的命令
- 执行命令时走 CQRS

Host 后续取服务：

```csharp
var console = GameEntryPoint.Architecture.Context
    .GetService<IConsoleCommandService>();
```

注意：`IConsoleCommandService` 不是 `ISystem` 接口，不能用 `GetSystem<T>()`。

#### 已有命令

| 命令 | 用法 | handler |
|---|---|---|
| help | `help [command]` | `builtin.help` |
| clear | `clear` | `builtin.clear` |
| echo | `echo <text...>` | `builtin.echo` |
| rules list | `rules list` | `chessboard.rules.list` |
| rules current | `rules current` | `chessboard.rules.current` |
| rules set | `rules set <profileId>` | `chessboard.rules.set` |
| new | `new` | `chessboard.new` |
| move | `move <direction>` | `chessboard.move` |
| cells | `cells` | `chessboard.cells` |
| settings show | `settings show` | `settings.show` |
| settings volume | `settings volume <master\|bgm\|sfx> <0..1>` | `settings.volume` |
| settings resolution | `settings resolution <width> <height>` | `settings.resolution` |
| settings fullscreen | `settings fullscreen [on|off]` | `settings.fullscreen` |
| settings language | `settings language <zhs\|eng>` | `settings.language` |
| settings reset | `settings reset` | `settings.reset` |
| settings save | `settings save` | `settings.save` |

补全已支持：

- 命令路径前缀：`r` → `rules list/current/set`
- 子命令：`rules ` → 三个子命令
- 参数：`rules set ` → 规则 profile；`move ` → 方向
- 别名：`restart` 解析回 `new`

#### 测试

- `ConsoleCommandParserTests`
- `ConsoleCommandMatcherTests`
- `ConsoleCommandConfigTests`

阶段一初次验收记录，保留原始结果，不代表当前测试总数：

- `dotnet build`：0 警告 0 错误
- `dotnet test`：152 全绿
- headless 冒烟执行了 `help / rules list / rules set classic4_100 / rules current / cells / move left / new / cells`，输出正常
- 所有 YAML `handler` 都能在 `ConsoleCommandHandlerCatalog` 找到

---

## 4. 下一步

### 阶段二：Host UI

目标：把已经存在的命令服务和补全能力接到游戏内控制台。

建议文件：

```text
global/console/
  ConsoleRoot.cs
  ConsoleRoot.Dependencies.cs
  ConsoleRoot.Properties.cs
  ConsoleRoot.Signals.cs
  ConsoleRoot.Events.cs
global/console_root.tscn
```

要点：

- `CanvasLayer.Layer = UiLayers.Debug`（200），高于 UiRoot（100）
- `ProcessMode = Always`，暂停时仍可使用
- 默认隐藏，按键或手柄动作呼出
- 底部抽屉式布局：
  - 上方：`RichTextLabel` 输出/历史
  - 中间：候选列表（最多 8~10 行，选中高亮）
  - 下方：`LineEdit` 输入
- 输入打开时拦截游戏输入，关闭时恢复
- 鼠标打开时可见，关闭后恢复原状态
- 键盘：
  - `F1` 或 `~` 开关
  - `↑/↓` 候选选择；无候选时命令历史
  - `Tab` 补全当前候选
  - `Enter` 执行
  - `Esc` 关闭
  - `PageUp/PageDown` 滚动输出
- 鼠标滚轮：候选列表滚动；无候选时滚输出
- 手柄：
  - `ui_up` / `ui_down` 切换候选
  - `ui_accept` 确认
  - `ui_cancel` 关闭
  - 自定义 `console_toggle` 动作
- 输出适配器实现 `IConsoleOutput`，池线程输出统一回主线程刷新

启动顺序待定：

- 方案 A：`ConsoleRoot` 放在 autoload 最前，需要等待 `GameEntryPoint.Architecture` 就绪
- 方案 B：放在 `GameEntryPoint` 之后，绑定简单；视觉上仍由 `Layer=200` 保证最高

建议先用方案 B，稳定后再考虑前移。

### 阶段三：交互增强

- 命令历史上下键
- Tab 循环候选
- 鼠标点击候选填入、双击执行
- 手柄输出滚动/开关
- `ILogger` 日志 appender 接入控制台
- YAML 热重载
- 如果确实需要数组别名，补自定义配置 converter

### 阶段四：随项目成长

- 更多领域命令：矿石、锻造、关卡、存档、调试生成
- 命令权限/环境细分
- 远程控制台/日志导出（可选）
- 命令执行审计

---

## 5. 如何新增一条命令

1. 在 `resource/config/console/commands/` 新增 YAML
2. 写一个 `ConsoleCommandHandler` 子类
3. 在 `ConsoleCommandHandlerCatalog` 注册 `handler` id
4. 补 parser/matcher/handler 测试
5. `dotnet build` + `dotnet test`
6. 运行 `ConsoleCommandConfigTests`，确认 YAML 能被加载且 handler 存在

---

## 6. 已知限制

- 还没有 Host UI，控制台目前只能通过代码/测试调用
- 还没有 autoload，`ConsoleRoot` 未创建
- `aliases` 暂为逗号分隔字符串，不是数组
- `rules set`、`new` 等 dev-only 命令在非 Development 环境不会注册
- 没有日志接入、热重载、命令历史（Host 阶段补）
- `handler` 缺失目前由启动期校验 + 测试兜底，没有编译期校验

---

## 7. 相关文件

```text
resource/schemas/console_command.schema.json
resource/config/console/commands/*.yaml

scripts/console/*.cs
scripts/console/handlers/*.cs
scripts/system/console/ConsoleCommandSystem.cs
scripts/module/SystemModule.cs

tests/Bladesmith2048.Tests/ConsoleCommandParserTests.cs
tests/Bladesmith2048.Tests/ConsoleCommandMatcherTests.cs
tests/Bladesmith2048.Tests/ConsoleCommandConfigTests.cs
```
