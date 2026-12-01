# 架构规范

本目录逐项记录项目架构讨论中确认的规范，并保留尚待讨论的问题，供后续开发和代码审阅使用。

## 记录约定

- 每个主题使用一份 Markdown 文档，按讨论顺序编号。
- 文档明确区分「已确认规范」与「待讨论事项」；讨论中的建议不自动成为约束。
- 用户提出总体方向，助手负责推导细节约束、提出建议并说明取舍；需要讨论的关键决策集中列出。
- 后续讨论直接更新对应主题的正文，并在讨论记录中注明日期和结论。
- 规范的确认与代码的迁移分别记录；文档存在不表示现有实现已全部符合规范。
- 研究文档用于提供证据和背景，不直接替代本目录中已经确认的规范。

## 主题索引

后续议题与建议顺序见 [架构讨论清单](discussion-roadmap.md)。

| 编号 | 主题 | 状态 |
| --- | --- | --- |
| 01 | [UI 事件更新与 CQRS 交互链路](01-ui-event-cqrs.md) | 核心链路已确认，细节建议稿已补充 |
| 02 | [Command 与 Query 的原子化和组合](02-command-query-granularity.md) | 高度原子化与组合优先的方向已确认，边界建议待讨论 |
| 03 | [命名与缩进规范](03-naming-and-formatting.md) | 已核对现状并提出建议稿，待讨论 |
| 04 | [Model 的定位与拆分](04-model-responsibility-and-boundaries.md) | 已核对当前模型，职责与拆分建议待讨论 |
| 05 | [素材资产与 Godot 资源命名](05-asset-and-resource-naming.md) | 已核对素材及 Theme 等资源，命名建议待讨论 |
| 06 | [UI 表现逻辑、动效与样式装配](06-ui-presentation-and-style-ownership.md) | 页面与组件职责、样式装配和初始化建议待讨论 |

## 相关资料

- [CQRS 原子化与业务系统组合研究](../research/cqrs-composition/README.md)
- [通用组件审查与重构研究](../research/components/README.md)
