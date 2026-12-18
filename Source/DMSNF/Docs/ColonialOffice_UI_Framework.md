# 殖民办公室 UI 框架设计索引

> 文档版本：v1.1
> 最后更新：2026-11-18
> 文档状态：可交接开发规格（未定项集中在 `09`）
> 范围：仅殖民办公室及其 UI，不涉及其他系统改造
> 基线分支：`feat/colonial-office-ui-rework`
> 代码基线：`origin/main` @ `df6efc7`
> 说明：本索引是总目录；实现前必须同时阅读 `01`、`02`、`03`、`10`。

---

## 1. 交接必读

### 1.1 代码与现有文档入口

实现殖民办公室 UI 时，除本目录外还必须阅读：

- `Source/DMSNF/Docs/ColonialOffice.md`：当前实现、页面结构、业务数据、性能和已知限制；
- `Source/DMSNF/Docs/DMSNF_ColonialOffice_Frontend_DevGuide.md`：当前前端实现说明；仅用于定位旧代码，不作为视觉验收规范；
- `Source/DMSNF/Docs/ColonialOffice_UI_Rework_TODO.md`：任务表、三风格强制基线与现有验收项；其中 §1.0.1 是三风格分层的唯一权威口径；
- `Source/DMSNF/Docs/ColonialOffice_UI_Swiss_Design_Reference.md`：瑞士国际主义结构规则、海报图例与 IMGUI 转化规则；必须与 TODO §1.0.1 配套使用；
- `Source/DMSNF/ColonialOffice/`：当前 C# 实现；
- `1.7/Defs/ColonialOffice/`：当前 Def 数据；
- `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`：当前文案键。

### 1.2 当前基线

- 当前代码基线是 `origin/main` @ `df6efc7`；
- 本文档集所在分支是 `feat/colonial-office-ui-rework`；
- 文档更新日期：2026-11-17；
- 如果代码基线发生变化，重新核对 `02`、`03`、`06`、`09` 中的当前实现差异。

### 1.3 文档状态标记

- **开发规格**：可直接据此设计和实现；视觉规则以 `ColonialOffice_UI_Rework_TODO.md` §1.0.1 的三风格分层为最高约束；
- **现状说明**：只用于定位当前代码，不得作为新视觉规则的依据；
- **开发规格（CPCB 映射后置）**：结构已定，具体 CPCB 映射可在重构阶段补充，不阻塞页面骨架；
- **开发规格（文案可润色）**：结构、Key 和状态已定，中文措辞可后续润色；
- **开放问题**：不得自行猜测，需记录到 `09` 后由负责人决定。

---

## 2. 文档地图

| 文档 | 状态 | 内容 |
|---|---|---|
| [01_Information_Architecture.md](./ColonialOffice_UI_Framework/01_Information_Architecture.md) | 开发规格 | 页面层级、导航、URL/历史栈、内容所有权、状态刷新 |
| [02_Relationship_And_Permissions.md](./ColonialOffice_UI_Framework/02_Relationship_And_Permissions.md) | 开发规格 | 原版关系机制、三档关系、业务权限矩阵、支援服务与成本规则、VEF 外部服务 |
| [03_Production_Capability_Model.md](./ColonialOffice_UI_Framework/03_Production_Capability_Model.md) | 开发规格（CPCB 映射后置） | 五类生产方面、检测对象、工作台/种植区规则、全派系聚合 |
| [04_Home_Page.md](./ColonialOffice_UI_Framework/04_Home_Page.md) | 开发规格（文案可润色） | 主页区域、欢迎语、权益概览、公告/FAQ/值班官/跑马灯边界 |
| [05_Development_Page.md](./ColonialOffice_UI_Framework/05_Development_Page.md) | 开发规格（CPCB 映射后置） | 殖民发展页布局、五方面状态、基地范围、SpaceProject 摘要 |
| [06_Business_And_Support_Pages.md](./ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md) | 开发规格 | 五个业务页、支援页、成本行、禁用态、失败反馈、VEF 外部区域 |
| [07_Copy_Terminology_And_Localization.md](./ColonialOffice_UI_Framework/07_Copy_Terminology_And_Localization.md) | 开发规格（文案可润色） | 中文文案模板、Key 命名、术语、动态称谓、英文回退 |
| [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) | 开发规格 | 验收场景、测试数据、预期结果、回归与退出条件 |
| [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) | 仅参考（开放问题登记） | 当前实现差异、开放问题、优先级、TODO 衔接 |
| [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) | 开发规格 | 页面 ID、导航状态、范围快照、生产检测、服务状态、需求 ID |

