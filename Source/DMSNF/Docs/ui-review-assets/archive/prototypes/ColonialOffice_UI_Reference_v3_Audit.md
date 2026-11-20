# ColonialOffice UI Reference v3 — Step 0–1 审计

> 状态：待确认（Checkpoint B）
> 日期：2026-11-18
> 范围：ColonialOffice 参考 HTML 前期设计；不涉及 C#、XML、资源修改
> 本文件是工作底稿与覆盖矩阵，不是框架规格，也不是最终视觉验收依据。

---

## 0. 结论摘要

`ColonialOffice_UI_Prototype_v2.html` 已经覆盖了本轮框架的大部分页面和主要状态，适合作为 v3 的结构基础，但还不能直接视为完成稿：

1. **存在框架级结构冲突**：殖民发展页当前使用左右双栏，而 `05_Development_Page.md` §13.2 明确要求单列纵向布局。
2. **支援页未完成渠道与服务映射**：框架 `06` 已定义 Trade / Military / Logistics / External 四渠道与四类 DMSNF 服务，v2 仍显示“渠道归属待补充”。
3. **存在空状态仍可执行的交互**：物资页“草稿为空”但“选择空投坐标”仍启用；采办页“尚未生成货柜”但“精确核验”仍启用。
4. **封锁页存在无出口风险**：敌对封锁页唯一“返回通讯台”按钮是禁用状态，没有恢复或离开路径。
5. **多处原型说明直接进入主内容**：`[待补充]`、检测结构说明、RefreshReason 等原型注释应移到调试区/备注区，不能进入候选视觉界面。
6. **视觉层需要按研究报告收敛**：固定 1280×720 画布、9–10px 微字、铜底暖白字低对比、过多装饰性英文、等权卡片网格等问题仍需在 v3 中处理或标记为 `PROPOSED`。
7. **参考 HTML 的职责必须明确**：v3 只用于设计沟通、结构验证与状态覆盖；DMSNF 最终验收只能使用实际游戏内截图。

---

## 1. 基线记录

### 1.1 仓库与代码基线

| 项 | 值 |
|---|---|
| 仓库 | `D:\Steam\steamapps\common\RimWorld\Mods\The-Deadman-s-Switch-New-Frontier` |
| 当前分支 | `feat/colonial-office-ui-rework` |
| 当前 HEAD | `b9af346` |
| 框架声明的代码基线 | `origin/main` @ `df6efc7` |
| `df6efc7` 是否为 HEAD 祖先 | 是 |
| `df6efc7..HEAD` 的 `Source/DMSNF/ColonialOffice` 代码变更 | 未发现 |
| `df6efc7..HEAD` 的框架/TODO 变更 | 框架 `01`–`10` 为新增，`TODO_ColonialOffice.md` 为修改 |

**判断：** 当前分支的 ColonialOffice 代码仍可按框架声明的 `df6efc7` 基线理解；变化主要集中在框架文档和 TODO。若后续代码基线发生变化，需重新核对 `02`、`03`、`06`、`09`。

### 1.2 工作路径说明

用户给出的研究文档路径为：

```text
D:\Steam\steamapps\common\RimWorld\Mods\The-Deadman-s-Switch-New-Frontier\Source\DMSNF\Docs\UI_Style_Research_LoneTrail_Critique_v1.md
```

实际检索到的位置为：

```text
D:\Steam\steamapps\common\RimWorld\Mods\The-Deadman-s-Switch-New-Frontier\Docs\UI_Style_Research_LoneTrail_Critique_v1.md
D:\Steam\steamapps\common\RimWorld\Mods\The-Deadman-s-Switch-New-Frontier\Docs\ui-review-assets\screenshots.md
D:\Steam\steamapps\common\RimWorld\Mods\The-Deadman-s-Switch-New-Frontier\Docs\ui-review-assets\lonetrail\event_ui_evidence.md
```

本审计使用实际存在的位置；不移动、不复制这些研究文件。后续 TODO 引用时使用仓库相对路径或 `../../../Docs/...` 形式。

### 1.3 关键文件哈希

