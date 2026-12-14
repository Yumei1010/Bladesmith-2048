# 架构讨论清单

更新日期：2026-12-14。

本清单组织待讨论议题与顺序。用户确定总体方向，助手推导细节、说明取舍并更新记录。

迁移准备已记录于 [代码迁移清单](08-migration-plan.md)。本页维护待讨论问题及其顺序，不重复维护实现状态。

## 1 讨论入口

先阅读 [已确认方向汇总](README.md#已确认方向汇总)，再按下表收敛尚未确定的执行契约。

[四个实际项目的研究](../archive/2026-12-11/project-architecture-study.md) 提供具体调用链。后续讨论围绕状态归属、完成条件、执行与失败边界展开，并给出验收场景。

2026-12-14 全部 9 篇核心规范（`01`–`07`、`09`、`10`）与下表 6 项优先议题均已收敛确认，正式进入 [代码迁移清单](08-migration-plan.md) 实施阶段；第 3 节后续工程主题在对应功能进入设计阶段时展开。

## 2 优先讨论主题（已全部收敛）

| 顺序 | 主题 | 状态与确认结论 | 具体场景 |
| --- | --- | --- | --- |
| 1 | System 的定位与拆分 | **已确认（2026-12-14）**，见 [主题 10](10-domain-calculation-and-system-boundaries.md)：纯算法去 `System` 后缀独立实现、不可变缓存、Utility 参数传入、Gate 持有非业务执行态 | 移动流程复用几何、合并与生成算法 |
| 2 | Command 与 Query 的执行契约 | **已确认（2026-12-14）**，见 [主题 02](02-command-query-granularity.md)：三层消息边界、准入归 System、`Applied`/`NoChange`/`Rejected`/`Canceled`/`Failed` 结果语义 | 移动被挡或环境拒绝时的统一结果 |
| 3 | 事件契约与视图首次展示 | **已确认（2026-12-14）**，见 [主题 01](01-ui-event-cqrs.md)：完整快照优先、`ImmutableArray<T>` 不可变载荷、首次快照命令与就绪事件、`pageSessionId`/`requestId`/`stateVersion` 严格分工、统一轻量请求结果事件（方案 A） | 页面打开时取得初始数据，期间又收到新变化 |
| 4 | 并发、取消与失败恢复 | **已确认（2026-12-14）**，见 [主题 10](10-domain-calculation-and-system-boundaries.md)：`ChessboardOperationGate` 串行排队、`AsyncLocal` 防自锁、禁重入顶层入口、写前 `ChessboardMemento` 自动回滚、提交期不可打断 | 玩家连续移动，同时从控制台重开或切规则 |
| 5 | 依赖装配、初始化与释放 | **已确认（2026-12-14）**，见 [主题 01](01-ui-event-cqrs.md) / [主题 09](09-logging-and-errors.md)：架构就绪后再订阅发快照、初始化中途退出与 `.Events.cs` 主线程投递三条件防呆、UI 三级初始化失败策略、退出先收尾后 Flush/Dispose | 页面初始化尚未完成就退出，旧回调迟到 |
| 6 | 状态机与通用组件的架构位置 | **已确认（2026-12-14）**，见 [主题 06](06-ui-presentation-and-style-ownership.md)：应用状态机 / 玩法 Model+System / 页面与组件局部动效三层归属；棋盘动画期单槽输入预缓存（重置立即打断清空）；展示导航走命令/事件（方案 A） | 移动逻辑已完成而动画仍在播放，何时接收下一次输入 |

上述六项构成完整的运行时职责闭环，实施与验收按 [代码迁移清单](08-migration-plan.md) 推进。

## 3 后续工程主题

| 主题 | 需要明确的问题 |
| --- | --- |
| 配置、Utility 与运行时状态 | 配方和规则定义、当前生效规则、玩家设置、计算缓存各归哪里；哪些内容允许运行时修改 |
| 保存、加载与可复现性 | 哪些是存档事实，哪些能重建；如何恢复多 Model 状态；随机源与输入顺序如何参与重现；数据版本如何迁移 |
| 测试与规范检查 | 哪些规则交给 `.editorconfig`、分析器和仓库守卫，哪些验证真实 CQRS 闭环；托管测试与 Godot 原生测试分别覆盖什么 |

这些主题在对应功能进入设计阶段时展开。

## 4 已有规范收敛状态

截至 2026-12-14，全部 9 篇规范（[01](01-ui-event-cqrs.md)、[02](02-command-query-granularity.md)、[03](03-naming-and-formatting.md)、[04](04-model-responsibility-and-boundaries.md)、[05](05-asset-and-resource-naming.md)、[06](06-ui-presentation-and-style-ownership.md)、[07](07-comments.md)、[09](09-logging-and-errors.md)、[10](10-domain-calculation-and-system-boundaries.md)）均已收敛为已确认规范，无待决草案；全部实施项与验收标准转入 [代码迁移清单](08-migration-plan.md)。
