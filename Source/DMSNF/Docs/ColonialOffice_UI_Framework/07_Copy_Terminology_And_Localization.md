# 07 · 文案、术语与本地化指导

> 文档版本：v1.1｜最后更新：2026-11-17｜代码基线：`e61c590`（2026-12-18 迁移后；原设计基线 `df6efc7`）

> 上级索引：[ColonialOffice_UI_Framework.md](../ColonialOffice_UI_Framework.md)
> 范围：殖民办公室 UI 文案与中文优先本地化
> 状态：开发规格（文案可润色，Key 与状态不可省略）
> 实现契约：[10_Implementation_Contracts.md](./10_Implementation_Contracts.md)

## 1. 文案总基调

殖民办公室是对各派系及其领导人的官方门户，不是教程、任务日志或角色私聊。

文案要求：

- 正式、克制、程序化；
- 使用官方公文式表达；
- 不使用命令式口吻；
- 不使用“你要提高我的好感度”这种直白表达；
- 可以亲切，但亲切程度服务于关系氛围，不改变官方身份；
- 不直接显示“敌对 / 中立 / 盟友”标签；
- 不直接显示当前好感度数值；
- 只显示本次操作的具体消耗。

## 2. 称谓与术语

| 概念 | 统一表达 | 说明 |
|---|---|---|
| 玩家及其本地社会 | 合作方 / 合作者 | 不使用“原住民”等称呼 |
| 玩家当前地图单位 | 基地 | 不显示具体定居点名称 |
| 舰队派驻机构 | 殖民办公室 | 不使用普通“商店”或“任务板”口吻 |
| 舰队 | 殖民舰队 | 对合作方而言是长期合作者 |
| 关系资源 | 好感度 | 只在操作层或技术说明中使用 |
| 深关系 | 结盟 / 盟友 | 不在 UI 中作为文字标签直接展示 |
| 配额资源 | 配额点数 | 保持既有名称 |
| Royalty 资源 | 军事支援点数 | 保持 DMS 既有名称 |
| 具体支援行为 | 军事增援 / 火力支援 / 商贸商队 / 舰队工人队 | 与“军事支援点数”区分 |
| 外部系统服务 | 外部雇佣 / 合同 | 独立于 DMSNF 支援服务 |

## 3. 关系语气的表达

### 3.1 敌对状态

- 正式、克制、程序化；
- 不进行辱骂式表达；
- 可以表现为联络受限、合作议程暂停、访问权限关闭；
- 不出现“敌对”标签；
- 不出现当前好感度数值。

### 3.2 中立状态

- 正式、礼貌；
- 欢迎语可较标准、保守；
- 以“贵方”“合作方代表”称呼；
- 不暗示已经存在深度结盟；
- 不出现“中立”标签。

### 3.3 盟友状态

- 正式但更亲切；
- 可提及共同成果、长期协作、共同建设；
- 不夸大、不使用过度感情化语气；
- 不出现“盟友”标签；
- 不显示当前好感度。

## 4. 关系状态变化的表现

关系状态不应通过标签表达，通过以下信号：

1. 欢迎语和介绍语的变化；
2. 官方公告的主题和措辞；
3. 当前合作议程内容的变化；
4. 支援服务是否可用；
5. 业务页的正式条件说明。

不得使用：

- “当前关系：盟友”；
- “友好度：78”；
- “请完成任务提高好感度”；
- 只靠颜色表达关系状态。

## 5. 成本文案

### 5.1 好感度

正确格式示例：

- `舰队关系影响：−25`
- `好感度消耗：−15`

要求：

- 只在操作层出现；
- 只显示本次准确数值；
- 不显示当前总量；
- 不使用“较高代价”“少量好感”之类模糊表述；
- 不放在欢迎语、公告或叙事段落中。

### 5.2 配额

- `配额点数：−256`
- `配额点数：−1024`

### 5.3 军事支援点数

- 保持 `军事支援点数` 名称；
- 与具体支援服务区分；
- 不将其改名为“荣誉点”以外的其他系统名称。