| 文件 | SHA-256 |
|---|---|
| `Source/DMSNF/Docs/TODO_ColonialOffice.md` | `B3C2E89BE471637B1FAB1017F5D95396A696FFAA9C93BFD6583A9B648D1D8544` |
| `Source/DMSNF/Docs/ColonialOffice_UI_Framework.md` | `60D7FF5380B3B3045577D1B3E74AB7FD528561493DD6E155D20B073F5F2C610A` |
| `Source/DMSNF/Docs/ColonialOffice_UI_Prototype_v2.html` | `48C1EB8634C86A2B96422AB014834CB59B3C76FE10B689B1A1783F304B874084` |
| `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeUIUtility.cs` | `250248D177D2C3053C2F1A1158C778987A9C06C069CA749C9D4822F9AE2CE287` |
| `Docs/UI_Style_Research_LoneTrail_Critique_v1.md` | `CE91EF5BED05A19F994DE201A0F3EC54D3F015C6F9CB03DD536755A2E9405EBF` |
| `Docs/ui-review-assets/screenshots.md` | `72029199BEBB5809FBA2CD8060AE528ECA682BE3D0E9A2F8E710F8171324E0B2` |
| `Docs/ui-review-assets/lonetrail/event_ui_evidence.md` | `E77C07BBD88414CB171ACF93FAE006864DA7F5350DD52CF842743DB4C74EC6D3` |

`ColonialOffice_UI_Prototype_v2.html` 的哈希与主研究报告记录一致，说明当前审计对象与报告审计对象是同一文件。

### 1.4 框架文档哈希

| 文件 | SHA-256 |
|---|---|
| `01_Information_Architecture.md` | `DF77515F9CD66C41EF9E3D12781E1EACC1556CE6D8DA9E89AE7EFD29A0851BAC` |
| `02_Relationship_And_Permissions.md` | `FD0F2C576D6CEDC7951280B19FC2BEA7356260F423095A072B93F240A1FB944A` |
| `03_Production_Capability_Model.md` | `EC66C73C052946B3F4C285D53D02F10D2EF6DB959F88BD0F8837A473C7A87711` |
| `04_Home_Page.md` | `989D0D8AAA481799B8EA77FA9A6344F76D2A83C918C03D418AEEC7C8455ED104` |
| `05_Development_Page.md` | `66E33B202D469B958D0A47D6FD9493B2D0D6464C4B9F814A8A7FF1EBD875DADB` |
| `06_Business_And_Support_Pages.md` | `E088A21BBCC5FA288ED4275B9595B08DBECE1A9E38E5E6AD01450E2C683F8C82` |
| `07_Copy_Terminology_And_Localization.md` | `E15E02C79130F9C16B8525756E5AE7500D620D63B50885DCD00F7B2AA7D52340` |
| `08_Acceptance_And_Test_Plan.md` | `363E90823C493B199FB92EAFE4B630488D190DE9370A9D85647C2C4EAECCFC34` |
| `09_Known_Gaps_And_Open_Questions.md` | `6C85BC06A911E0A0E9EC0E9103EC8E1780B24075339AFA857ACC735265E432F1` |
| `10_Implementation_Contracts.md` | `148A8FC1E037B5BF595E476477BCE001B72D6CD07AB0C64CEA6F3594DCEE72A3` |

### 1.5 Git 工作区状态

当前相关未追踪项包括：

```text
?? Docs/
?? Source/DMSNF/Docs/ColonialOffice_UI_Prototype.html
?? Source/DMSNF/Docs/ColonialOffice_UI_Prototype_v2.html
```

本轮不执行 `git add`、`git commit`、`git reset`、`git clean`，也不移动既有原型文件。

---

## 2. 资料角色与权威层级

