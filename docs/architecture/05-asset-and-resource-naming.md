# 05 素材资产与 Godot 资源命名

记录日期：2026-12-01。

状态：建议稿。延续主题 03 的文件名 `snake_case` 方向，补充原始素材、`.tres` 资源和 Theme 内部名称的具体建议，尚未执行资产重命名或目录迁移。

## 1 当前情况

- 原始素材主要位于 `assets/texture`、`assets/fonts`、`assets/shaders`。
- Godot 配置资源主要位于 `resource/theme`、`resource/bus`。
- [project_theme.tres](../../resource/theme/project_theme.tres) 的资源类型是 `Theme`。
- `resource/theme/common/rounded_button_*.tres` 的资源类型是 `StyleBoxFlat`，分别表示 normal、hover、pressed 状态的按钮样式。
- [project_bus_layout.tres](../../resource/bus/project_bus_layout.tres) 的资源类型是 `AudioBusLayout`。

`.tres` 扩展名本身不能区分以上资源角色，建议由文件名补充语义。

## 2 文件名的通用建议

自有资产的目录和文件名采用小写 `snake_case`，使用清楚的英文语义。避免空格、仅靠大小写区分的名称，以及 `new`、`final`、`copy` 等临时描述。

基本形式为：

```text
主体_用途或变体_状态或序号.扩展名
```

各段只在有实际含义时添加，不要求每个文件填满全部段。主体优先放在前面，使同类资产易于排序和检索。

| 素材类别 | 示例 |
| --- | --- |
| 菜单背景 | `title_menu_background.png` |
| 菜单装饰 | `title_menu_knife_decoration.png` |
| 矿石图标 | `ore_hematite_icon.png` |
| 矿石方块贴图 | `ore_hematite_small.png` |
| UI 音效 | `button_confirm_01.wav` |
| 锻造音效 | `hammer_strike_01.wav` |
| 循环环境声 | `forge_ambience_loop.ogg` |
| 背景音乐 | `title_menu_bgm.ogg` |
| 着色器源码 | `blueprint_grid.gdshader` |

扩展名已能说明格式时，不再添加 `_png`、`_wav` 等格式后缀。`icon`、`background`、`loop` 等部分表达实际用途，可以保留。

序号只用于确实存在的帧序列或同类变体，例如 `hammer_strike_01.wav`、`hammer_strike_02.wav`。序号使用固定宽度；当前建议一般从 `01` 开始，存在工具或序列协议要求时遵循该约定。

正式文件名不以 `v2`、`final2` 追踪编辑历史，版本由 Git 管理。分辨率、尺寸、语言或实际风格若是需要同时保留的区别，可以作为有意义的变体写入名称。

第三方字体、素材包及其许可证保留可追溯的上游名称。例如现有 `ark-pixel-12px-proportional-zh_hans.ttf` 和 `LICENSE.txt` 不为统一外观而直接改名。

## 3 `.tres` 资源增加角色后缀

建议基本形式为：

```text
主体或作用域_用途或变体_状态_资源角色.tres
```

同样按需省略可选段；资源角色保留。名称表达资源用途，不必逐字复制完整 Godot 类名。

| Godot 资源 | 建议文件名 |
| --- | --- |
| 全项目使用的 Theme | `project_theme.tres` |
| 标题菜单 Theme | `title_menu_theme.tres` |
| 棋盘 Theme | `chessboard_theme.tres` |
| 圆角按钮正常态 StyleBox | `button_rounded_normal_style_box.tres` |
| 圆角按钮悬停态 StyleBox | `button_rounded_hover_style_box.tres` |
| 圆角按钮按下态 StyleBox | `button_rounded_pressed_style_box.tres` |
| 棋盘面板 StyleBox | `chessboard_panel_style_box.tres` |
| 蓝图网格 ShaderMaterial | `blueprint_grid_material.tres` |
| UI 正文字体 FontVariation | `ui_body_font_variation.tres` |
| 锻炉热度 Gradient | `forge_heat_gradient.tres` |
| 方块合并缩放 Curve | `tile_merge_scale_curve.tres` |
| 项目 AudioBusLayout | `project_bus_layout.tres` |

`.res` 等 Godot 资源格式如果采用相同用途，也延续相同文件名主体与角色，只使用实际文件格式的扩展名。

不建议将所有 `.tres` 都叫做 `config`，也不使用不能说明用途的 `theme_01.tres`、`material_new.tres`。Theme、StyleBox、材质和业务配置分别使用明确角色名称。

