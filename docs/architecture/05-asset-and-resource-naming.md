# 05 素材资产与 Godot 资源命名

记录日期：2026-12-01。

更新日期：2026-12-14。

状态：已确认规范（2026-12-14）。原始素材、Godot 资源与 Theme 内部名称分别约定，现有目录整理与资产改名按主题 08 实施。

## 1 迁移前资源结构（2026-12-14 核对）

- 原始素材位于 `assets/texture`、`assets/fonts`、`assets/shaders`，以及尚未放置音频文件的 `assets/music`、`assets/sound`、`assets/data`。
- Godot 配置与表现资源目前分布在 `resource/style`（含 `project_theme.tres`、`common/rounded_button_*.tres`、`fonts/*.tres` 及 `grid|grid_cell|tile/dev/*.tres`）、`resource/animation`（`.res` 动画资源）和 `resource/bus`（[project_bus_layout.tres](../../resource/bus/project_bus_layout.tres)）。
- 业务配置、本地化与 Schema 分别位于 `resource/config`、`resource/localization`、`resource/schemas`。

上述 `resource/style` 及空目录 `assets/music`、`assets/sound` 将按第 3—4 节已确认规范分批整理。

## 2 文件名的通用规范

自有资产的目录和文件名采用小写 `snake_case`，使用清楚的英文语义。避免空格、仅靠大小写区分的名称，以及 `new`、`final`、`copy` 等临时描述。

基本形式为：

```text
主体_用途或变体_状态或序号.扩展名
```

名称按需包含用途、变体、状态或序号。主体放在前面，便于排序和检索。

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

第三方字体、素材包及其许可证保留可追溯的上游名称。例如现有 `ark-pixel-12px-proportional-zh_hans.ttf`、`SpaceGrotesk.ttf`、`JetBrainsMono.ttf` 及其 `LICENSE.txt` / `OFL.txt` 不为统一外观而直接改名。

## 3 `.tres` 与 `.res` 资源统一主体前缀和完整角色后缀

统一采用以下基本形式：

```text
主体或作用域_用途或变体_状态_资源角色.tres
```

始终保留主体前缀与完整资源角色后缀，避免快速搜索重名与类型歧义；即使位于组件或皮肤子目录下，也不省略主体前缀和角色后缀（例如不使用裸 `normal.tres`）。

| Godot 资源 | 规范文件名示例 |
| --- | --- |
| 全项目使用的 Theme | `project_theme.tres` |
| 标题菜单 Theme | `title_menu_theme.tres` |
| 棋盘 Theme | `chessboard_theme.tres` |
| 圆角按钮正常态 StyleBox | `button_rounded_normal_style_box.tres` |
| 圆角按钮悬停态 StyleBox | `button_rounded_hover_style_box.tres` |
| 圆角按钮按下态 StyleBox | `button_rounded_pressed_style_box.tres` |
| 方块开发态正常 StyleBox | `tile_dev_normal_style_box.tres` |
| 棋盘面板 StyleBox | `chessboard_panel_style_box.tres` |
| 蓝图网格 ShaderMaterial | `blueprint_grid_material.tres` |
| 字体变体 FontVariation | `space_grotesk_bold_font_variation.tres` |
| 锻炉热度 Gradient | `forge_heat_gradient.tres` |
| 方块合并缩放 Curve | `tile_merge_scale_curve.tres` |
| 方块悬停动画 Animation | `tile_hover_h_animation.res` |
| 项目 AudioBusLayout | `project_bus_layout.tres` |

`.res` 等二进制 Godot 资源延续相同的主体前缀与角色后缀规则，仅扩展名使用实际格式。

Theme、StyleBox、材质、字体变体、动画和音频总线布局分别使用对应角色名称，便于搜索和识别。

现有 `resource/style/` 下的 `rounded_button_*.tres`、`fonts/*.tres`、`grid|grid_cell|tile/dev/*.tres` 与 `resource/animation/` 下的动画资源按主题 08 同步迁移；`project_theme.tres` 与 `project_bus_layout.tres` 保留现名。

## 4 目录承载归属，文件名承载用途

采用 `assets` 与 `resource` 分工，并按资源类别拆分顶层目录：