### 5.4 VEF 外部雇佣

- 由 VEF 页面显示白银、期限和风险；
- 不将 VEF 外部雇佣描述为“结盟权益”。

## 6. 动态称谓与占位符

欢迎语应允许动态插入：

- 派系名称；
- 领导人头衔；
- 其他官方称谓。

回退规则：

- 领导人不可用时使用“贵方代表”；
- 派系名称不可用时使用通用正式称谓；
- 不使用玩家角色个人姓名替代派系代表；
- 动态插入后的文本必须保持中文通顺。

## 7. 页面级文案边界

| 页面 | 文案重点 | 禁止内容 |
|---|---|---|
| 主页 | 官方接待、公告、权益概览、FAQ、值班官 | 关系标签、当前好感度、具体成本、发展方面 |
| 产业概况页 | 五类方面、能力状态、基地范围、路线摘要 | 欢迎语、权益清单、具体业务成本、关系标签 |
| 业务页 | 条件、成本、冷却、失败反馈 | 官方叙事、发展总览、方面能力总览 |

## 8. 中文优先与英文回退

当前阶段：

- 简体中文优先；
- 不进行完整英文本地化；
- 不要求双语键值完全同步；
- 英文动态语法暂不作为当前验收项。

最低回退要求：

- 英文语言环境下不能显示原始 Key；
- 不能显示空白；
- 采用中文回退，并记录为已知限制；
- 不得为了叙事而丢弃操作层准确数值。

未来英文本地化时，需要重新处理：

- 官方公文语气；
- 动态派系名和领导人头衔；
- 关系语气变化；
- 成本单位和排列；
- 长文本换行和布局。

## 9. 长文案与可读性

- 办公室固定初始尺寸为 1280×720；
- 使用内置 `GameFont`；
- 欢迎语和公告必须设置长度预算；
- 支持必要换行；
- 避免长段落在窄列中挤压；
- 优先使用短句和明确层级；
- 不用大量修饰词代替信息；
- 动态头衔和派系名插入时必须检查换行。

## 10. 文案禁用清单

- 不显示“敌对 / 中立 / 盟友”标签；
- 不显示当前好感度数值；
- 不出现“提高我的好感度”等命令式表达；
- 不把跑马灯改成教程；
- 不把 FAQ 当动态状态面板；
- 不承诺未实装内容；
- 不在叙事中展示具体配额/好感度成本；
- 不在业务页写长篇世界观背景。

## 11. 验收标准

- [ ] 不出现关系标签；
- [ ] 不出现当前好感度数值；
- [ ] 所有好感度消耗在操作层显示准确数值；
- [ ] 不出现“提升好感度”命令式文案；
- [ ] 欢迎语、公告、业务页术语一致；
- [ ] “合作方 / 合作者”“基地”“军事支援点数”等名称统一；
- [ ] 动态派系名、领导人头衔和回退逻辑可正常工作；
- [ ] 中文长文案在 1280×720 下可读；
- [ ] 英文环境不显示原始 Key 或空白；
- [ ] 主页、发展页、业务页的文案职责不互相越界。


---

## 12. 可实现的文案 Key 表

### 12.1 导航与页面标题

| Key | 中文初稿 |
|---|---|
| `DMSNF_ColonialOffice_Nav_Home` | 主页 |
| `DMSNF_ColonialOffice_Nav_Development` | 产业概况 |
| `DMSNF_ColonialOffice_Nav_Affairs` | 合作事务 |
| `DMSNF_ColonialOffice_Nav_QualificationLicense` | 资格许可 |
| `DMSNF_ColonialOffice_Nav_MaterialAllocation` | 物资配给 |
| `DMSNF_ColonialOffice_Nav_TaskUndertaking` | 任务承接 |
| `DMSNF_ColonialOffice_Nav_PeriodicProcurement` | 特许采办 |
| `DMSNF_ColonialOffice_Nav_FleetSupport` | 支援服务 |
| `DMSNF_ColonialOffice_Development_Title` | 产业概况 |
| `DMSNF_ColonialOffice_Home_Title` | 殖民办公室 |