当前 `project_theme.tres`、`project_bus_layout.tres` 可以保留；`rounded_button_normal.tres` 等可在后续迁移时改为表中的形式。本次只提出候选名称。

## 4 目录承载归属，文件名承载用途

建议沿用项目现有的 `assets` 与 `resource` 分工：

- `assets` 放图像、音频、字体和着色器源码等素材。
- `resource` 放项目组织的 Godot 资源与配置；Theme、StyleBox、材质等按职责继续分组。
- 目录提供领域或页面归属，文件名提供可识别的对象、用途和资源角色，不把全部上下文机械重复在每个文件名里。

示意组织如下；其中新增目录和文件仅为例子，不代表已经创建：

```text
assets/
    texture/ui/menu/title_menu/
        title_menu_background.png
        title_menu_knife_decoration.png
    audio/sfx/ui/
        button_confirm_01.wav
    shaders/
        blueprint_grid.gdshader
    fonts/
        ...保留上游字体名称...

resource/
    theme/
        project_theme.tres
        common/
            button_rounded_normal_style_box.tres
            button_rounded_hover_style_box.tres
            button_rounded_pressed_style_box.tres
        title_menu/
            title_menu_theme.tres
    material/ui/
        blueprint_grid_material.tres
    font/
        ui_body_font_variation.tres
    bus/
        project_bus_layout.tres
```

页面专用资源按页面归属放置，确认跨页面共用的资源再放入 `common`。不因多个控件碰巧外观一致，就假定它们未来必须共享同一个可变资源。

## 5 Theme 内部名称与文件名分别约定

| 对象 | 建议规则 | 示例 |
| --- | --- | --- |
| Theme 文件 | `snake_case` + `_theme` | `title_menu_theme.tres` |
| Godot 内置控件类型 | 保持引擎规定的名称 | `Button`、`Label`、`PanelContainer` |
| 自定义 Theme Type Variation | `PascalCase`，描述控件用途或风格 | `TitleMenuButton`、`DangerButton` |
| 内置样式项与属性键 | 保持引擎定义的名称 | `normal`、`hover`、`pressed`、`font_size` |
| 自定义主题项 | `snake_case`，明确含义 | `accent_color`、`panel_padding` |
| 外部资源的可选 `resource_name` | 若填写，建议与文件名主体一致 | `button_rounded_normal_style_box` |

例如 `title_menu_theme.tres` 内可以定义一个 `TitleMenuButton` 变体，基于 `Button`，其 `normal`、`hover`、`pressed` 样式引用相应 StyleBox。文件名、变体名和内置样式键分别遵循各自规则。

一个 Theme 可以包含多个类型和变体，不需要为每个变体都建立独立 Theme 文件。是否独立成文件取决于资源的使用与维护边界，文件数量本身不构成限制。

场景内嵌的单次使用资源可以继续保留，不为满足文件命名规则强制全部外置。Godot 自动生成的 SubResource ID 不作为人工命名规范的考核对象；如果外置成文件，再遵循本主题的资源名约定。

## 6 导入数据与迁移范围

`.import`、`.uid` 等关联文件按 Godot 的资源管理规则维护，不另起一套人工资产名称，也不把 `.godot` 下的导入缓存作为手工编辑的资源源文件。

实际改名时需要同步检查场景、资源、项目配置、代码字符串路径和关联导入数据，保留资源身份。不能只重命名源文件就假定所有引用都自动正确。本次未移动或重命名任何资产。

## 7 依据与讨论记录

[Godot 项目组织文档](https://docs.godotengine.org/en/stable/tutorials/best_practices/project_organization.html) 建议文件与目录使用 snake_case、C# 脚本遵循类型名 PascalCase、节点名使用 PascalCase。上述角色后缀和目录分工是本项目的建议，并非引擎强制要求。

[Godot Theme Type Variations 文档](https://docs.godotengine.org/en/stable/tutorials/ui/gui_theme_type_variations.html) 说明变体可以基于现有控件类型继承并覆盖主题项。本项目建议变体名使用 PascalCase，与文件名规则分开。

| 日期 | 记录 |
| --- | --- |
| 2026-12-01 | 讨论素材资产与 `.tres` Theme 等资源命名；核对现有 Theme、StyleBox、AudioBusLayout 及原始素材，提出角色后缀与内部名称建议，尚未实施重命名 |
