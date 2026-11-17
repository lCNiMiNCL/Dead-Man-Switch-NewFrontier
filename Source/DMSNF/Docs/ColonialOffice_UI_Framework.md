# 殖民办公室 UI 框架设计索引

> 状态：前期讨论结论 / 框架基线
> 范围：仅殖民办公室及其 UI，不涉及其他系统改造
> 性质：总目录与开发文档入口；具体设计见子文档
> 分支：`feat/colonial-office-ui-rework`

---

## 1. 文档地图

| 文档 | 内容 |
|---|---|
| [01_Information_Architecture.md](./ColonialOffice_UI_Framework/01_Information_Architecture.md) | 页面层级、导航、URL/历史栈、内容所有权、状态刷新 |
| [02_Relationship_And_Permissions.md](./ColonialOffice_UI_Framework/02_Relationship_And_Permissions.md) | 原版关系机制、三档关系、业务权限矩阵、支援服务与成本规则、VEF 外部服务 |
| [03_Production_Capability_Model.md](./ColonialOffice_UI_Framework/03_Production_Capability_Model.md) | 五类生产方面、工作台/环境判定、基地范围、全派系聚合、CPCB 关系 |
| [04_Home_Page.md](./ColonialOffice_UI_Framework/04_Home_Page.md) | 主页结构、欢迎语、结盟权益概览、公告/FAQ/值班官/跑马灯边界 |
| [05_Development_Page.md](./ColonialOffice_UI_Framework/05_Development_Page.md) | 殖民发展页、五方面状态、基地范围、SpaceProject 摘要与空状态 |
| [06_Business_And_Support_Pages.md](./ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md) | 五个业务页、支援页、成本展示、VEF 外部区域、失败反馈 |
| [07_Copy_Terminology_And_Localization.md](./ColonialOffice_UI_Framework/07_Copy_Terminology_And_Localization.md) | 官方文案语气、术语、动态称谓、中文优先与英文回退 |
| [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) | 验收场景、关系矩阵、生产检测矩阵、回归与退出条件 |
| [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) | 当前实现差异、开放问题、开发前置条件、TODO 衔接建议 |

---

## 2. 框架级决策摘要

### 2.1 页面

- 主页：官方接待、结盟权益概览、公告、FAQ、值班官、跑马灯；
- 殖民发展：五类生产方面的全派系能力状态与路线引导；
- 业务页：资格、物资、任务、采办、支援、VEF 外部雇佣/合同；
- 殖民发展不是第七个与业务页完全等权的普通 Tab。

### 2.2 关系

- 沿用原版派系好感度与敌对 / 中立 / 盟友三档；
- 原版阈值为 `75` 进入盟友、`-75` 进入敌对，回到 `0` 附近退出极端状态；
- 不显示关系文字标签；
- 不显示当前好感度数值；
- 操作层只显示本次准确消耗；
- 低代价业务中立可用；
- 军事增援、火力支援、商贸商队、工人队属于盟友专属支援；
- 中立支援页可见，但 DMSNF 支援服务不可用，且仍显示成本；
- VEF 外部雇佣 / 合同独立处理，沿用 VEF 自身规则，不额外要求盟友。

### 2.3 生产

- 五类方面：原材料获取、基本制造业、医药制造、精密制造业、军火制造；
- CPCB 是能力证明，发展方面是路线引导与全派系汇总；
- 玩家手动纳入基地范围，CPCB 与发展页共用；
- 任一纳入基地满足条件即视为全派系具备；
- 原材料获取从宽判定：存在种植区、水培或采掘设施之一即可；
- 其他四类只看工作台，不额外过滤自然环境；
- 家具不纳入判定；
- 食品、服装、艺术等子分类留待 CPCB 资质细化；
- 不做总体完整度、当前共同目标或具体基地名称展示。

### 2.4 内容所有权

- 主页：结盟权益、公告、FAQ、值班官、跑马灯；
- 发展页：五类生产方面、能力状态、基地范围、SpaceProject 路线；
- 业务页：具体操作、条件、成本、冷却、失败与结果。

---

## 3. 当前状态

- 宏观信息架构已基本稳定；
- 分支 `feat/colonial-office-ui-rework` 已创建；
- 子文档已完成，可作为开发指导稿；
- 未定事项集中在 CPCB 重构、SpaceProject 映射、文案定稿、英文回退和验收细化；
- 下一阶段使用 `Source/DMSNF/Docs/TODO_ColonialOffice.md` 建立任务分解和排期。

---

## 4. 使用顺序

1. 先读本索引；
2. 实现前阅读 `01`、`02`、`03` 确定结构与规则；
3. 页面实现按 `04`、`05`、`06`；
4. 文案按 `07`；
5. 开发完成后按 `08` 验收；
6. 未决事项统一回到 `09` 跟踪，不在执行中临时改变已定框架。
