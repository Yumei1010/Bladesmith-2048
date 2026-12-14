# 架构规范

本目录记录架构规范、设计建议和待讨论问题，供开发与代码审阅使用。

其他设计、研究与工具资料见 [项目文档索引](../README.md)。

## 记录约定

- 每个主题使用一份 Markdown 文档，按讨论顺序编号。
- 文档按「已确认规范」「建议稿」「待讨论事项」标明决策状态。
- 用户提出总体方向，助手负责推导细节约束、提出建议并说明取舍；需要讨论的关键决策集中列出。
- 后续讨论直接更新对应主题的正文，并在讨论记录中注明日期和结论。
- 规范确认记录决策，代码迁移记录实施范围和验证结果。
- 研究文档提供证据和背景，现行规则以本目录的确认记录为准。
- 正文直接陈述观点，以事实、推理和例子支撑；保留影响结论和适用范围的限制条件。

## 已确认方向汇总

下表汇总已确认方向，具体细则见各主题。

| 方向 | 确认范围 | 详细记录 |
| --- | --- | --- |
| UI 更新与 CQRS | 玩家输入经回调桥接为命令，业务系统组合命令与查询，完成后发送事件驱动视图更新；业务事实走事件，本地展示状态由组件维护；首次展示走快照命令与就绪事件（`pageSessionId`/`requestId`/`stateVersion` 严格分工）；共享载荷不可变（`ImmutableArray<T>`）；统一轻量请求结果事件结束等待与反馈拒绝/失败；`.Events.cs` 统一主线程投递与退出防呆 | [01](01-ui-event-cqrs.md) |
| 视图不发布自定义请求事件 | `.Signals.cs` 处理输入与命令桥接；`.Events.cs` 只负责订阅、退订与响应；跨组件展示导航走统一导航命令与事件 | [01](01-ui-event-cqrs.md) / [06](06-ui-presentation-and-style-ownership.md) |
| 消息分层与结果契约 | 三层消息边界（入口命令仅路由、操作命令不发事件、原子读写唯一访问 Model）；顶层入口产出 `Applied`/`NoChange`/`Rejected(reason)`/`Canceled`/`Failed` | [02](02-command-query-granularity.md) |
| Model 定位与版本 | 仅持有权威事实、纯派生与数据不变量；剥离 `Configure` 预算重置策略；移除空壳 `GridCellsModel`/`TilesModel`；`StateVersion` 按顶层有效变更递增 1 并支持 `ChessboardMemento` | [04](04-model-responsibility-and-boundaries.md) |
| UI 表现、动效与样式 | 页面协调/组件自治/资源定义外观；三层状态与通用组件归属；棋盘动画期单槽输入预缓存（重置立即打断清空）；共享资源只读与显式 Theme 装配；Grid 4×4↔5×5 预建 25 格按坐标激活 | [06](06-ui-presentation-and-style-ownership.md) |
| 领域计算、System 与执行门 | 几何/合并/生成迁至 `scripts/domain/chessboard/`、取消 System 注册并去 `System` 后缀；`ChessboardOperationGate` 串行排队、`AsyncLocal` 防嵌套自锁、禁重入顶层入口、Gate 内提交后发事件、写前 `ChessboardMemento` 自动回滚 | [10](10-domain-calculation-and-system-boundaries.md) |
| 命名与缩进规范 | `[GetNode]` 节点字段统一 `PascalCase` 与场景同名；普通私有字段与 `private static readonly` 用 `_camelCase`，`const` 用 `PascalCase`；Allman + 控制流强制大括号 | [03](03-naming-and-formatting.md) |
| 素材与资源命名 | 拆分为 `resource/theme/`、`font/`、`material/`、`animation/`、`bus/` 与 `assets/audio/{bgm,sfx,ambience}`；`.tres`/`.res` 统一主体前缀 + 完整角色后缀 | [05](05-asset-and-resource-naming.md) |
| 注释规范 | 代码注释简洁中文（与英文诊断分工）；不开启 `CS1591`，按契约复杂度补 XML 注释；模板仅留 `meta-*` 与最小骨架 | [07](07-comments.md) |
| 诊断统一英文 | 项目自有运行日志、异常消息和开发诊断信息使用英文；玩家提示独立本地化 | [09](09-logging-and-errors.md) |
| 日志与错误处理 | 写入 Command 记开始+终态、只读 Query 记终态；双端 Appender 过滤（控制台 Dev Debug/Release Info，文件常开 CQRS Trace）；20 会话/10 MB/100 MB；单点异常记录、UI 三级初始化失败与退出先收尾后 Flush/Dispose | [09](09-logging-and-errors.md) |

截至 2026-12-14，全部 9 篇规范文档（`01`–`07`、`09`、`10`）均已确认为现行规范，且 [代码迁移清单](08-migration-plan.md) 全部七个批次已落地并通过全量托管与原生测试验证。

## 主题索引

后续议题与建议顺序见 [架构讨论清单](discussion-roadmap.md)。

已迁移范围、例外与验证数据汇总于 [代码迁移清单](08-migration-plan.md)。

编号沿用讨论顺序，08 记录实施清单。

| 编号 | 主题 | 状态 |
| --- | --- | --- |
| 01 | [UI 事件更新与 CQRS 交互链路](01-ui-event-cqrs.md) | 已确认并落地实施（棋盘、主页面导航与设置闭环） |
| 02 | [Command 与 Query 的原子化和组合](02-command-query-granularity.md) | 已确认并落地实施（三层边界 + 静态守卫） |
| 03 | [命名与缩进规范](03-naming-and-formatting.md) | 已确认并落地实施（`.editorconfig` + 模板与命令语义统一） |
| 04 | [Model 的定位与拆分](04-model-responsibility-and-boundaries.md) | 已确认并落地实施（`StateVersion`、`ChessboardMemento`、移除空壳 Model） |
| 05 | [素材资产与 Godot 资源命名](05-asset-and-resource-naming.md) | 已确认并落地实施（目录拆分、完整角色后缀与静态守卫） |
| 06 | [UI 表现逻辑、动效与样式装配](06-ui-presentation-and-style-ownership.md) | 已确认并落地实施（`Tile` 主题刷新、`OptionPanel` 分部拆分、空分部清理） |
| 07 | [注释规范](07-comments.md) | 已确认并落地实施（失效注释清理与模板收口） |
| 08 | [代码迁移清单](08-migration-plan.md) | 全部七个批次已完成并通过全量验证 |
| 09 | [运行日志与错误处理](09-logging-and-errors.md) | 已确认并落地实施（`IPipelineBehavior<,>` 追踪、双端过滤日志与退出收尾） |
| 10 | [领域计算与 System 的边界](10-domain-calculation-and-system-boundaries.md) | 已确认并落地实施（`scripts/domain/` 纯算法 + `OperationGate` 串行与回滚） |

## 相关资料

- [CQRS 原子化与业务系统组合研究](../archive/2026-11-26/cqrs-research.md)
- [通用组件审查与重构研究](../archive/2026-11-26/components-research.md)
