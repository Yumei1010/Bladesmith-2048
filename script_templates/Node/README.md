# 节点模板与分部类生成

## 快速使用

1. 在 Godot 中使用本目录的节点模板创建主脚本，例如 `InventoryPage.cs`，保存文件并补好与目录一致的命名空间。
2. 在场景树中选中挂有该 C# 主脚本的节点。
3. 打开 Godot 命令面板，搜索并运行 `CreateNodePartials`。首次增加工具后，等待编辑器完成文件扫描。
4. 若命令面板未显示入口，打开 [生成脚本](../../editor_tools/node_partials/create_node_partials.gd)，在 Godot 脚本编辑器中按 **Ctrl+Shift+X**，或选择 **File > Run**。

工具会在主脚本旁补齐：

```text
InventoryPage.cs
InventoryPage.Dependencies.cs
InventoryPage.Properties.cs
InventoryPage.Signals.cs
InventoryPage.Events.cs
InventoryPage.Styles.cs
InventoryPage.Animations.cs
```

支持一次选中多个节点，相同主脚本只处理一次。重复运行只补缺失文件，已有文件和主脚本都保留。只想生成部分分部时，修改 `editor_tools/node_partials/create_node_partials.gd` 的 `PARTS`，例如 `["Styles", "Animations"]`。

生成器读取磁盘上保存的普通、非泛型 partial 节点类，沿用主文件类名和命名空间；支持单个文件级或块级 namespace。主文件无 namespace 时，分部也使用全局命名空间。多个或嵌套 namespace 不做猜测处理。

Godot 原生脚本创建入口按新文件名生成类名，不适合直接创建 `InventoryPage.Styles.cs` 并让它自动归属 `InventoryPage`。因此六个分部骨架放在 `partials/*.cs.template`，由上述工具替换类名与命名空间，避免创建成不同的类。

## 分部职责

| 分部 | 职责 |
| --- | --- |
| Dependencies | 节点与展示依赖，按需放置依赖就绪处理 |
| Properties | 本地展示字段、属性和导出参数 |
| Signals | 节点信号、玩家输入和命令桥接 |
| Events | 业务事件订阅、退订和响应，不发布事件 |
| Styles | 样式选择、应用和缓存 |
| Animations | 动效构建、播放、中止和复位 |

骨架不重复继承基类、不重复添加 `[Log]` 或 `[ContextAware]`，示例默认注释，不自动引入节点依赖或同名方法。将主文件已有的方法迁到分部时只保留一份实现。

启用节点注入或信号绑定后，在主文件补齐对应生成方法调用。需要调整骨架时，编辑 `partials/` 下对应文件，不要改生成器来拼接业务逻辑。

工具仅在编辑器运行，不用启用插件，也不修改页面注册、场景结构或业务行为。`.cs.uid` 等资源关联文件由 Godot 文件扫描维护。

可执行脚本放在 `editor_tools/node_partials/`，模板数据保留在本目录的 `partials/`。不要把可执行工具移回 `script_templates/`：Godot 编辑器会将此目录下的 GDScript 当作模板跳过编译，即使文件中定义了 `_run`，执行时也可能报告 `Required virtual method EditorScript::_run must be overridden`。

这一行为对应 [Godot 4.7.2 的 GDScript 模板目录判断](https://github.com/godotengine/godot/blob/4.7.2-stable/modules/gdscript/gdscript.cpp#L717-L722)。验证工具时需要执行编辑器入口，不能只检查模板目录下脚本的语法或全局类注册。

若更新前已打开旧工具脚本，等待 Godot 重新扫描文件，关闭旧路径的脚本标签，再从新路径打开工具。

入口使用 Godot 的 [EditorScript](https://docs.godotengine.org/en/stable/classes/class_editorscript.html) 功能；原生模板格式见 [Creating script templates](https://docs.godotengine.org/en/stable/tutorials/scripting/creating_script_templates.html)。