| 资料 | 角色 | 在 v3 中的使用方式 |
|---|---|---|
| `ColonialOffice_UI_Framework` `01`–`08`、`10` | 规范性开发规格 | 页面、状态、文案、验收和实现契约的唯一框架依据 |
| `09_Known_Gaps_And_Open_Questions.md` | 差异/开放问题登记 | 只用于登记，不自行猜测解决 |
| `TODO_ColonialOffice.md` | 执行台账 | 记录任务、依赖、状态、验收和后续实现边界 |
| `UI_Style_Research_LoneTrail_Critique_v1.md` | DMSNF 设计目标与问题台账 | 用于设计评审、可读性、层级和状态完整性检查；HTML 具体问题需重新核对 |
| `screenshots.md`、`event_ui_evidence.md` | 外部证据索引/观察记录 | 只用于追溯参考图来源、观察和限制，不进入成品验收 |
| `lonetrail/*.png` | 外部设计语法参考 | 不嵌入 v3，不复制像素，不作为验收目标 |
| `endfield-ui-skill` | 外部设计方法参考 | 只用于提取设计原则、组件语义、动效和检查清单 |
| 新参考 HTML `v3` | 设计沟通/结构验证工具 | 不进入游戏内实现，不作为最终视觉验收证据 |
| DMSNF 实际游戏截图 | 后续验收与回归基线 | 仅在后续实现阶段使用，本轮不产生 |

---

## 3. v2 覆盖矩阵

标记说明：

- ✅ 结构已覆盖；
- ⚠ 部分覆盖或需改造；
- ⬜ 未覆盖；
- ◐ 仅结构占位，不能据此判断业务正确性。

| 框架页面/区域 | 框架依据 | v2 证据 | 覆盖 | 主要差距 |
|---|---|---|---|---|
| URL 栏、历史栈 | `01` §4；`10` §1.3–1.4 | L820–827、L1839–1904 | ⚠ | 有 URL、历史和返回；但 `openAffairs()` 总是跳到 `qualification`，与 `04` §9.4“在合作事务内保留上次子页”存在冲突，需确认 |
| 顶栏、主导航、二级导航 | `01` §2；`10` §1.1–1.2 | L819–874、L1939–1996 | ✅ | 三顶层导航 + 五业务子页已存在；调试/品牌区是否保留需视觉确认 |
| 主页 Landing | `04` §2–§3、§9；`10` §5.1 | L880–1023 | ⚠ | 欢迎、权益、公告、入口、FAQ、值班官、辅助入口均存在；两列卡片网格与研究报告“单主焦点/非等权卡片墙”方向有冲突；大量 `[待补充]` 进入主内容 |
| 殖民发展 | `05` §3、§13 | L1025–1170 | ⚠ | **框架明确要求单列纵向布局**，v2 使用 `dev-layout` 左右双栏（CSS L444）；选中方面详情在右侧，应改为列表下方展开；检测集合说明不应直接暴露为主 UI |
| 资格许可 | `06` §11.1 | L1172–1253 | ◐ | 五档记录、CPCB、申请结构在；档位名称、条件、成本、失败原因、发证流程均为占位 |
| 物资配给 | `06` §11.2 | L1255–1341 | ◐ | 配额、目录、批量、草稿、空投结构在；**草稿为空时“选择空投坐标”仍启用**；目录空状态未建模 |
| 任务承接 | `06` §11.3 | L1343–1397 | ◐ | 委托板空状态、发布禁用存在；委托字段、刷新规则、跳转参数与结果反馈未展开 |
| 特许采办 | `06` §11.4 | L1399–1493 | ◐ | 草案、货柜、核验、结算、违约结构在；**“尚未生成货柜”时“精确核验”仍启用**；业务页结果反馈未建模 |
| 支援服务 | `06` §11.5、§12–13 | L1494–1649 | ⚠ | 四渠道、四服务、成本、状态、VEF 区在；**渠道与服务映射仍写“待补充”**；`当前目标`/`target` 语义与框架“不显示当前共同目标”存在歧义；火力支援成本仍为动态占位 |
| 封锁页 | `02` §4.4；`08` §3.2 | L1651–1669 | ⚠ | 页面存在且导航禁用；**唯一“返回通讯台”按钮为禁用，形成无出口状态**；缺少恢复指引 |
| 基地范围弹窗 | `05` §13.5；`10` §2 | L1680–1703 | ⚠ | 模态结构在；焦点陷阱、背景 inert、保存后的真实状态、地图失效状态均未建模 |
| 调试面板 | `08` §1–9；`TODO_ColonialOffice.md` | L661–816 | ✅ | 覆盖关系、支援态、基地、生产、VEF、公告、成本、Royalty、CPCB、SpaceProject、结果、Locale；但含 `当前目标` 旧语义，且不含“关闭/重置全部状态”的完整流程 |
| 视觉与可读性 | 主研究报告 UI-01–UI-18 | CSS/JS 全文 | ⚠ | 固定 1280×720、9–10px 微字、低对比按钮、装饰性英文、语义色混用、非文本对比不足等问题仍存在 |