### 12.2 主页欢迎语

| Key | 中文初稿 | 使用条件 |
|---|---|---|
| `DMSNF_ColonialOffice_Home_Welcome_Neutral` | 殖民办公室谨向{0}的{1}致意。当前双方合作事务按既定框架办理。 | 中立 |
| `DMSNF_ColonialOffice_Home_Welcome_Ally` | 殖民办公室谨向{0}的{1}致意。感谢贵方长期协作，双方共同建设事务仍按既定框架推进。 | 盟友 |
| `DMSNF_ColonialOffice_Home_Welcome_Fallback` | 殖民办公室谨向贵方代表致意。当前合作事务按既定框架办理。 | 派系名/头衔不可用 |

动态参数：

- `{0}` = 派系名称；
- `{1}` = 领导人头衔；
- 任一缺失时使用 `Home_Welcome_Fallback`；
- 不显示“敌对 / 中立 / 盟友”标签；
- 不显示好感度数值。

### 12.3 主页权益概览

| Key | 中文初稿 |
|---|---|
| `DMSNF_ColonialOffice_Home_Benefits_Title` | 合作权益概览 |
| `DMSNF_ColonialOffice_Home_Benefits_Qualification` | 资格与发展 |
| `DMSNF_ColonialOffice_Home_Benefits_Materiel` | 物资与采办 |
| `DMSNF_ColonialOffice_Home_Benefits_Tasks` | 任务与协作 |
| `DMSNF_ColonialOffice_Home_Benefits_Support` | 舰队支援 |

规则：

- 不展示 VEF 外部雇佣为结盟权益；
- 不展示具体成本；
- 不展示当前可用性标签；
- 不展示当前好感度。

### 12.4 主页公告与入口

| Key | 中文初稿 |
|---|---|
| `DMSNF_ColonialOffice_Home_Notice_Title` | 官方公告 |
| `DMSNF_ColonialOffice_Home_Notice_Fallback` | 暂无新的官方公告。 |
| `DMSNF_ColonialOffice_Home_DevelopmentCta` | 查看产业概况 |
| `DMSNF_ColonialOffice_Home_AffairsCta` | 办理合作事务 |

主页公告来源：

- 优先复用现有 `NewsEntryDef` / `ColonialOfficeMarqueeText` 新闻池；
- 只选择当前关系分类的一条；
- 没有合适条目时使用 `Home_Notice_Fallback`。

### 12.5 产业概况页

| Key | 中文初稿 |
|---|---|
| `DMSNF_ColonialOffice_Development_ScopeSummary` | 能力判定基于当前纳入派系的基地范围。 |
| `DMSNF_ColonialOffice_Development_ManageScope` | 管理基地范围 |
| `DMSNF_ColonialOffice_Development_Status_Available` | 具备 |
| `DMSNF_ColonialOffice_Development_Status_Missing` | 未具备 |
| `DMSNF_ColonialOffice_Development_Reason_NoScope` | 尚未纳入派系基地范围 |
| `DMSNF_ColonialOffice_Development_Reason_MissingFacility` | 缺少相应生产设施或种植区 |
| `DMSNF_ColonialOffice_Development_Cpcb_Qualified` | 能力证明：已取得 |
| `DMSNF_ColonialOffice_Development_Cpcb_NotQualified` | 能力证明：未取得 |
| `DMSNF_ColonialOffice_Development_Cpcb_Unmapped` | 能力证明：暂无对应资格 |
| `DMSNF_ColonialOffice_Development_Aspect_RawMaterials` | 原材料获取 |
| `DMSNF_ColonialOffice_Development_Aspect_BasicManufacturing` | 基本制造业 |
| `DMSNF_ColonialOffice_Development_Aspect_Pharmaceutical` | 医药制造 |
| `DMSNF_ColonialOffice_Development_Aspect_PrecisionManufacturing` | 精密制造业 |
| `DMSNF_ColonialOffice_Development_Aspect_ArmsManufacturing` | 军火制造 |