- `assets` 放原始素材：`texture`、`audio/{bgm,sfx,ambience}`（替代原空的 `music` 与 `sound`）、`fonts`、`shaders`、`data`。
- `resource` 放 Godot 资源与项目配置：表现类资源按类别拆分为 `theme`、`material`、`font`、`animation`、`bus`（原 `resource/style/` 中的主题、StyleBox 与字体变体按类别分别迁入 `resource/theme/` 与 `resource/font/`）；数据与文案类保持 `config`、`localization`、`schemas`。
- 目录表达资源类别与页面/组件归属，文件名独立表达主体、变体、状态与资源角色。

规范目录示例：

```text
assets/
    texture/ui/menu/title_menu/
        title_menu_background.png
        title_menu_knife_decoration.png
    audio/
        bgm/
            title_menu_bgm.ogg
        sfx/ui/
            button_confirm_01.wav
        ambience/
            forge_ambience_loop.ogg
    shaders/
        blueprint_grid.gdshader
    fonts/
        ...保留上游字体名称与许可证...

resource/
    theme/
        project_theme.tres
        common/
            button_rounded_normal_style_box.tres
            button_rounded_hover_style_box.tres
            button_rounded_pressed_style_box.tres
        title_menu/
            title_menu_theme.tres
        tile/dev/
            tile_dev_normal_style_box.tres
    material/ui/
        blueprint_grid_material.tres
    font/
        space_grotesk_bold_font_variation.tres
    animation/
        tile/hover/
            tile_hover_h_animation.res
    bus/
        project_bus_layout.tres
```

页面专用资源按页面归属放置，跨页面共用的资源放入 `common`。共享资源的修改与实例隔离按所有权约定处理。

## 5 Theme 内部名称与文件名分别约定

| 对象 | 规范规则 | 示例 |
| --- | --- | --- |
| Theme 文件 | `snake_case` + `_theme` | `title_menu_theme.tres` |
| Godot 内置控件类型 | 保持引擎规定的名称 | `Button`、`Label`、`PanelContainer` |
| 自定义 Theme Type Variation | `PascalCase`，描述控件用途或风格 | `TitleMenuButton`、`DangerButton` |
| 内置样式项与属性键 | 保持引擎定义的名称 | `normal`、`hover`、`pressed`、`font_size` |
| 自定义主题项 | `snake_case`，明确含义 | `accent_color`、`panel_padding` |
| 外部资源的可选 `resource_name` | 若填写，建议与文件名主体一致 | `button_rounded_normal_style_box` |

例如 `title_menu_theme.tres` 内可以定义一个 `TitleMenuButton` 变体，基于 `Button`，其 `normal`、`hover`、`pressed` 样式引用相应 StyleBox。文件名、变体名和内置样式键分别遵循各自规则。

一个 Theme 可以包含多个类型和变体，文件按资源使用与维护边界拆分。

单次使用的资源可以内嵌于场景，SubResource ID 由 Godot 管理；外置资源按本主题命名。

## 6 导入数据与迁移范围

`.import`、`.uid` 随所属资产维护，`.godot` 下的导入缓存由引擎生成。

实际改名时同步检查场景、资源、项目配置、代码字符串路径和关联导入数据，保留资源身份。

## 7 依据与讨论记录

[Godot 项目组织文档](https://docs.godotengine.org/en/stable/tutorials/best_practices/project_organization.html) 建议文件与目录使用 snake_case、C# 脚本遵循类型名 PascalCase、节点名使用 PascalCase。角色后缀和目录分工采用本文的项目建议。

[Godot Theme Type Variations 文档](https://docs.godotengine.org/en/stable/tutorials/ui/gui_theme_type_variations.html) 说明变体可以基于现有控件类型继承并覆盖主题项。本项目建议变体名使用 PascalCase，与文件名规则分开。

| 日期 | 记录 |
| --- | --- |
| 2026-12-01 | 讨论素材资产与 `.tres` Theme 等资源命名；核对现有 Theme、StyleBox、AudioBusLayout 及原始素材，提出角色后缀与内部名称建议，尚未实施重命名 |
| 2026-12-14 | 确认全篇资源与资产命名规范：目录按类别拆分 `resource/theme/`、`resource/font/`、`resource/material/`、`resource/animation/`、`resource/bus/`，音频目录统一为 `assets/audio/{bgm,sfx,ambience}`；`.tres`/`.res` 文件统一采用“主体前缀 + 完整角色后缀”（方案 A）；第三方素材保留上游文件名与许可证；Theme Type Variation 用 `PascalCase`、自定义主题项用 `snake_case` |