---

## 4. 重点发现

### 4.1 框架级或交互正确性发现

#### G-01 殖民发展页双栏冲突（P0）

- 证据：`ColonialOffice_UI_Prototype_v2.html` L444 定义 `.dev-layout` 为两列；`05_Development_Page.md` §13.2 明确“不使用左右双栏；使用单列纵向布局”。
- 处理：v3 改为单列：页面标题 → 范围摘要 → 五方面列表 → 选中方面详情 → CPCB/SpaceProject 摘要；范围管理仍使用模态层。
- 这属于设计参考结构修正，不改 C# 代码。

#### G-02 支援渠道与服务映射未完成（P0）

- 证据：v2 L1540–1542、L1646–1648 仍写“渠道与服务卡片的正式映射待补充”。
- 框架 `06` §11.5 已给出四渠道：
  - Trade：商贸；
  - Military：军事；
  - Logistics：后勤/工人队；
  - External：VEF。
- 可直接建立映射：
  - Trade：商贸商队；
  - Military：军事增援、火力支援；
  - Logistics：舰队工人队；
  - External：VEF 外部雇佣/合同。
- v3 应按渠道过滤服务卡，而不是始终显示全部四张卡。

#### G-03 空状态与可执行动作冲突（P0）

- 物资页：L1319–1325 显示“草稿为空”，但“选择空投坐标”仍为可执行按钮。
- 采办页：L1440–1445 显示“尚未生成货柜”，但“精确核验”仍可执行。
- 处理：v3 必须建立明确 gate：
  - 草稿为空 → 禁用“选择空投坐标”，显示原因与下一步；
  - 未生成货柜 → 禁用“精确核验”，显示原因；
  - 禁用原因和下一步必须在主内容中可见，不只放在调试区。

#### G-04 封锁页无出口（P1）

- 证据：L1667 `<button class="btn" type="button" disabled>返回通讯台</button>`。
- 主研究报告 UI-08 已指出同类问题；框架要求敌对状态封锁正常导航，但没有要求封锁页也不能离开。
- 处理：v3 保留导航/业务禁用，但提供可用的“关闭/返回通讯台”或等价退出路径，并显示恢复条件的正式文案。
- 该按钮是离开面板，不是业务操作，不应被当作敌对状态下的业务入口。

#### G-05 原型说明进入主界面（P1）

v2 主内容中大量出现：

- `[待补充]`；
- `结构占位`；
- `原型缺口注释`；
- RefreshReason / 检测集合 / 动态参数源等实现术语。

处理：

- 正式候选界面不显示内部实现说明；
- 将占位说明移入 v3 的“参考说明/调试区”；
- 主界面只显示玩家可理解的空状态、禁用原因和下一步；
- 未确定文案集中列入 TODO 的待确认清单。

#### G-06 “当前目标”语义不清（P1）

- 证据：v2 调试项 `debugTarget` 与 L1511–1513、L2154–2161 的“当前目标”。
- 框架明确“不保留系统级当前共同目标”，但支援服务确实可能有地图/目标条件。
- 处理：v3 将文案改为“操作目标 / 目标条件”或“本次请求所需目标”，避免与已废弃的“当前共同目标”混淆；调试项按实际操作条件命名。

#### G-07 业务页结果反馈未统一（P1）

- 证据：v2 只有支援页有 `supportResultBox`；资格、物资、任务、采办页没有统一的成功/取消/失败/冷却/派发不完整反馈区。
- 框架 `06` §6 要求所有业务操作覆盖这些状态。
- v3 应增加统一的结果反馈组件，至少在结构上覆盖四类 tone：
  - success；
  - cancel；
  - failure；
  - incomplete / cooldown。

#### G-08 事务子页返回语义需确认（P1）