### 12.6 基地范围

| Key | 中文初稿 |
|---|---|
| `DMSNF_ColonialOffice_Scope_Title` | 派系基地范围 |
| `DMSNF_ColonialOffice_Scope_Description` | 选择纳入派系能力评定的基地。CPCB 评定与产业概况共用此范围。 |
| `DMSNF_ColonialOffice_Scope_Empty` | 尚未纳入任何基地。 |
| `DMSNF_ColonialOffice_Scope_Primary` | 主要基地 |
| `DMSNF_ColonialOffice_Scope_Annex` | 附加基地 |

### 12.7 支援成本与状态

| Key | 中文初稿 |
|---|---|
| `DMSNF_ColonialOffice_Support_Cost_Goodwill` | 舰队关系影响：−{0} |
| `DMSNF_ColonialOffice_Support_Cost_Quota` | 配额点数：−{0} |
| `DMSNF_ColonialOffice_Support_Cost_MilitaryPoints` | 军事支援点数：−{0} |
| `DMSNF_ColonialOffice_Support_Cost_Silver` | 白银：{0} |
| `DMSNF_ColonialOffice_Support_Unavailable_Relationship` | 当前合作范围暂不包含该项支援。 |
| `DMSNF_ColonialOffice_Support_Unavailable_Condition` | 当前条件尚未满足。 |
| `DMSNF_ColonialOffice_Support_Suspended` | 合作事务暂停中。 |
| `DMSNF_ColonialOffice_Support_Result_NoCharge` | 本次请求未扣除资源。 |
| `DMSNF_ColonialOffice_Support_Result_Charged` | 本次请求已扣除资源。 |
| `DMSNF_ColonialOffice_Support_Result_Partial` | 本次支援未能完全确认，已保留/扣除的资源见明细。 |

### 12.8 外部雇佣 / 合同

| Key | 中文初稿 |
|---|---|
| `DMSNF_ColonialOffice_External_Title` | 外部雇佣 / 合同 |
| `DMSNF_ColonialOffice_External_Unavailable` | 当前未启用外部雇佣系统。 |
| `DMSNF_ColonialOffice_External_Empty` | 当前没有可用的外部雇佣项目。 |

外部雇佣的具体价格、期限、风险由 VEF 页面显示，不在 DMSNF 文案中重复。

---

## 13. 英文回退最终规则

- 文字语言默认简体中文；
- 新增殖民办公室文案不要求完整英文翻译；
- 英文环境缺少对应键时，使用中文回退；
- 不得显示原始 Key；
- 不得显示空白；
- 现有英文键可保持原样，不强制与中文逐句同步；
- 英文回退视为已知限制，记录在 `09`；
- 未来英文本地化需重新处理官方语气、动态头衔、成本行和长文本布局。

验收标准：

- [ ] 中文环境所有新增 Key 有中文文本；
- [ ] 英文环境新增 Key 显示中文回退，而不是原始 Key 或空白；
- [ ] 不要求英文版逐句与中文一致；
- [ ] 成本行、关系状态和禁用说明在回退后仍然可理解。

---

## 14. 文案长度与动态参数

- 欢迎语最多 2 行中文，目标 40–90 个汉字；
- 主页公告最多 2 行，目标 40–100 个汉字；
- 支援不可用说明最多 1 行，目标不超过 40 个汉字；
- 成本行最多 1 行；
- 派系名称过长时允许换行，但不能挤压页面导航；
- 动态参数不得改变成本格式；
- 所有成本数字使用实际结算值，不使用中文数字或“较高”。

动态参数约定：

- `{0}` = 派系名称或当前上下文的第一个参数；
- `{1}` = 领导人头衔或第二个参数；
- 成本 Key 的 `{0}` = 数额；
- 白银 Key 的 `{0}` = 数额；
- 具体 Key 的参数顺序在实现时固定，不得在不同页面交换。