**可开发与仅参考区分：**

- `01`、`02`、`03`、`04`、`05`、`06`、`07`、`08`、`10`：可作为开发规格直接使用；
- `09`：仅作为差异/开放问题参考，不能替代 TODO 表或实现规格；
- `03`、`05`：CPCB / SpaceProject 映射后置，但页面骨架和接口可先实现；
- `04`、`07`：文案可润色，但 Key、状态和结构不得省略。

---

## 3. 已最终确定的结构

### 3.1 一级页面

- **主页**；
- **殖民发展**；
- **合作事务**。

「合作事务」内部再分：

- 资格许可；
- 物资配给；
- 任务承接；
- 特许采办；
- 支援服务。

不再保留“七个完全等权 Tab”的方案，也不再保留“主页下的发展子页”方案。最终结构以 `01` 和 `10` 为准。

### 3.2 关系

- 使用原版派系好感度与关系类型；
- 原版阈值：`75` 进入盟友、`-75` 进入敌对、回到 `0` 退出极端状态；
- 不显示关系文字标签；
- 不显示当前好感度总量；
- 操作层只显示本次准确消耗；
- 低代价业务中立可用；
- DMSNF 军事增援、火力支援、商贸商队、舰队工人队属于盟友专属支援；
- 中立支援页可见，但 DMSNF 支援服务不可用且显示成本；
- VEF 外部雇佣 / 合同独立处理，沿用 VEF 自身规则，不额外要求盟友。

### 3.3 生产

- 五类方面：原材料获取、基本制造业、医药制造、精密制造业、军火制造；
- CPCB 是能力证明，发展方面是路线引导与全派系汇总；
- 玩家手动纳入基地范围，CPCB 与发展页共用；
- 任一纳入基地满足条件即视为全派系具备；
- 原材料获取：存在玩家种植区、水培设施或采掘设施之一即具备；
- 其他四类只看工作台，不额外过滤自然环境；
- 家具不纳入判定；
- 食品、服装、艺术暂归基本制造业，具体子分类和 CPCB 映射后置；
- 不做总体完整度、当前共同目标和具体基地名称展示。

### 3.4 内容所有权

- **主页**：欢迎语、结盟权益概览、公告、FAQ、值班官、跑马灯；
- **殖民发展**：五类生产方面、全派系能力状态、基地范围说明、SpaceProject 路线摘要；
- **合作事务/业务页**：资格、物资、任务、采办、支援的具体操作、条件、成本、冷却、失败与结果。

VEF 外部雇佣 / 合同属于业务页中的独立外部区域，不进入主页结盟权益概览。

---

## 4. 交接与使用顺序

1. 先读本索引；
2. 实现前阅读 `01`、`02`、`03`、`10`；
3. 页面实现按 `04`、`05`、`06`；
4. 文案实现按 `07`；
5. 开发完成后按 `08` 验收；
6. 未决事项记录到 `09`，不得在实现中临时更改已定框架；
7. 任务拆分和优先级使用 `ColonialOffice_UI_Rework_TODO.md`，本目录不直接维护排期。

---

## 5. 开发前检查

- [ ] 代码基线仍为 `df6efc7` 或已按新基线核对差异；
- [ ] 当前分支仍为 `feat/colonial-office-ui-rework` 或已同步到最新主干；
- [ ] 已阅读 `ColonialOffice.md` 与 `DMSNF_ColonialOffice_Frontend_DevGuide.md`；
- [ ] 已确认 `01` 的最终导航结构，不再存在备选方案；
- [ ] 已确认 `03` 的检测对象和 `10` 的实现契约；
- [ ] 文案 Key 与中文模板已按 `07` 建立；
- [ ] 验收场景已按 `08` 建立测试数据和预期结果。