- 证据：v2 `openAffairs()` 总是 `navigate("qualification")`（L1870–1875）。
- 框架 `10` §1.3 默认进入 `Qualification`；`04` §9.4 又要求“在合作事务内保留上次子页”。
- 处理：这是一个框架文字之间的开放问题。v3 建议默认保留上次 `affairsPage`；在 TODO/`09` 中登记，待确认后再进入实现。

### 4.2 视觉与可读性发现

| 研究报告问题 | v2 证据 | v3 处理建议 |
|---|---|---|
| UI-01 固定 1280×720 画布 | L38、L139–142 | 1280×720 作为游戏视口主展示；外层 HTML 增加响应式检查壳，至少覆盖 1366×768、1450×1000、1920×1080 |
| UI-02 9–10px 微字、正文 12px | 全文大量 `font-size: 9px/10px` | HTML 中按角色放大并标注“仅展示层级，不映射为游戏内 px”；最终以 GameFont 角色为准 |
| UI-03 暖白压铜/危险红低对比 | L218–223 | 不静默改 token；在 v3 中提供 `PROPOSED` 的高对比文本方案，例如深墨字压铜/红，待确认后登记 |
| UI-04 面板等权、缺少主焦点 | L378、L494–495、L611 | 每页只保留一个主任务；减少同级边框和卡片数量；发展页改单列 |
| UI-05 颜色语义混用 | 铜色同时用于主操作、成本、导航、链接 | 明确颜色语义表；一个品牌强调色 + 独立成功/警告/错误/信息状态；保留文字/图标冗余 |
| UI-06 空状态仍可执行 | 见 G-03 | 建立状态 gate 与禁用原因 |
| UI-07 模态焦点不完整 | `openScopeModal()` 只聚焦首控件；无焦点陷阱/背景 inert | v3 增加焦点陷阱模拟、Esc 关闭、关闭后恢复 opener；说明这是 HTML 评审行为，不等于 IMGUI 实现 |
| UI-09 装饰性英文过多 | `WELCOME / 01`、`BENEFITS / OVERVIEW` 等 | 每页最多保留有系统含义的英文代码；中文优先 |
| UI-10 数字排版不统一 | 只有部分 `tabular-nums` | 成本、配额、编号、百分比统一等宽数字、右对齐 |
| UI-11 非文本对比不足 | `--col-border`、面板边界 | 交互控件边界与 hover 状态提高可区分度；作为 `PROPOSED` 视觉项 |
| UI-14 目标尺寸过小 | `url-back`、`info-dot` 18px、checkbox 13px | HTML 评审版放大到可点区域；游戏内按 GameFont/IMGUI 另行验证 |
| UI-17 跑马灯低对比/持续运动 | L310–319、L1673–1677 | 提高对比度；默认静态或提供可暂停展示；不把唯一状态放在跑马灯 |
| UI-18 终端语法与后台骨架不一致 | `cf://` + 普通后台式标题/卡片 | v3 统一为“远征事务终端”语法：URL/命令栏/字段/日志/状态与页面骨架一致 |

### 4.3 仅适用于 HTML / 后续实现时需重写的内容

以下内容在 v3 中可以模拟，但不得被视为 RimWorld IMGUI 实现要求：

- `aria-*`、`role="dialog"`、`inert`、键盘 Tab 循环；
- CSS 响应式断点与安全区；
- CSS `focus-visible`、`clip-path`、`mask`、过渡动画；
- HTML 的 px 字号和间距；
- `min-width` / 固定画布；
- 浏览器原生 checkbox 和 select 行为。

RimWorld 实现时必须重新映射到 `Window`、`DoWindowContents`、`Widgets`、`GUI`、`GameFont`、`Mouse.IsOver`、`Time.realtimeSinceStartup` 等 API。

---

## 5. v3 参考 HTML 的建议范围

### 5.1 文件与形式

| 项 | 建议 |
|---|---|
| 新文件 | `Source/DMSNF/Docs/ColonialOffice_UI_Reference_v3.html` |
| v2 | 保持原样，不覆盖 |
| 形式 | 单文件、内联 CSS/JS、离线可打开 |
| 主视口 | 1280×720 的游戏视口模拟 |
| 外框 | 响应式评审壳，可检查 1366×768、1450×1000、1920×1080 |
| 调试面板 | 保留，但明确标注“REFERENCE HARNESS / 非正式 UI” |
| 参考声明 | 顶部固定显示“设计参考，不是游戏内最终 UI，不作为验收依据” |
| 外部素材 | 不嵌入任何孤星截图、游戏素材或 Endfield 模板代码 |

### 5.2 页面与状态覆盖

v3 至少覆盖：

- 主页：Landing、FAQ、值班官、公告有/无、关系语气；
- 殖民发展：空范围、全部缺失、部分具备、全部具备、方面详情、CPCB 三态、SpaceProject 未映射/已映射摘要；
- 资格许可：五档记录结构、CPCB、成本占位、成功/失败反馈；
- 物资配给：空草稿、非空草稿、目录空/有、选址、取消恢复；
- 任务承接：空委托板、选中委托、发布禁用/可用、刷新；
- 特许采办：草案、签署、货柜、核验、结算、违约/暂停；
- 支援服务：四渠道、四服务映射、成本行、中立/盟友/条件不足/暂停、Royalty 缺失、VEF 可用/缺失/空；
- 封锁页与范围管理弹窗；
- 中文与英文回退；
- 结果反馈：成功/取消/失败/派发不完整/冷却。

### 5.3 追踪与验收属性

v3 中建议加入：

```html
data-reference-only="true"
data-framework-ref="05 §13.2"
data-todo-id="COUI-DEV-01"
```

每个页面/区域至少能追踪到：

- 框架文档及章节；
- TODO 需求 ID；
- 状态来源；
- 是否仅为占位/待确认。

### 5.4 占位规则

- 不确定的业务值只能写 `[待确认: ...]`，不能编造；
- 所有 `[待确认]` 必须集中登记到 v3 调试区或 TODO 待确认清单；
- 候选玩家界面不得直接显示“结构占位”“RefreshReason”“检测集合”等实现术语；
- 研究截图和外部资产不得作为占位图出现在 v3。

---

## 6. 待确认节点 B：v3 范围确认

请确认以下内容后再进入 Step 2（更新 TODO）：

1. 接受本审计的结论和覆盖矩阵；
2. 新文件命名为 `ColonialOffice_UI_Reference_v3.html`，保留 v2 原样；
3. v3 允许修复上文的框架级/交互正确性问题（单列发展页、渠道映射、空状态 gate、封锁页出口、结果反馈）；
4. v3 允许提出视觉修正建议，但必须以 `PROPOSED` 标记，不直接修改 `ColonialOfficeUIUtility.cs` 或现有 token 权威；
5. 接受研究文档实际位于仓库根 `Docs/`，后续 TODO 使用相对路径引用；
6. 确认 `openAffairs()` 的“保留上次子页”与 `10` §1.3 的默认进入规则之间的歧义，先按“保留上次子页”在 v3 中演示，并登记到 TODO 开放问题。

建议默认：

- 如果确认，我将进入 Step 2：更新 `TODO_ColonialOffice.md`，新增 `COUI-REF-01`～`COUI-REF-04`、S0 排期、资料角色说明和参考 HTML 验收定义；
- 在 TODO 更新完成后再次停在 Checkpoint C，等待你确认后再开始写 v3 HTML。

---

## 7. 后续 TODO 修改预览

Step 2 计划在 `TODO_ColonialOffice.md` 中落地：

- 新增任务：
  - `COUI-REF-01`：参考 HTML 结构、页面覆盖与追踪矩阵；
  - `COUI-REF-02`：参考 HTML 产出与状态调试控件；
  - `COUI-REF-03`：参考 HTML 内容、视觉、交互与可访问性自检；
  - `COUI-REF-04`：渲染证据、评审记录与冻结。
- 新增 `1.6 参考 HTML 与设计评审工作流`；
- 更新 `COUI-VISUAL-01`，明确参考 HTML 与游戏内验收分离；
- 更新 S0 准备阶段与依赖关系；
- 增加资料角色表、参考 HTML 完成判据和外部截图禁用规则；
- 将本审计发现登记为 v3 输入或开放问题。
