# TODO - ColonialOffice

> **分支 WIP 计划**（2026-12-18 迁移自 `TODO_ColonialOffice.md` 的分支版本）：COUI 任务的详细规格、历史与暂停记录；主线当前任务状态以 [TODO_ColonialOffice.md](./TODO_ColonialOffice.md) 为准。

> 最后更新：2026-11-23
> **状态：⏸ 暂停（2026-11-23 起）。恢复前先读 [ColonialOffice_Pause_2026-11-23.md](./ColonialOffice_Pause_2026-11-23.md) 的「恢复条件」。暂停期间本文所有未完成项不排期。**
> 当前分支：`feat/colonial-office-ui-rework`（实际分支名；未使用 `docs/colonial-office-ui-framework`）
> 代码基线：`origin/main` @ `df6efc7`
> 文档基线：`b9af346`（`docs(colonial-office): add visual baseline to UI rework TODO`）
> 当前阶段：前端重构准备阶段；文档冻结结束，前端 UI 可增量实现；后端业务逻辑可暂缓。
> 本轮目标：以现有源码 UI 为唯一基座，前端优先完成导航、页面、视觉、文案与空状态；不新建平行窗口或页面框架，不保留玩家可见的占位字符、调试说明和临时文本。

---

## 0. 使用口径

### 0.1 状态与优先级

| 标记 | 含义 |
|---|---|
| ⬜ 待办 | 尚未开始 |
| 🔵 进行中 | 已开始，尚未完成 |
| 🟡 待验证 | 已实现或已有结论，尚待实机/回归验证 |
| ✅ 已完成 | 已实现并通过约定的验收 |
| ⚪ 已废弃 | 被新设计取代，不再执行 |
| ⏸ 暂缓 | 保留但不进入当前排期，需重新确认 |

优先级沿用 T0～T3：

- **T0**：阻塞架构、集成或发布门槛，必须先完成；
- **T1**：本轮核心交付；
- **T2**：条件性集成或收尾项；
- **T3**：长期/可选改善，不阻塞本轮。

### 0.2 文档与实现口径

1. 2026-11 UI 重构以 `ColonialOffice_UI_Framework.md` 及其 `01`～`10` 子文档为实现规格；其中 `01`、`02`、`03`、`10` 为实现前必读。
2. `ColonialOffice.md` 与 `DMSNF_ColonialOffice_Frontend_DevGuide.md` 描述当前实现与现有视觉基线；视觉继承的强制口径以 §1.0 和 `COUI-VISUAL-01` 为准。若它们与新框架冲突，以新框架为准；现有实现细节仍用于定位代码、评估兼容和回归。
3. `09_Known_Gaps_And_Open_Questions.md` 只登记差异和开放问题，不替代本 TODO。未决内容不得在实现中临时猜测。
4. 历史 `✅` 表示当时验收通过，不代表 2026-11 新框架已经实现。旧壳层/旧页面在新框架下仍需重构或回归。
5. 文档冻结阶段结束；自本轮起允许并优先修改前端 UI 源码与本地化 Key。后端业务逻辑除前端契约所必需外暂缓，不得以“等后端完成”阻塞前端结构、视觉和文案工作。
6. 所有实现必须基于现有源码 UI；具体强制口径见 §0.4。

### 0.3 本轮状态清理结论

- `EN-001` 原为 `✅`，但仍放在“待办”小节；现已移入“已完成/已验证历史”。其“中英键数完全一致”是 2026-08 的历史验收口径；2026-11 按 `07` 采用“中文优先 + 英文中文回退”，不再要求全量英文同步。
- `CO-010`～`CO-018` 仍保留为 2026-09 审计后的已修复历史；本轮不重新开启。
- `CO-001`、`CO-003`、`CO-004` 的业务闭环历史保留；其中旧六 Tab 壳层与旧页面布局由本轮 `COUI-NAV-01`～`COUI-DEV-01` 覆盖。
- `CO-008` 旧条目与旧 `GAP-03` 编号已与新框架发生歧义，且新框架未定义其四个 TipCard 场景；现转为“暂缓/待复核”，不进入 COUI 排期。
- 当前“待办”不再混放已完成项；活动工作统一归入第 1 章 COUI 任务。

### 0.4 现有源码重构与最终版口径（强制）

1. **现有源码是唯一基座**：所有改动优先落在现有 `Dialog_DMSColonialOffice`、`IColonialOfficePage`、`Page_*`、`ColonialOfficeUIUtility`、`Dialog_DMSColonialOfficeColonyScope` 与现有 Keyed 文本上；不得另建第二套窗口、导航、色板、页面壳或“新版/旧版”双轨界面。
2. **根窗口与页面契约**：`Dialog_DMSColonialOffice` 是唯一根窗口；`IColonialOfficePage` 继续作为页面契约；现有 `Page_*` 必须继续复用；未来新增 `Page_Development` 时也必须实现 `IColonialOfficePage` 并挂在现有壳层内，不得新增平行导航或独立页面框架。
3. **前端优先**：先完成壳层、导航、页面布局、视觉层级、组件状态、空状态和最终文案；后端数据模型、结算逻辑、权限执行路径可暂缓。前端不得用假数据冒充已接通，也不得因后端未完成而留下调试字符。
4. **最终版目标**：玩家可见界面只允许出现最终文案。不得出现占位字符、调试说明、临时标记、原始 Key 或未完成提示；缺数据时必须使用正式空状态，说明当前状态、原因与下一步入口，而不是使用 `—`、`……` 或空值。
5. **视觉工具**：继续使用 `ColonialOfficeUIUtility` 作为色板、控件、描边、按钮、状态和动效的唯一工具层；颜色和视觉 token 的权威源仍为该类中的实际常量。
6. **单轨交付**：不以“先放占位、以后再换”为实施方式；每个进入游戏画面的字符串和控件都必须按最终版标准完成。

---

## 1. 2026-11 殖民办公室 UI 重构（COUI）

> 状态：⬜ 规划完成，尚未进入代码实现。
> 交付原则：先完成导航/范围/关系等基础契约，再实现生产模型与页面，最后做文案收敛和全量验收。
> 所有任务默认沿用现有 `IColonialOfficePage`、壳层 URL/历史栈、`GameComponent_*` 存档结构和 `GameFont` 视觉体系，不另起一套系统。
> **所有页面/UI 任务同时必须遵守 §1.0 和 `COUI-VISUAL-01`；视觉变更必须基于原有页面增量修改，不得另建视觉体系。**

### 1.0 视觉与改造基线（强制）

> 适用于本文件全部 COUI 页面与 UI 任务。所有页面任务同时受本小节和 `COUI-VISUAL-01` 约束。

#### 1.0.1 风格基调

本轮视觉风格固定为：

> **瑞士国际主义 + 磁带盒未来主义 + 复古未来主义**

三者不是三套皮肤，而是同一视觉体系的三个层面：

- **瑞士国际主义：结构骨架。** 负责网格、栏宽、gutter、留白、非对称阅读顺序、`GameFont` 层级、信息优先、功能主义与去装饰；禁止用装饰替代结构，禁止 ASCII Art。
- **磁带盒未来主义：组件语法与设备感。** 负责暗色设备面板、状态条、1px 分隔线、L 形角标、仪表读数、编号状态槽、模块化功能块、矩形按钮与固定字段。Cassette Futurism 是 Retro-futurism 的子方向，不独立决定页面布局或品牌色。
- **复古未来主义：色彩语义与时代气质。** 负责军绿、暖铜、冷青、工程/轨道/舰队/工业感；不直接决定布局或组件结构。

最终公式：

> **瑞士国际主义搭骨架，磁带盒未来主义做控件，复古未来主义定色彩与时代气质。**

固定色彩语义：

- 暖铜：主操作、成本、关键焦点；
- 军绿：军事、可用状态、次操作；
- 冷青：技术信息、殖民发展页；
- 琥珀：警告、未满足、暂停；
- 危险红：失败、不可逆操作、敌对封锁。

> NASA Punk 只保留在风格研究文档中作为外部参照，不属于 DMSNF 殖民办公室 UI 的已确认三风格，不得引入游戏界面。

> 瑞士国际主义的图例、检索结论与 IMGUI 转化规则见 [ColonialOffice_UI_Swiss_Design_Reference.md](./ColonialOffice_UI_Swiss_Design_Reference.md)。

禁止：

- 米色塑料外壳、奶油色家电面板；
- CRT 绿色荧光、扫描线、像素化复古游戏风；
- 霓虹紫粉渐变、赛博朋克高饱和发光；
- 圆角网页卡片、现代 SaaS 仪表盘、网页式卡片墙；
- 将“卡片”作为主内容容器的设计语言；页面主内容必须组织为设备面板、功能模块、读数区或状态槽；
- 用 ASCII 字符拼设备边框、假表格、假仪表、伪图标或装饰性图案；
- 让 L 形角标、纹理、叠影、双线等装饰压过成本、状态和主操作；
- 新图标体系、新插画风格、新字体文件。

#### 1.0.2 视觉权威源

1. 颜色唯一权威源：`Source/DMSNF/ColonialOffice/Shell/ColonialOfficeUIUtility.cs` 的实际颜色常量。
2. 现有 `ColonialOffice.md` 和 `DMSNF_ColonialOffice_Frontend_DevGuide.md` 只用于解释现有实现；若与新框架冲突，以新框架为准；若颜色文档与代码常量冲突，以当前代码常量为准。
3. 禁止在页面代码中新写 `new Color(...)` 或 `#RRGGBB`；必须引用 `ColonialOfficeUIUtility` 常量。
4. 如确实需要新语义色，必须先登记到 `ColonialOfficeUIUtility` 和本 TODO，再使用；不得在页面局部创建近似色。
5. 不要按常量名称猜测颜色；例如 `SpecShareCyan` 的实际值是 `#D48C3C`（暖铜），`SpecAccentCyan` 是 `SpecAccentMilitary` 的别名。
6. 三风格的分层口径以 §1.0.1 为唯一规则：瑞士国际主义管结构，磁带盒未来主义管组件，复古未来主义管色彩；NASA Punk 不属于 DMSNF UI 三风格。

#### 1.0.3 色板 token 与用途

| Token | 色值 | 固定用途 |
|---|---|---|
| `ColWindowBg` | `#0D1018` | 窗口底、URL 栏、底栏 |
| `ColHeaderBg` | `#1C222C` | 顶栏、顶部信息区 |
| `SpecBarBg` | `#1C222C` | 主导航、二级导航、状态条底色 |
| `SpecPanelBg` | `#151A22` | 普通设备面板、功能模块、内容底 |
| `SpecPanelBgHighlight` | `#1A1F28` | 选中/展开设备面板、当前 Tab |
| `SpecPanelBgHover` | `#1A2029` | 设备面板/可点击行悬停 |
| `SpecOptionHoverBg` | `#252C38` | 可点击行、次级选项悬停 |
| `SpecDivider` | `#2E343D` | 1px 分割线、焦点/危险 L 形角标 |
| `ColBorder` | `rgba(255,255,255,0.08)` | 普通面板弱边框 |
| `SpecTextTitle` | `#E6ECF2` | 标题、主文字 |
| `ColTextBody` | `#E6ECF2` | 正文 |
| `SpecTextMutedBlue` | `#889196` | 次级说明、标签、元信息、禁用原因 |
| `SpecWarmCopper` | `#D48C3C` | 主操作、成本数值、关键焦点 |
| `SpecWarmCopperHover` | `#E4A060` | 暖铜悬停 |
| `SpecMilitaryButton` | `#5A7A4A` | 军事、可用状态、次操作按钮 |
| `SpecMilitaryButtonHover` | `#6B8E5A` | 军绿按钮悬停 |
| `SpecColdCyan` | `#3A8A7A` | 技术信息、殖民发展页结构强调 |
| `SpecColdCyanHover` | `#4A9A8A` | 冷青悬停 |
| `SpecAmber` | `#F4A261` | 警告、未满足、暂停、不足 |
| `SpecDanger` | `#E76F51` | 危险、不可逆操作、严重失败 |
| `SpecStatusGreen` | `#6B8E5A` | 成功、已完成、可用状态文字；不承担导航装饰 |
| `SpecDisabledBg` | `#4A5568` | 禁用按钮背景、弱边界；不用于正文文字色 |
| `SpecWarmWhite` | `#FAF7F2` | 深色/军绿背景上的高对比文字；不得用于暖铜、琥珀、危险红填充背景 |
| `SpecMarqueeText` | `#4E5868` | 历史跑马灯 token；底栏正式文字优先使用 `SpecTextMutedBlue` 以满足可读性 |

**每页强调色上限：**

- 每页只保留一个结构性强调色；
- 主页：暖铜为结构强调；冷青只用于信息文字；军绿用于可用状态和次操作；
- 殖民发展页：冷青为结构强调；军绿/琥珀只用于方面状态；暖铜只用于主操作；
- 合作事务/支援页：军绿为结构强调；暖铜只用于成本；琥珀只用于不可用/暂停；危险红只用于失败；
- 频道识别只能使用当前选中线、文本或小状态点，不得整块更换频道底色；
- 冷青不得扩张为后勤、外部或通用按钮色；军绿不得代替一级导航选中强调；暖铜不得承担成功、警告或失败语义；
- 所有语义状态必须“颜色 + 可见文字”双编码，禁止只靠颜色区分。

#### 1.0.4 页面/控件/状态颜色映射

| 页面或控件 | 普通状态 | 悬停/选中 | 禁用/不可用 |
|---|---|---|---|
| 主导航未选中 | `SpecBarBg` + `SpecTextMutedBlue` | `SpecPanelBgHover` + `SpecTextTitle` | `SpecDisabledBg` 背景 + `SpecTextTitle` 文字，无悬停；封锁页说明原因 |
| 主导航选中 | `SpecPanelBgHighlight` + `SpecTextTitle` + `SpecWarmCopper` 强调 | 保持选中色 | 不使用军绿伪装禁用 |
| 二级导航未选中 | `SpecBarBg` + `SpecTextMutedBlue` | `SpecPanelBgHover` | `SpecDisabledBg` 背景 + `SpecTextTitle` 文字 + 可见原因 |
| 二级导航选中 | `SpecPanelBgHighlight` + `SpecTextTitle` + `SpecWarmCopper` 强调 | 保持选中色 | 不使用军绿伪装禁用 |
| 普通设备面板 | `SpecPanelBg` + `ColBorder` | `SpecPanelBgHover` | 不整面板降透明；只在内容/按钮表示不可用 |
| 选中/展开设备面板 | `SpecPanelBgHighlight` + 页面强调色单一焦点信号 | — | — |
| 主按钮 | `SpecWarmCopper` + `ColWindowBg` | `SpecWarmCopperHover` + `ColWindowBg` | `SpecDisabledBg` + `SpecTextTitle`；旁边显示 `SpecTextMutedBlue` 原因 |
| 次按钮 | `SpecMilitaryButton` + `SpecWarmWhite` | `SpecMilitaryButtonHover` + `SpecWarmWhite` | `SpecDisabledBg` + `SpecTextTitle`；旁边显示原因 |
| 危险按钮 | `SpecDanger` + `ColWindowBg` | 保持 `SpecDanger`，以 1px 边框/文字对比表示悬停 | `SpecDisabledBg` + `SpecTextTitle`；旁边显示原因 |
| 普通链接 | `SpecTextMutedBlue` | `SpecWarmCopperHover` | `SpecTextMutedBlue` + 无命中 |
| 分割线 | `SpecDivider` | — | — |
| L 形角标 | 仅当前焦点/选中/危险状态使用 | 页面强调色或 `SpecDanger` | 普通面板不使用 L 形角标 |
| Tooltip | `SpecPanelBg` | — | — |
| 跑马灯 | `ColWindowBg` + `SpecTextMutedBlue` | — | 敌对时只保留条带，不显示文字 |

**页面级补充：**

| 页面/区域 | 背景 | 标题/正文 | 强调/状态 |
|---|---|---|---|
| 主页欢迎区 | `SpecPanelBg` | `SpecTextTitle` / `ColTextBody` | L 形角标 `SpecWarmCopper` |
| 主页权益模块 | `SpecPanelBg` | `SpecTextTitle` / `SpecTextMutedBlue` | 使用四列文字模块与 1px 分隔线，不做卡片墙 |
| 主页公告 | `SpecPanelBg` | `SpecTextTitle` / `ColTextBody` | 信息文字 `SpecColdCyan`；日期 `SpecTextMutedBlue` |
| 主页主 CTA | `SpecWarmCopper` | `ColWindowBg` | 悬停 `SpecWarmCopperHover` + `ColWindowBg` |
| 主页次 CTA | `SpecMilitaryButton` | `SpecWarmWhite` | 悬停 `SpecMilitaryButtonHover` + `SpecWarmWhite` |

> 主页“进入殖民发展”和“合作事务”两个入口的主次映射尚未确定，下一轮 UI 设计研究再定。本表只固定主/次 CTA 的视觉配方，不预设哪一个按钮为主 CTA。
| 发展页范围摘要 | `SpecPanelBg` | `SpecTextMutedBlue` | 管理按钮 `SpecMilitaryButton` |
| 发展页方面行 | `SpecPanelBg` | `SpecTextTitle` / `SpecTextMutedBlue` | 选中 `SpecPanelBgHighlight` + `SpecColdCyan` 左侧强调 |
| 发展页“具备” | — | `SpecStatusGreen` | — |
| 发展页“未具备” | — | `SpecAmber` | — |
| 发展页 CPCB 已取得 | — | `SpecStatusGreen` | — |
| 发展页 CPCB 未取得 | — | `SpecAmber` | — |
| 发展页 CPCB 未映射 | — | `SpecTextMutedBlue` | — |
| 支援频道未选中 | `SpecBarBg` | `SpecTextMutedBlue` | 无频道专用填充色 |
| 支援频道选中 | `SpecPanelBgHighlight` | `SpecTextTitle` + `SpecMilitaryButton` 选中线 | 一次只显示一个服务面板 |
| 支援服务可用 | `SpecPanelBg` | 标题 `SpecTextTitle` | 状态文字 `SpecStatusGreen`；按钮 `SpecMilitaryButton` |
| 支援服务关系不足 | `SpecPanelBg` | 标题 `SpecTextTitle`，说明 `SpecTextMutedBlue` | 原因文字 `SpecAmber`；按钮 `SpecDisabledBg`；成本仍用暖铜 |
| 支援服务条件不足 | `SpecPanelBg` | 标题 `SpecTextTitle` | 具体条件文字 `SpecAmber`；按钮 `SpecDisabledBg`；成本仍用暖铜 |
| 支援服务暂停 | `SpecPanelBg` | 标题 `SpecTextTitle` | 状态文字 `SpecAmber`；按钮 `SpecDisabledBg`；成本仍用暖铜 |
| 支援失败/危险 | `SpecPanelBg` | `SpecDanger` 状态文字 | 不得与警告态混用 |
| VEF 外部区域 | `SpecPanelBg` | 标题 `SpecTextTitle` | 外部系统标识使用 `SpecTextMutedBlue`；不使用冷青扩张语义 |

**成本行固定规则：**

- 成本标签：`SpecTextMutedBlue`，`GameFont.Tiny`；
- 成本数值：`SpecWarmCopper`，`GameFont.Small`，右对齐；
- 成本不足/惩罚：数值 `SpecDanger`，旁边必须有可见原因；
- 支援不可用：成本仍显示为 `SpecWarmCopper`，不得把整个设备面板降低透明度；
- 不可用原因：`SpecTextMutedBlue` 可见文字 + `SpecAmber` 状态文字；
- 禁用按钮：背景 `SpecDisabledBg`，文字 `SpecTextTitle`；按钮旁显示 `SpecTextMutedBlue` 原因；
- 禁止用全局 `GUI.color` 淡化整个面板，导致成本数值不可读；
- 禁止只显示颜色不显示状态文字。

**对比度硬性约束：**

- `SpecWarmWhite` 不得放在 `SpecWarmCopper`、`SpecAmber` 或 `SpecDanger` 填充背景上；
- 暖铜主按钮、危险按钮使用 `ColWindowBg` 作为文字色；
- 禁用按钮使用 `SpecDisabledBg` 背景 + `SpecTextTitle` 文字，并在按钮外显示 `SpecTextMutedBlue` 原因；
- `SpecTextMutedBlue` 不得作为 `SpecDisabledBg` 上的按钮正文；
- 底栏正式文字使用 `SpecTextMutedBlue`，不使用低对比的 `SpecMarqueeText`；
- 任何新 token 组合在进入验收前必须记录实际对比度；低于可读标准的组合不得以“视觉风格”为由保留。

#### 1.0.5 GameFont、描边与控件视觉

**字体：**

- 仅使用现有 `GameFont.Tiny / Small / Medium`；
- `GameFont.Medium`：页面标题、主要设备面板标题；
- `GameFont.Small`：正文、按钮、Tab、设备面板标题、列表正文、成本数值、状态文字；
- `GameFont.Tiny`：URL 栏、成本标签与单位、表头、日期、Tooltip、次级元信息；
- 不引入自定义字体文件，不使用网页字体；
- 保留现有 `Text.Anchor` 语义；数字读数与成本值右对齐；
- 不用阴影、描边、叠字或字符加粗模拟字重；RimWorld 内只通过字号、位置、对齐和留白建立层级；
- 成本值和状态文字不得超过正文主字号；`GameFont.Small` 已足够作为关键决策信息层级。

**描边与装饰：**

- 普通设备面板：1px `ColBorder`，不使用 L 形角标；
- 分割线：1px `SpecDivider`，只用于真实内容分界；
- L 形角标只用于当前焦点、选中项或危险页，同一面板不同时叠加边框、L 形角标、状态色条与背景高亮；
- 选中/强调 L 形角标：主页暖铜、发展页冷青、支援页军绿；危险页使用 `SpecDanger`；
- 不使用圆角卡片、渐变、阴影、发光、扫描线、纤维纹理、污渍块、双线或装饰性网格；
- 不使用字符拼边框、假表格、假仪表、伪图标或装饰性 ASCII；
- 不新增图标体系，沿用现有图标和绘制方式；缺失字形时使用正式中文文字或原版已有图标；
- 控件沿用现有按钮、Tab、Tooltip、滚动条和悬停反馈语义；
- 界面主内容按设备面板/状态槽/读数区组织，禁止卡片墙。

**增量修改：**

- 复用 `Dialog_DMSColonialOffice`、`IColonialOfficePage`、`Page_*` 页面实例；
- 本轮不是另起一套殖民办公室 UI；
- 不删除未列入本轮替换范围的现有入口、业务操作和已验收行为；
- 新增页面/区域必须标注它修改的是哪个现有页面或壳层，不允许平行新建另一套窗口。

#### 1.0.6 视觉验收

- [ ] 三风格按“瑞士结构、磁带盒组件、复古色彩”分层，未把三风格当成三套皮肤；
- [ ] 主内容按设备面板/功能模块/读数区组织，未出现网页式卡片墙；
- [ ] 每页只有一个结构性强调色；强调色未承担多重语义；
- [ ] 色值全部来自 `ColonialOfficeUIUtility`，无未登记十六进制或 `new Color(...)`；
- [ ] 仅使用现有 `GameFont`；标题 Medium、正文与关键成本 Small、元信息 Tiny；
- [ ] 成本数值使用 Small 且右对齐；成本不足有可见原因；
- [ ] 普通面板只使用 1px `ColBorder`；L 形角标只用于焦点、选中或危险状态；
- [ ] 状态均采用文字 + 颜色双编码，不存在只靠颜色区分的控件；
- [ ] 禁用按钮使用可读文字并显示可见原因，未用整面板透明代替；
- [ ] 主页、发展页、合作事务/支援页提供 1280×720 前后截图；
- [ ] 未出现米色塑料、CRT 绿、霓虹紫粉、圆角网页卡片、阴影、发光、扫描线、纤维纹理、污渍块或新图标体系；
- [ ] 未出现用字符拼出的边框、表格、仪表、伪图标或装饰性 ASCII；
- [ ] `COUI-TEST-01` 纳入视觉回归。

#### 1.0.7 最终版文本、符号与空状态规则（强制）

适用对象：所有进入游戏画面的标题、正文、按钮、成本行、状态行、Tooltip、空状态、错误反馈、地址栏和跑马灯。

**允许：**

- 有语义的数字、负数、百分比、编号和单位；
- 有文字伴随的状态符号；
- 真实文本截断时由绘制逻辑产生的省略号；
- 由 UI 绘制代码生成的线条、边框、L 形角标和分隔线；
- 中文行文中具有正常语义的破折号。

**禁止：**

- 将孤立 `—` 用作字段空值、空状态或缺失数据占位；
- 孤立 `??`、`[待定义]`、`<missing>`、`[待补充]`、`N/A`、`TODO`、`TBD`；
- “占位”“后续版本接入”“调试”“参考件”“原型”“模拟”等实现说明进入普通玩家界面；
- 用字符堆砌的假边框、假日志、假表格或装饰性 ASCII；
- 空的方括号、空引号、空字段值，以及只有符号没有语义的字段值；
- 原始 Key、未替换参数、未知本地化回退和英文调试标签。

**`—` 与 `…` 的边界：**

- `—` 在正常中文行文中作为破折号使用是允许的；
- `—` 不得作为没有数据的字段值、空状态或占位符；
- `…` 只能用于真实文本截断；
- `……` 不得用作空状态、字段缺失或未完成提示。

**空状态的最低组成：**

1. 当前状态或缺失对象；
2. 为什么不可用或为什么为空；
3. 玩家可采取的下一步入口；
4. 若有成本或条件，必须显示真实数值与条件说明。

**实现约束：**

- 所有固定的玩家可见自然语言文本必须进入 Keyed XML；
- 动态派系名、人物名、物品名、游戏 Def 标签、数字、百分比和时间不强制进入 Keyed XML；
- 技术日志、异常和诊断信息只能写入日志；
- 需要展示给开发者的调试 UI 必须由 DevMode 独立入口打开，不得混入普通业务页；
- 所有旧占位字符串在 `COUI-COPY-01` 中逐项清除，清除前不得把相关页面标记为完成。

### 1.1 任务总表

| 需求 ID | 任务 | 优先级 | 依赖 | 覆盖差异 | 建议阶段 |
|---|---|---|---|---|---|
| `COUI-NAV-01` | 三顶层导航与 Affairs 二级页 | T0 | 无硬依赖 | IA 重构 | S1 |
| `COUI-NAV-02` | URL、历史栈与返回上下文 | T0 | `COUI-NAV-01` | IA 重构 | S1 |
| `COUI-SCOPE-01` | 共享“派系基地范围”与禁止当前地图回退 | T0 | 无硬依赖；UI 接入需 `COUI-NAV-01` | `COUI-GAP-06`、`COUI-GAP-07` | S1 |
| `COUI-REL-01` | 三档关系、门户访问与 DMSNF 支援门槛 | T0 | 无硬依赖；UI 接入需 `COUI-NAV-01` | `COUI-GAP-01`、`COUI-GAP-02`、`COUI-GAP-03` | S1 |
| `COUI-COST-01` | 准确成本显示与操作结果反馈 | T0 | `COUI-REL-01` | `COUI-GAP-04` | S2 |
| `COUI-PROD-02` | 种植区检测 | T1 | `COUI-SCOPE-01` | 生产模型 | S2 |
| `COUI-PROD-03` | 工作台/建筑检测与检测集合 | T1 | `COUI-SCOPE-01` | `COUI-GAP-12` | S2 |
| `COUI-PROD-01` | 五类方面聚合、状态与刷新 | T1 | `COUI-SCOPE-01`、`COUI-PROD-02`、`COUI-PROD-03` | 生产模型 | S2 |
| `COUI-SUPPORT-01` | 支援页状态、设备面板与门槛展示 | T0 | `COUI-NAV-01`、`COUI-REL-01`、`COUI-COST-01` | `COUI-GAP-01`、`COUI-GAP-02`、`COUI-GAP-03` | S2 |
| `COUI-HOME-01` | 主页区域重构与结盟权益概览 | T1 | `COUI-NAV-01`、`COUI-NAV-02`、`COUI-REL-01` | `COUI-GAP-05` | S2 |
| `COUI-BIZ-01` | 资格/物资/任务/采办四业务页保留与回归 | T1 | `COUI-NAV-01`、`COUI-REL-01`；采办成本需与 `COUI-COST-01` 对齐 | 业务页边界 | S2 |
| `COUI-DEV-01` | 殖民发展页布局、状态与 CPCB/SpaceProject 桥接 | T1 | `COUI-NAV-01`、`COUI-NAV-02`、`COUI-SCOPE-01`、`COUI-PROD-01` | `COUI-GAP-09`（仅骨架） | S3 |
| `COUI-VEF-01` | VEF 外部雇佣/合同独立区域 | T2 | `COUI-NAV-01`、`COUI-SUPPORT-01` | `COUI-GAP-10` | S3 |
| `COUI-COPY-01` | 文案 Key、术语、中文回退与长度预算 | T1 | 可立即开始；最终验收依赖全部 UI 任务 | `COUI-GAP-03`、`COUI-GAP-05`、`COUI-GAP-06`、`COUI-GAP-11` | S1～S4 |
| `COUI-VISUAL-01` | 视觉基线、GameFont/色板/描边/控件继承与视觉回归 | T0 | 无硬依赖；页面应用需配合 NAV/HOME/DEV/SUPPORT | 视觉基线 | S0～S4 |
| `COUI-TEST-01` | 全量验收矩阵、回归与证据 | T0 | 以上全部任务，且 `COUI-VISUAL-01` 完成 | 全部差异的关闭验证 | S4 |

### 1.2 差异 ID 到任务的映射

| 差异 ID | 处理任务 | 处理说明 |
|---|---|---|
| `COUI-GAP-01` | `COUI-REL-01`、`COUI-SUPPORT-01` | 火力支援 UI 与执行路径均补盟友门槛。 |
| `COUI-GAP-02` | `COUI-REL-01`、`COUI-SUPPORT-01` | 工人队 UI 与执行路径均补盟友门槛。 |
| `COUI-GAP-03` | `COUI-REL-01`、`COUI-SUPPORT-01`、`COUI-COPY-01` | 删除“盟友/未结盟/MustBeAlly”等关系标签，改为状态与条件说明。 |
| `COUI-GAP-04` | `COUI-COST-01`、`COUI-SUPPORT-01` | 军事增援与商队显示准确好感度消耗及结果。 |
| `COUI-GAP-05` | `COUI-HOME-01`、`COUI-COPY-01` | 移除“办公室随舰队撤离”等与开局方向冲突的文案。 |
| `COUI-GAP-06` | `COUI-SCOPE-01`、`COUI-COPY-01` | 用户可见语义统一为“派系基地范围”，保留存档字段兼容。 |
| `COUI-GAP-07` | `COUI-SCOPE-01` | 删除空范围回退 `Find.CurrentMap` 的行为。 |
| `COUI-GAP-08` | 暂不排期 | 食品/服装/艺术等子分类与 CPCB 映射未定；不影响五类顶层方面先实现。 |
| `COUI-GAP-09` | `COUI-DEV-01`（仅骨架） | CPCB/SpaceProject 详细映射未定；先实现 `NotMapped` 与隐藏未映射区域。 |
| `COUI-GAP-10` | `COUI-VEF-01` | 外部区域独立、按 VEF 自身规则，不额外加盟友门槛。 |
| `COUI-GAP-11` | `COUI-COPY-01` | 英文环境不得显示原始 Key 或空白，采用中文回退。 |
| `COUI-GAP-12` | `COUI-PROD-03`、`COUI-PROD-01` | 检测集合与家具排除规则必须落实现有内容，禁止误判。 |

---

### 1.3 详细任务

#### 1.3.1 `COUI-NAV-01` — 三顶层导航与 Affairs 二级页

- **状态**：⬜ 待办
- **优先级**：T0
- **依赖**：无硬依赖；建议在本轮最先落地，后续页面任务复用其导航状态。
- **来源文档**：
  - [ColonialOffice_UI_Framework.md](./ColonialOffice_UI_Framework.md) §3.1
  - [01_Information_Architecture.md](./ColonialOffice_UI_Framework/01_Information_Architecture.md) §2、§3、§7
  - [04_Home_Page.md](./ColonialOffice_UI_Framework/04_Home_Page.md) §9.4
  - [07_Copy_Terminology_And_Localization.md](./ColonialOffice_UI_Framework/07_Copy_Terminology_And_Localization.md) §12.1
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §1.1、§1.2、§6
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeSection.cs`
  - `Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`
  - `Source/DMSNF/ColonialOffice/Shell/IColonialOfficePage.cs`
  - `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeUIUtility.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Home.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_MaterialAllocation.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_TaskUndertaking.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`
  - 预计新增：`Source/DMSNF/ColonialOffice/Pages/Page_Development.cs`（实现阶段可调整命名）
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. 将调用方可见的一级导航收敛为 `Home`、`Development`、`Affairs` 三项，不再把五个业务页作为一级平级 Tab。
  2. `Affairs` 内部建立固定的五个二级页：`Qualification`、`Materiel`、`Tasks`、`Procurement`、`Support`。
  3. 建立稳定的 `PrimarySection`、`AffairsPage`、`DevelopmentAspect`、`HomeSubview` 状态；默认 `Home`，进入 `Affairs` 默认 `Qualification`。
  4. 保留通讯台入口与现有页面实例复用方式；新增 `Development` 一级路由及最小页面壳，具体内容由 `COUI-DEV-01` 交付。
  5. 主导航、二级导航与页面标题使用 `07` 中的固定 Key；页面真实内容遵循一页一主责边界。
- **验收标准**：
  - [ ] 打开办公室默认主页；主导航仅显示“主页 / 殖民发展 / 合作事务”三项。
  - [ ] 合作事务内部固定显示五个二级页，默认进入资格许可。
  - [ ] 殖民发展是一级页面，不是第七个与业务页等权的 Tab。
  - [ ] 主页、殖民发展、合作事务及五个二级页均可通过新导航到达，不出现死路由或空白页。
  - [ ] 内容所有权符合 `01` §3：欢迎/权益/公告只在主页，生产能力只在发展页，成本与操作只在业务页。
  - [ ] 1280×720 下主导航、二级导航、页面标题不重叠；无原始 Key 文本。
  - [ ] 通讯台打开办公室的既有入口与关闭行为无回归。
- **备注**：本任务只保证 IA、导航和路由骨架；发展页的业务内容验收见 `COUI-DEV-01`。

#### 1.3.2 `COUI-NAV-02` — URL、历史栈与返回上下文

- **状态**：⬜ 待办
- **优先级**：T0
- **依赖**：`COUI-NAV-01`
- **来源文档**：
  - [01_Information_Architecture.md](./ColonialOffice_UI_Framework/01_Information_Architecture.md) §4、§7
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §1.3、§1.4、§6
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §3.1、§9.5
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`
  - `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeSection.cs`
  - 预计新增或拆分：`Source/DMSNF/ColonialOffice/Shell/ColonialOfficeNavigationState.cs`（实现阶段可调整）
  - `Source/DMSNF/ColonialOffice/ColonyScope/Dialog_DMSColonialOfficeColonyScope.cs`
- **执行要点**：
  1. 地址栏保留 `cf://colony-office/` 壳层，固定为 `home/`、`development/`、`affairs/qualification/`、`affairs/materiel/`、`affairs/tasks/`、`affairs/procurement/`、`affairs/support/`。
  2. 历史帧保存 `PrimarySection`、`AffairsPage`、`DevelopmentAspect`、`HomeSubview`；返回时恢复被覆盖的状态。
  3. 基地范围管理弹窗属于模态子流程，不进入主历史栈；关闭后返回原页面并刷新状态。
  4. 关闭窗口清空历史栈并重置到 `Home/Landing`；主页按钮行为符合 `10` §6。
- **验收标准**：
  - [ ] 七个目标 URL 与页面一一对应，`development/` 为独立一级路径，业务页均带 `affairs/` 段。
  - [ ] 主页 → 发展页 → 业务页可逐级返回；返回发展页时恢复之前选中的方面。
  - [ ] 主页 FAQ/值班官子视图进入历史后，返回可恢复对应子视图。
  - [ ] 业务页切换不产生错误重复历史帧；点击当前页不产生无意义帧。
  - [ ] 关闭窗口后重新打开回到主页 Landing，历史栈为空。
  - [ ] 基地范围弹窗关闭不会在主历史栈留下可返回的弹窗帧。
- **备注**：历史帧中 `DevelopmentAspect` 的持久字段可先建立，具体详情交互由 `COUI-DEV-01` 完成。

#### 1.3.3 `COUI-SCOPE-01` — 共享“派系基地范围”与禁止当前地图回退

- **状态**：⬜ 待办
- **优先级**：T0
- **依赖**：无硬依赖；发展页/顶栏 UI 接入需 `COUI-NAV-01`。CPCB 修复可先并行。
- **来源文档**：
  - [03_Production_Capability_Model.md](./ColonialOffice_UI_Framework/03_Production_Capability_Model.md) §3、§4.3、§7
  - [05_Development_Page.md](./ColonialOffice_UI_Framework/05_Development_Page.md) §4、§6、§13.5
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §2.6、§6（`COUI-GAP-06`、`COUI-GAP-07`）
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §2
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeColonyScope.cs`
  - `Source/DMSNF/ColonialOffice/ColonyScope/ColonialOfficeColonyScopeUtility.cs`
  - `Source/DMSNF/ColonialOffice/ColonyScope/Dialog_DMSColonialOfficeColonyScope.cs`
  - `Source/DMSNF/ColonialOffice/Qualification/CpcbQualificationEvaluator.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - `Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`（顶栏基地入口）
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. 保留 `PrimaryAuditMapUniqueId` 与 `AnnexMapUniqueIds` 存档字段，用户可见语义统一为“派系基地范围”；主基地概念如未取消，继续作为 CPCB 季度日历基准。
  2. 新增或扩展共享收集入口，明确返回“存在的主基地 + 已勾选且仍存在的附加地图”，禁止任何空范围回退到 `Find.CurrentMap`。
  3. 地图销毁、失去控制、移出范围或存档缺失时剔除失效 ID；重新出现的地图不自动重新纳入。
  4. CPCB 评定与殖民发展页必须调用同一套范围来源；管理弹窗可显示地图名称/口袋地图标识，发展页主区域不得显示具体基地名。
  5. 将旧“主要定居点/附属定居点”用户文案逐步收敛到“派系基地范围”；存档字段名不强制重命名。
- **验收标准**：
  - [ ] 范围为空时，内部范围集合为空；发展页五方面全部为“未具备”且原因“尚未纳入派系基地范围”。
  - [ ] 范围为空时，CPCB 页面显示空范围状态并拒绝申请；不得静默使用当前地图。
  - [ ] 主基地 + 已勾选附加基地构成本次有效范围，任一地图可参与检测。
  - [ ] 基地被销毁或移出范围后不再影响 CPCB 与发展页状态；重新出现不自动纳入。
  - [ ] 管理弹窗勾选变化立即持久化，关闭弹窗后发展页与 CPCB 状态刷新一致。
  - [ ] 发展页主区域不显示具体基地名称、数量或逐基地明细；弹窗可显示必要标识。
  - [ ] 仅范围语义/文案变化，不导致旧存档主基地 ID、附加地图 ID 或季度日历丢失。
- **备注**：`09` §2.6 仍要求保留主基地字段作为 CPCB 季度日历基准；若后续 CPCB 重构决定取消主基地概念，必须先更新 `09`、`10` 与本任务验收，不得在实现中临时改变。

#### 1.3.4 `COUI-REL-01` — 三档关系、门户访问与 DMSNF 支援门槛

- **状态**：⬜ 待办
- **优先级**：T0
- **依赖**：无硬依赖；支援页 UI 接入依赖 `COUI-NAV-01`。与 `COUI-SUPPORT-01` 必须共享同一关系判定。
- **来源文档**：
  - [02_Relationship_And_Permissions.md](./ColonialOffice_UI_Framework/02_Relationship_And_Permissions.md) §1～§4、§7～§10
  - [06_Business_And_Support_Pages.md](./ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md) §3、§8
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §2.1～§2.3、§6（`COUI-GAP-01`～`03`）
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §4.1～§4.5
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §3.2、§4
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Integration/ColonialOfficeRelationUtility.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeMilitaryAidUtility.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeCaravanRequestUtility.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ColonialOfficeBlocked.cs`
  - `Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. 关系来源继续使用 `ContactFaction.PlayerRelationKind` / `FactionRelationKind` 和原版好感阈值，不新增第二套殖民舰队好感度。
  2. 敌对：进入封锁页，主导航/顶栏业务入口禁用，底栏跑马灯无文字；支援页不进入正常浏览。
  3. 中立：资格、物资、任务、采办可用；支援页可见，但四个 DMSNF 支援服务均不可请求且显示成本。
  4. 盟友：四个 DMSNF 支援服务按各自其他条件开放；火力支援和工人队必须在 UI 条件与最终执行路径双重检查盟友。
  5. 关系变化后在打开办公室、切换业务页、执行会改变好感度操作前、操作完成后以及再次进入受影响页面时刷新；不得只变文案而保留可点击按钮。
  6. 不显示“敌对/中立/盟友”文字标签、不显示当前好感度总量；VEF 外部雇佣/合同不额外要求盟友。
- **验收标准**：
  - [ ] 敌对时整页封锁，主导航/顶栏入口禁用，跑马灯无文字，普通业务页不可进入。
  - [ ] 中立时四个非支援业务页可用；支援页可见但四个 DMSNF 服务按钮全部不可用，且不扣任何资源。
  - [ ] 盟友时四个 DMSNF 服务按条件可请求；中立时火力支援和工人队既不能从 UI 发起，也不能绕过 UI 执行。
  - [ ] 军事增援和商队保留现有盟友检查；火力支援、工人队新增同等检查。
  - [ ] 关系变化后按钮状态与操作前复验一致；失败或取消不会留下未说明的扣费。
  - [ ] UI 不出现“盟友关系”“未结盟”“MustBeAlly”等关系标签，不出现当前好感度总值。
  - [ ] VEF 中立/盟友可用性遵循 VEF 自身规则，不被错误设为盟友专属。
- **备注**：`COUI-SUPPORT-01` 负责把关系判定映射为可显示的支援状态；本任务负责底层关系和执行门槛，二者必须共用同一判定，禁止页面自行复制阈值。

#### 1.3.5 `COUI-COST-01` — 准确成本显示与操作结果反馈

- **状态**：⬜ 待办
- **优先级**：T0
- **依赖**：`COUI-REL-01`；与 `COUI-SUPPORT-01` 共享成本/状态数据源。
- **来源文档**：
  - [02_Relationship_And_Permissions.md](./ColonialOffice_UI_Framework/02_Relationship_And_Permissions.md) §5、§7、§9
  - [06_Business_And_Support_Pages.md](./ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md) §5、§12、§13
  - [07_Copy_Terminology_And_Localization.md](./ColonialOffice_UI_Framework/07_Copy_Terminology_And_Localization.md) §5
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §2.4、§6（`COUI-GAP-04`）
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §4.4
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportCosts.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeMilitaryAidUtility.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeCaravanRequestUtility.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeFireSupportEffectUtility.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeFireSupportAmmo.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`
  - `Source/DMSNF/ColonialOffice/Procurement/ProcurementSuspensionRules.cs`
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. 每张支援服务设备面板固定显示成本行，使用实际结算来源而不是页面手写旧数值；当前基线为军事增援好感 `−25`、商队好感 `−15`、工人队配额 `1024`、火力支援按弹种/类型计算。
  2. 中立不可用状态仍显示准确成本；不显示当前好感度、不显示操作后预计总量、不使用“高/中/低”等模糊表述。
  3. 采办违约好感惩罚在确认/结果路径中可见，数值与实际结算一致。
  4. 成功、取消、失败、派发不完整分别给出是否扣除、保留或需重试的明确反馈；禁止只有日志没有 UI 反馈。
- **验收标准**：
  - [ ] 军事增援卡显示 `舰队关系影响：−25`；商贸商队卡显示 `舰队关系影响：−15`。
  - [ ] 火力支援显示按当前弹种/类型计算的准确配额；工人队显示 `配额点数：−1024`。
  - [ ] 以上成本在中立/盟友状态下均可读，且与实际扣费值一致。
  - [ ] 不显示当前好感度数值、预计操作后总量或模糊成本等级。
  - [ ] 特许采办违约确认/结果显示实际好感惩罚；成本不得与结算逻辑漂移。
  - [ ] 取消选点/取消请求不扣资源；失败与不完整派发显示实际扣除状态。
  - [ ] 成本 Key、占位符顺序和输出格式符合 `07` §5、§12.7。
- **备注**：若平衡值调整，应通过实际成本源同步更新 UI；验收时不得以硬编码旧值通过。

#### 1.3.6 `COUI-PROD-02` — 种植区检测

- **状态**：⬜ 待办
- **优先级**：T1
- **依赖**：`COUI-SCOPE-01`
- **来源文档**：
  - [03_Production_Capability_Model.md](./ColonialOffice_UI_Framework/03_Production_Capability_Model.md) §4.2.1、§4.3、§9
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §3.4
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §5、§9.4
- **关联代码路径**：
  - 预计新增：`Source/DMSNF/ColonialOffice/Development/ProductionCapabilityModel.cs` 或其等价拆分（实现阶段可调整）
  - 预计新增：`Source/DMSNF/ColonialOffice/Pages/Page_Development.cs`
  - `Source/DMSNF/ColonialOffice/ColonyScope/ColonialOfficeColonyScopeUtility.cs`
  - `Source/DMSNF.Tests/`（为纯检测/聚合逻辑补单元测试）
- **执行要点**：
  1. 遍历共享基地范围内的每张地图，检查 `map.zoneManager.AllZones` 中的 `RimWorld.Zone_Growing`。
  2. 至少一个 `Zone_Growing` 的 `Cells.Count > 0` 即视为原材料获取具备。
  3. 不检查作物、肥力、温度、屋顶、水培、电力或实际收获；不要求存在工作台。
  4. 范围为空时不执行检测，统一返回 `MissingBaseScope`。
- **验收标准**：
  - [ ] 仅有一个玩家种植区且无其他设施时，原材料获取为“具备”。
  - [ ] 空种植区（`Cells.Count == 0`）不计数。
  - [ ] 不因无作物、无肥力、屋顶、温度或断电而失败。
  - [ ] 水培/采掘建筑不是种植区检测的替代条件；它们由 `COUI-PROD-03` 的建筑集合处理。
  - [ ] 范围为空时不回退当前地图，原材料获取不因当前地图存在种植区而变为具备。
  - [ ] 检测逻辑有可独立运行的单元测试；`dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj` 通过。
- **备注**：检测语义必须与 `10` §3.4 逐项一致，不得增加生物群系或生产状态过滤。

#### 1.3.7 `COUI-PROD-03` — 工作台/建筑检测与检测集合

- **状态**：⬜ 待办
- **优先级**：T1
- **依赖**：`COUI-SCOPE-01`
- **来源文档**：
  - [03_Production_Capability_Model.md](./ColonialOffice_UI_Framework/03_Production_Capability_Model.md) §4.2.2、§4.4～§4.8
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §2.7、§3.3、§6（`COUI-GAP-12`）
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §3.5～§3.7
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §5、§9.4
- **关联代码路径**：
  - 预计新增：`Source/DMSNF/ColonialOffice/Development/ProductionCapabilityModel.cs` 或其等价拆分（实现阶段可调整）
  - 预计新增：`Source/DMSNF/ColonialOffice/Development/AspectDetectionSets.cs`（如采用独立检测集合）
  - `Source/DMSNF/ColonialOffice/ColonyScope/ColonialOfficeColonyScopeUtility.cs`
  - `1.7/Defs/**/*.xml`（实现前内容盘点，确认检测 DefName 全部存在）
  - `Source/DMSNF.Tests/`（为建筑筛选与多方面重叠补单元测试）
- **执行要点**：
  1. 遍历共享基地范围内每张地图的玩家拥有建筑；仅统计 `Building`、`Spawned == true`、`Destroyed == false`、`Faction == Faction.OfPlayer` 且 `def.defName` 在对应方面集合中的建筑。
  2. 不统计蓝图、框架、未完工建筑；不要求通电、未被禁用、有工人、有 bill 或房间类型正确。
  3. 检测集合逐项对齐 `03` §4.4～§4.7 / `10` §3.6；同一建筑可同时计入多个方面。
  4. 原材料获取的建筑集合只包含水培、深钻井、改进深钻井、自动深钻井和燃料钻井；家具不属于任何方面，尤其不得计入基本制造业。
  5. 内容盘点时确认所有工作台/设施 Def 在 `origin/main` 基线中存在；不存在的 Def 不得伪造，需登记开放问题。
- **验收标准**：
  - [ ] 五个方面的检测集合与 `03`/`10` 逐项一致，无多余家具、家具工作台或未定义 Def。
  - [ ] 完工且属于玩家派系的 `FabricationBench` 可计入精密制造与军火制造。
  - [ ] `TableMachining` 可同时计入基本制造、精密制造和军火制造。
  - [ ] 只有蓝图/框架/未完工建筑时不具备；未通电、未分配工人或未启用仍按规则具备。
  - [ ] 家具存在但无其他基本制造设施时，基本制造业仍为“未具备”。
  - [ ] 同一建筑可在多个方面产生“具备”状态，且不要求唯一归属。
  - [ ] 非原材料方面不额外检查生物群系；原材料建筑检测也不依赖种植区。
  - [ ] 建筑筛选/重叠逻辑有单元测试，`dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj` 通过。
- **备注**：若 `ThingsInGroup` 会漏掉某些自定义建筑，应改用“玩家拥有的 spawned Building 集合 + defName 过滤”的统一遍历来源，具体按 `10` §3.5。

#### 1.3.8 `COUI-PROD-01` — 五类方面聚合、状态与刷新

- **状态**：⬜ 待办
- **优先级**：T1
- **依赖**：`COUI-SCOPE-01`、`COUI-PROD-02`、`COUI-PROD-03`
- **来源文档**：
  - [03_Production_Capability_Model.md](./ColonialOffice_UI_Framework/03_Production_Capability_Model.md) §4～§6、§10
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §3.1～§3.3、§3.8
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §3.4、§5、§9.4
- **关联代码路径**：
  - 预计新增：`Source/DMSNF/ColonialOffice/Development/ProductionCapabilityModel.cs` 或其等价拆分（实现阶段可调整）
  - 预计新增：`Source/DMSNF/ColonialOffice/Pages/Page_Development.cs`
  - `Source/DMSNF/ColonialOffice/ColonyScope/ColonialOfficeColonyScopeUtility.cs`
  - `Source/DMSNF.Tests/`（为状态模型、任一地图满足和多方面重叠补测试）
- **执行要点**：
  1. 实现固定顺序：原材料获取、基本制造业、医药制造、精密制造业、军火制造。
  2. 状态模型至少覆盖 `Available`、`MissingBaseScope`、`MissingDetector`、`NoImplementedContent`；UI 仅映射“具备/未具备 + 简短原因”。
  3. 对每个方面遍历共享基地范围；任一纳入地图满足即全派系具备；不统计通过基地数，不显示基地名称，不计算百分比或总完整度。
  4. `NoImplementedContent` 的方面按内容盘点隐藏或显示正式空状态，不得伪造 0%。
  5. 刷新采用页面进入、范围变化、地图变化、建筑/种植区变化或手动刷新触发；不得每帧全地图扫描。可使用范围指纹和缓存。
- **验收标准**：
  - [ ] 五个方面可独立返回“具备/未具备”，顺序固定，互不覆盖。
  - [ ] 任一纳入基地满足即全派系具备；多基地分布不显示通过基地数量或名称。
  - [ ] 范围为空时全部为 `MissingBaseScope`，显示“尚未纳入派系基地范围”，不自动使用当前地图。
  - [ ] 没有任何工作台/种植区时，五方面均为未具备，不显示 0% 或总体完整度。
  - [ ] 同一工作台可影响多个方面，结果与检测集合一致。
  - [ ] 页面打开、范围变化、建筑拆除、种植区删除后可得到更新状态；无每帧全图扫描。
  - [ ] CPCB 与发展页使用同一有效范围时结果一致，不出现一边具备、一边未具备。
  - [ ] 不显示关系标签、当前好感度、具体成本或当前共同目标。
- **备注**：`NoImplementedContent` 与内容盘点后的隐藏策略需与 `COUI-DEV-01` 保持一致；不得未经验证展示未实装方面。

#### 1.3.9 `COUI-DEV-01` — 殖民发展页布局、状态与 CPCB/SpaceProject 桥接

- **状态**：⬜ 待办
- **优先级**：T1
- **依赖**：`COUI-NAV-01`、`COUI-NAV-02`、`COUI-SCOPE-01`、`COUI-PROD-01`
- **来源文档**：
  - [05_Development_Page.md](./ColonialOffice_UI_Framework/05_Development_Page.md) §1～§13
  - [03_Production_Capability_Model.md](./ColonialOffice_UI_Framework/03_Production_Capability_Model.md) §7、§8
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §2.6、§3.2、§6（`COUI-GAP-09`）
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §5.2、§12
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §3.4、§3.5、§9.4、§9.5
- **关联代码路径**：
  - 预计新增：`Source/DMSNF/ColonialOffice/Pages/Page_Development.cs`
  - 预计新增：`Source/DMSNF/ColonialOffice/Development/`（方面模型、显示状态、刷新状态）
  - `Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeColonyScope.cs`
  - `Source/DMSNF/ColonialOffice/ColonyScope/Dialog_DMSColonialOfficeColonyScope.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - `Source/DMSNF/ColonialOffice/Qualification/CpcbQualificationEvaluator.cs`
  - `Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. 使用单列纵向布局：页面标题/范围管理入口、范围摘要、五方面列表、选中方面详情、SpaceProject 摘要（仅已映射时）、空状态。
  2. 状态保留 `ScopeFingerprint`、`ScopeEmpty`、`Aspects[5]`、`SelectedAspect`、`ScrollPosition`、`RefreshReason`；进入默认无选中，返回时恢复选中与滚动。
  3. 范围摘要只显示说明和管理入口，不显示基地名/列表/数量；管理弹窗允许地图名称和口袋地图标识。
  4. CPCB 只显示 `NotMapped`、`NotQualified`、`Qualified` 能力证明，不重复实现资格条件；`NotMapped` 不阻塞生产方面状态。
  5. SpaceProject 未映射时不显示区域；映射未完成前不得编造节点；详细映射待 `COUI-GAP-09` 决策后另行补充。
  6. 保留从发展页进入资格页或相关业务页的入口，返回时恢复原方面与滚动状态。
- **验收标准**：
  - [ ] 发展页五方面按固定顺序显示，逐项显示“具备/未具备”和简短原因。
  - [ ] 默认无选中方面；点击后展开详情；再次进入或从业务页返回时恢复选中方面和滚动位置。
  - [ ] 管理基地范围按钮可打开弹窗，勾选变化持久化；关闭后立即刷新范围摘要与方面状态。
  - [ ] 范围为空时五方面为未具备并显示管理入口，不自动回退当前地图。
  - [ ] 详情只显示 CPCB 能力证明状态和可用的 SpaceProject 摘要，不重复 CPCB 判定，不展示未实装内容。
  - [ ] SpaceProject 未映射时隐藏对应区域；不出现总航天完成度或完整依赖图。
  - [ ] 不显示具体基地名、基地数量、百分比、总完整度、具体成本、关系标签、好感度或当前共同目标。
  - [ ] 1280×720 下标题、范围摘要、五方面列表与详情可读且可滚动。
  - [ ] 从业务页返回时发展页上下文保持，不因页面切换丢失展开方面。
- **备注**：`COUI-GAP-09` 的详细 SpaceProject 映射未完成，本任务只接受 `NotMapped` 隐藏与已有实装摘要两种行为；不得为通过验收自行创建映射。

#### 1.3.10 `COUI-SUPPORT-01` — 支援页状态、设备面板与门槛展示

- **状态**：⬜ 待办
- **优先级**：T0
- **依赖**：`COUI-NAV-01`、`COUI-REL-01`、`COUI-COST-01`
- **来源文档**：
  - [02_Relationship_And_Permissions.md](./ColonialOffice_UI_Framework/02_Relationship_And_Permissions.md) §4、§10
  - [06_Business_And_Support_Pages.md](./ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md) §2.5、§3、§4、§8、§12～§15
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §2.1～§2.4
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §4.2～§4.5、§10
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §3.3、§3.6、§4、§9.3
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportCombatPermitUtility.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeMilitaryAidUtility.cs`
  - `Source/DMSNF/ColonialOffice/Support/ColonialOfficeCaravanRequestUtility.cs`
  - `Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeSupportDeployments.cs`
  - `Source/DMSNF/ColonialOffice/Integration/ColonialOfficeRoyaltyIntegration.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ColonialOfficeBlocked.cs`
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. 保留 `Trade`、`Military`、`Logistics`、`External` 四个支援渠道；外部区域的具体 VEF 行为由 `COUI-VEF-01` 完成。
  2. 每张 DMSNF 支援服务设备面板固定包含名称、简介、状态文字、成本行、具体条件行和请求按钮；同一频道一次只显示一个主服务面板。
  3. 实现并统一映射 `Available`、`LockedByRelationship`、`LockedByConditions`、`Suspended`、`UnavailableDlc`、`UnavailableVef` 状态。
  4. 中立时页面可见、服务卡可见、成本可见、按钮禁用；盟友时按其他条件开放；违约暂停时显示“合作事务暂停中”，不与敌对封锁混淆。
  5. 无 Royalty 时火力支援、工人队应隐藏或显示正式不可用状态，不显示可点击按钮；军事增援仍按盟友与其他条件判断；VEF 不受 Royalty 影响。
  6. 禁用状态必须有原因；不得出现“按钮灰显但无说明”或仅靠日志反馈。
- **验收标准**：
  - [ ] 支援页显示四个渠道；DMSNF 四个服务与 VEF 外部区域在视觉和信息边界上可区分。
  - [ ] 中立时四个 DMSNF 卡显示名称、说明、准确成本、正式不可用说明和禁用按钮。
  - [ ] 盟友时四个 DMSNF 服务按具体条件开放；冷却、配额、许可、目标、温度等条件仍被检查。
  - [ ] 采办违约暂停显示暂停原因与恢复条件；敌对进入封锁页而不是普通支援页。
  - [ ] 无 Royalty 时火力支援与工人队不显示可点击按钮或显示 `UnavailableDlc`；无红字。
  - [ ] 支援页不显示“盟友关系/未结盟/MustBeAlly”，也不显示当前好感度。
  - [ ] 失败、取消、冷却中、配额不足、派发不完整均有明确结果反馈；中立不扣资源。
- **备注**：本任务不重写四渠道业务逻辑；只重构状态、门槛、展示与反馈。VEF 外部区域的桥接、空白状态和通讯去重由 `COUI-VEF-01` 验收。

#### 1.3.11 `COUI-HOME-01` — 主页区域重构与结盟权益概览

- **状态**：⬜ 待办
- **优先级**：T1
- **依赖**：`COUI-NAV-01`、`COUI-NAV-02`、`COUI-REL-01`
- **来源文档**：
  - [04_Home_Page.md](./ColonialOffice_UI_Framework/04_Home_Page.md) §1～§9
  - [07_Copy_Terminology_And_Localization.md](./ColonialOffice_UI_Framework/07_Copy_Terminology_And_Localization.md) §12.2～§12.4
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §2.5、§6（`COUI-GAP-05`）
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §5.1、§11
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §3.1、§9.6
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Pages/Page_Home.cs`
  - `Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`
  - `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeUIUtility.cs`
  - `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeMarqueeText.cs`
  - `Source/DMSNF/ColonialOffice/Def/NewsEntryDef.cs`
  - `1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. 采用固定顺序：欢迎/介绍、结盟权益概览、官方公告/近期事务、两个主要入口、FAQ、值班官、跑马灯、底部辅助入口。
  2. 欢迎/介绍按中立或盟友语气变化；敌对不进入正常主页；派系名称/领导人头衔不可用时使用正式回退；不显示关系标签和好感度。
  3. 结盟权益概览只显示四个高层分类：资格与发展、物资与采办、任务与协作、舰队支援；VEF 外部雇佣不进入概览，不显示具体成本或可用性。
  4. 公告区优先复用 `NewsEntryDef` / `ColonialOfficeMarqueeText` 新闻池，按当前关系池取一条；无可用条目使用 `DMSNF_ColonialOffice_Home_Notice_Fallback`；不新建新闻系统。
  5. 移除现有三张“常见咨询”卡；增加“进入殖民发展”和“合作事务”入口。保留 FAQ、值班官、跑马灯、切换原版通讯和 DevMode 开发者入口。
  6. 移除“办公室随舰队撤离”等与开局合作方向冲突的文案；关系变化后在下次进入主页刷新欢迎语和公告，不在阅读长文时突变。
- **验收标准**：
  - [ ] 主页区域按固定顺序出现：欢迎、权益概览、公告、两个入口、FAQ/值班官入口、跑马灯、底部辅助入口。
  - [ ] 欢迎语随中立/盟友语气变化，动态称谓和回退正确；不显示“敌对/中立/盟友”文字或当前好感度。
  - [ ] 权益概览仅显示四个高层分类，不包含 VEF 外部雇佣、具体成本、具体可用性标签或具体操作。
  - [ ] 公告最多一条，来自现有新闻池或正式 fallback；不出现第二套新闻系统。
  - [ ] 两个主要入口分别进入殖民发展与合作事务；合作事务默认资格许可，返回状态符合导航契约。
  - [ ] 原三张咨询卡已移除；FAQ、值班官、跑马灯、切换原版通讯和 DevMode 开发者入口保持可用。
  - [ ] 主页不显示生产能力状态、具体业务成本、当前共同目标、关系标签或好感度。
  - [ ] “办公室随舰队撤离”等冲突文案已移除或改写；1280×720 下长文案不压导航、不挤出主内容。
- **备注**：`COUI-COPY-01` 负责全量 Key/术语最终收敛；本任务先按 `07` 的 Key 表和动态参数实现结构，不等待文案润色全部定稿。

#### 1.3.12 `COUI-BIZ-01` — 资格/物资/任务/采办四业务页保留与回归

- **状态**：⬜ 待办
- **优先级**：T1
- **依赖**：`COUI-NAV-01`、`COUI-REL-01`；采办成本/权益展示需与 `COUI-COST-01` 对齐。
- **来源文档**：
  - [06_Business_And_Support_Pages.md](./ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md) §2.1～§2.4、§11.1～§11.4、§14、§15
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §3.6
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §9
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - `Source/DMSNF/ColonialOffice/Qualification/CpcbQualificationEvaluator.cs`
  - `Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeCpcbQualifications.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_MaterialAllocation.cs`
  - `Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeMateriel.cs`
  - `Source/DMSNF/ColonialOffice/Materiel/MaterielCatalog.cs`
  - `Source/DMSNF/ColonialOffice/Materiel/Designator_DMSNFMaterielDropPod.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_TaskUndertaking.cs`
  - `Source/DMSNF/ColonialOffice/Commission/CommissionBoard.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`
  - `Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeProcurement.cs`
  - `Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeProcurementSplit.cs`
  - `Source/DMSNF/ColonialOffice/Procurement/ProcurementSettlement.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ColonialOfficeBlocked.cs`
  - `1.7/Defs/ColonialOffice/**`（相关物资、采办与新闻 Def）
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ColonialOfficeBlocked.cs`
- **执行要点**：
  1. 资格许可保留 CPCB 五档记录、申请、发证和配额经济；中立/盟友可用，敌对封锁；向发展页提供只读能力证明状态。
  2. 物资配给保留配额、目录资格、批量步进、购物车/草稿、空投选址、取消选址恢复和取消不丢购物车；不增加盟友门槛。
  3. 任务承接保留委托板、任务发布、原版任务页跳转；不在办公室内承接/提交任务；不增加盟友门槛。
  4. 特许采办保留草案、签署、货柜、封缄清单、精确核验、结算和违约暂停；预览与实际结算使用同一收益计算；不增加盟友门槛。
  5. 四个页面均受敌对封锁和服务暂停规则影响，但不显示关系标签、当前好感度或当前共同目标。
- **验收标准**：
  - [ ] 资格许可：CPCB 五档记录与申请可用；条件失败有原因；发证与配额经济无回归；发展页可读取能力证明状态。
  - [ ] 物资配给：配额、目录、批量步进、空投选址、取消选址恢复和购物车草稿保持无回归；中立可操作，无盟友门槛。
  - [ ] 任务承接：委托板刷新、选择、发布到原版任务页正常；办公室内不承接/提交任务；中立可操作。
  - [ ] 特许采办：草案/签署/货柜/封缄清单/核验/结算/违约链路无回归；预览与实际收益一致；中立/盟友可用。
  - [ ] 四个业务页在敌对时不可用；服务暂停时显示原因且按钮不可操作。
  - [ ] 四页均不显示关系文字标签、当前好感度或与操作无关的成本汇总。
  - [ ] `CO-010`～`CO-018` 已修复的配额、取消选点、收益保底、取整、数量下限、进度显示、空范围和派系过滤行为不回归。
- **备注**：支援页是第五个业务页，单独由 `COUI-SUPPORT-01` 验收；本任务标题中的“四业务页”是刻意拆分，避免与支援关系门槛混在一起。

#### 1.3.13 `COUI-VEF-01` — VEF 外部雇佣/合同独立区域

- **状态**：⬜ 待办
- **优先级**：T2
- **依赖**：`COUI-NAV-01`、`COUI-SUPPORT-01`
- **来源文档**：
  - [02_Relationship_And_Permissions.md](./ColonialOffice_UI_Framework/02_Relationship_And_Permissions.md) §6、§9
  - [06_Business_And_Support_Pages.md](./ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md) §8、§11.5、§15
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §2.8、§6（`COUI-GAP-10`）
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §9.11
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Integration/VefColonialOfficeBridge.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`
  - `Source/DMSNF/ColonialOffice/Integration/CommsTargetsFilter.cs`
  - `Source/DMSNF/ColonialOffice/Harmony/HarmonyPatch_Building_CommsConsole_GetCommTargets.cs`
  - `Source/DMSNF/ColonialOffice/Harmony/HarmonyPatch_Faction_TryOpenComms.cs`
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. VEF 外部雇佣/合同作为支援页 `External` 独立区域，不并入 DMSNF 支援服务，不进入主页结盟权益概览。
  2. VEF 未启用时隐藏外部区域，不保留空的 External 子页；VEF 启用但无可用 Hireable 时显示正式空状态。
  3. 通过 `VefColonialOfficeBridge` 反射打开 `Dialog_Hire` / `Dialog_ContractInfo`；不修改 VEF 关系逻辑，不额外添加盟友门槛。
  4. 敌对时整页封锁因此不可用；中立/盟友按 VEF 自身规则可用；VEF 未启用/没有可用对象时无红字。
  5. 保留通讯台去重：有 VEF 时移除与办公室重复的雇佣/合同入口，其他派系通讯不受影响。
- **验收标准**：
  - [ ] VEF 未启用：支援页不显示 External 区域或空子页；主页无 VEF 权益；无红字。
  - [ ] VEF 启用且有可用 Hireable：External 区域显示新订雇佣/合同管理入口，并可打开对应 VEF 窗口。
  - [ ] VEF 启用但无可用 Hireable：显示正式空状态，不显示误导性按钮或 DMSNF 支援内容。
  - [ ] 中立/盟友均可按 VEF 自身规则使用，不额外要求盟友；敌对整体封锁。
  - [ ] 有 VEF 时通讯台无重复 DMS_Army 雇佣/合同项；其他派系通讯不回归。
  - [ ] DMSNF 不修改 VEF 类型/字段布局；VEF 缺失或反射失败时无未处理异常。
- **备注**：若 VEF 接口发生变化，应先记录到 `09`，不得在本任务中私自修改 VEF 或其关系门槛。

#### 1.3.14 `COUI-COPY-01` — 文案 Key、术语、中文回退与长度预算

- **状态**：⬜ 待办
- **优先级**：T1
- **依赖**：可立即开始 Key 清单与术语收敛；最终验收依赖 `COUI-NAV-01/02`、`COUI-HOME-01`、`COUI-DEV-01`、`COUI-BIZ-01`、`COUI-SUPPORT-01`、`COUI-VEF-01` 的 Key 清单冻结。
- **来源文档**：
  - [07_Copy_Terminology_And_Localization.md](./ColonialOffice_UI_Framework/07_Copy_Terminology_And_Localization.md) §1～§14
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §3.4、§6（`COUI-GAP-03`、`COUI-GAP-05`、`COUI-GAP-06`、`COUI-GAP-11`）
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §9.7
- **关联代码路径**：
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Home.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Development.cs`（预计新增）
  - `Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_MaterialAllocation.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_TaskUndertaking.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`
  - `Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`
  - `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeUIUtility.cs`
  - 如实现英文回退桥接：`Source/DMSNF/ColonialOffice/Shell/` 下的本地化辅助类（具体命名实现阶段决定）
- **执行要点**：
  1. 按 `07` §12 建立本轮全部 Key 清单：导航、页面标题、主页、权益、公告、发展页、基地范围、支援成本/状态/失败反馈、外部雇佣。
  2. 简体中文优先；新增 Key 必须有中文文本；英文环境缺失新 Key 时采用中文回退，不显示原始 Key 或空白，不要求逐句英文同步。
  3. 动态参数固定：欢迎语 `{0}` 派系名、`{1}` 领导人头衔；成本 Key `{0}` 为实际数额；占位符顺序跨页面不得交换。
  4. 统一术语：合作方/合作者、基地、配额点数、军事支援点数、军事增援/火力支援/商贸商队/舰队工人队、外部雇佣/合同。
  5. 清除关系标签和旧叙事：不出现“当前关系/盟友/未结盟/好感度总量”“提升好感度”命令式表达，移除“办公室随舰队撤离”等冲突文案。
  6. 检查 1280×720 下欢迎语、公告、支援不可用说明、成本行和长派系名的截断/换行；成本数字不换行、不丢失。
- **验收标准**：
  - [ ] 所有新增/变更 UI Key 在中文 Keyed 文件中存在，中文环境下无原始 Key、空值或明显错位。
  - [ ] 英文环境新增 Key 缺失时显示中文回退；不显示原始 Key、空白或不可理解文本。若实现需要辅助机制，应有确定性回退路径。
  - [ ] 不要求英文逐句与中文一致，但成本、关系状态和禁用说明回退后仍可理解。
  - [ ] 欢迎语、权益、公告、发展页、支援页术语与 `07` 一致；动态称谓缺失时回退“贵方代表”。
  - [ ] 所有成本行显示本次准确数值，不使用中文数字或“较高/较低”等模糊词；不显示当前好感度总量。
  - [ ] UI 不出现“敌对/中立/盟友”标签、`MustBeAlly` 或“未结盟”等旧关系文案。
  - [ ] “办公室随舰队撤离”等旧主页文案已移除或改写；主页、发展页、业务页的文案职责不越界。
  - [ ] 主要中文长文案在 1280×720 下不压导航、不溢出可滚动内容区；动态派系名过长时有截断或换行策略。
- **备注**：历史上 `EN-001` 的“中英键数差为 0”已完成，但 2026-11 新规则不要求未来新增 Key 继续补齐英文；本任务以 `07` 的中文回退为准，避免误把英文全量同步作为阻塞项。

#### 1.3.15 `COUI-VISUAL-01` — 视觉基线、GameFont/色板/描边/控件继承与视觉回归

- **状态**：⬜ 待办
- **优先级**：T0
- **依赖**：无硬依赖；页面应用需配合 `COUI-NAV-01`、`COUI-HOME-01`、`COUI-DEV-01`、`COUI-BIZ-01`、`COUI-SUPPORT-01`、`COUI-VEF-01`。
- **来源文档**：
  - `ColonialOffice_UI_Rework_TODO.md` §1.0
  - [ColonialOffice.md](./ColonialOffice.md) 的视觉、布局和 UI 实况章节
  - [DMSNF_ColonialOffice_Frontend_DevGuide.md](./DMSNF_ColonialOffice_Frontend_DevGuide.md)
  - [07_Copy_Terminology_And_Localization.md](./ColonialOffice_UI_Framework/07_Copy_Terminology_And_Localization.md) §1～§14
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeUIUtility.cs`
  - `Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Home.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_MaterialAllocation.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_TaskUndertaking.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`
  - 预计新增：`Source/DMSNF/ColonialOffice/Pages/Page_Development.cs`
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **执行要点**：
  1. 盘点现有 `ColonialOfficeUIUtility` 颜色、`GameFont` 层级、L 形角标、分割线、按钮、Tab、Tooltip、滚动条和悬停/选中态。
  2. 以 §1.0 的 token 表为唯一视觉基线：颜色只引用 `ColonialOfficeUIUtility`，不新增十六进制或 `new Color(...)`。
  3. 逐页检查主页、殖民发展、合作事务及支援页；只允许在现有页面结构上增量修改，不另建平行 UI。
  4. 逐项检查成本行、禁用态、支援不可用态、暂停态、危险态和空状态的颜色映射；不可用设备面板不得整块降低透明度，成本数值仍须可读。
  5. 保存 1280×720 前后截图，至少覆盖主页、殖民发展、合作事务/支援页和支援不可用态。
  6. 将视觉检查项同步到 `COUI-TEST-01`，确保视觉不是“看起来差不多”，而是可逐项核对的验收项。
- **验收标准**：
  - [ ] 所有颜色来自 `ColonialOfficeUIUtility` 既有 token；无未登记色值。
  - [ ] 仅使用 `GameFont.Tiny / Small / Medium`；无自定义字体文件。
  - [ ] 页面标题、正文、次级说明、URL、成本行和状态元信息的字体层级符合 §1.0.5。
  - [ ] L 形角标、分割线、按钮、Tab、Tooltip、滚动条和悬停/选中态符合现有视觉语义。
  - [ ] 支援服务面板可用/关系不足/条件不足/暂停/失败状态均有可见文字，颜色映射符合 §1.0.4。
  - [ ] 成本行标签、数值、不足/惩罚颜色符合 §1.0.4；不可用时成本仍可读。
  - [ ] 禁用按钮使用 `SpecDisabledBg` / `SpecTextMutedBlue`，不使用整卡降透明代替。
  - [ ] 未引入米色塑料、CRT 绿、霓虹紫粉、圆角网页卡片或新图标体系。
  - [ ] 已保存主页、发展页、合作事务/支援页 1280×720 前后截图。
  - [ ] `COUI-TEST-01` 已包含视觉回归项。
- **备注**：本任务不是另做一套视觉设计；目标是守住现有风格、明确可修改范围，并防止重构被做成重设计。

#### 1.3.16 `COUI-TEST-01` — 全量验收矩阵、回归与证据

- **状态**：⬜ 待办
- **优先级**：T0
- **依赖**：以上全部 COUI 任务完成，且 `COUI-VISUAL-01` 已完成、`COUI-GAP-08`/`COUI-GAP-09` 的开放范围有明确登记。
- **来源文档**：
  - [08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md) §1～§9
  - [10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md) §8、§13
  - [01_Information_Architecture.md](./ColonialOffice_UI_Framework/01_Information_Architecture.md) §7
  - [09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md) §5、§6
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/**`（所有页面、壳层、关系、范围、生产、支援实现）
  - `Source/DMSNF.Tests/**`（新增纯逻辑测试；延续现有测试项目）
  - `1.7/Defs/ColonialOffice/**`（新闻、物资、采办、相关 Def 数据）
  - `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
  - `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
  - `Source/DMSNF/Docs/ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md`（证据和场景映射）
- **执行要点**：
  1. 建立测试存档与场景：RimWorld 1.7、DMS Core、DMS_Army、单/多基地、中文/英文、Royalty 开/关、VEF 开/关、敌对/中立/盟友。
  2. 执行 `08` §3 全部关键场景和 §4～§9 的矩阵：IA/导航、关系权限、成本反馈、生产检测、发展页、业务页、空状态、中英文回退。
  3. 对纯逻辑新增/执行单元测试：导航状态、范围聚合、生产方面状态、关系状态、成本计算、服务状态；运行 `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj`。
  4. 保存验收证据：关系三态主页/支援截图、中立禁用且显示成本截图、敌对封锁截图、发展页五方面截图、范围管理弹窗、单/多基地切换、工作台/种植区变化前后、VEF 有无截图、中英文截图、无红字日志。
  5. 确认当前实现差异 P0/P1 已处理或明确登记；P2/后置项不得伪装为本轮已完成。
- **验收标准**：
  - [ ] `08` §3、§4、§5、§9 的关键场景全部通过；退出条件全部满足。
  - [ ] `COUI-VISUAL-01` 的视觉 token、GameFont、描边、控件、成本行和支援不可用态验收通过。
  - [ ] 没有任何关系文字标签或当前好感度总量泄漏。
  - [ ] 所有好感度/配额成本显示本次准确值，失败/取消/派发不完整反馈与实际扣费一致。
  - [ ] 五类生产方面检测与 `03`、`10` 一致；空范围不回退当前地图；家具不影响基本制造业。
  - [ ] CPCB 与发展页使用同一基地范围；CPCB 只提供能力证明状态，不在发展页重复判定。
  - [ ] 中立支援页可见且四个 DMSNF 服务不可用；盟友按条件可用；VEF 外部区域按 VEF 规则工作。
  - [ ] 无 DMS_Army、无 Royalty、无 VEF、无公告、无基地范围等边界状态均无未处理异常、红字或误导性按钮。
  - [ ] 中文界面可读；英文环境无原始 Key/空白，回退文本可理解。
  - [ ] 现有 ColonialOffice 主要业务链路（资格、物资、任务、采办、支援）无回归。
  - [ ] `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj` 通过；证据文件路径与测试结论记录在验收记录中。
- **备注**：`COUI-GAP-08`、`COUI-GAP-09` 如仍未决，必须在 `09` 中保留为开放问题并说明不阻塞项；不得用“看起来差不多”的方式验收未映射内容。

### 1.4 建议排期顺序

以下只是依赖驱动的建议顺序，不承诺日历日期；每个阶段内部可在不违反依赖的前提下并行。

> `COUI-VISUAL-01` 是贯穿 S0～S4 的横切验收任务：S0 建基线，各页面完成时即时检查，S4 做最终视觉回归；不能只在最后一次性补看。

| 阶段 | 顺序与并行建议 | 目标 | 完成门槛 |
|---|---|---|---|
| **S0 准备** | 确认基线、责任人、测试存档与 `09` 开放问题归属；启动 `COUI-COPY-01` 的 Key 清单；完成 `COUI-VISUAL-01` 的视觉基线和截图 | 避免实现中临时改框架或视觉风格 | 文档签字/裁决；测试环境可用；Key 表开始建立；视觉 token 表确认 |
| **S1 基础契约** | `COUI-NAV-01` → `COUI-NAV-02`；同时并行 `COUI-SCOPE-01`、`COUI-REL-01`；`COUI-COPY-01` 持续维护 Key | 壳层、范围、关系三个基础不再互相阻塞 | T0 基础任务可进入下游页面实现；空范围无当前地图回退 |
| **S2 语义与业务收敛** | `COUI-COST-01` → `COUI-SUPPORT-01`；并行 `COUI-PROD-02` / `COUI-PROD-03` → `COUI-PROD-01`；同时 `COUI-HOME-01`、`COUI-BIZ-01` | 关系/成本/生产模型和主要页面行为稳定 | 支援三态、成本结果、五方面状态、主页入口和四业务页回归通过 |
| **S3 页面完成** | `COUI-DEV-01`（依赖生产模型）；`COUI-VEF-01`（依赖支援页）；`COUI-COPY-01` 接入页面 Key | 完成发展页与外部区域，收敛页面文案 | 发展页和 VEF 外部区可单独验收；Key 清单冻结 |
| **S4 收敛验收** | `COUI-VISUAL-01` 最终视觉审计 → `COUI-COPY-01` 最终审计 → `COUI-TEST-01` 全量执行 | 达到本轮可交付状态 | `08` 全部关键场景通过；视觉回归通过；无标签/好感度泄漏；无原始 Key；P0/P1 项关闭或明确后置 |

**关键路径建议**：

1. `COUI-NAV-01` → `COUI-NAV-02`；
2. `COUI-SCOPE-01` → `COUI-PROD-02/03` → `COUI-PROD-01` → `COUI-DEV-01`；
3. `COUI-REL-01` → `COUI-COST-01` → `COUI-SUPPORT-01` → `COUI-VEF-01`；
4. 所有页面完成后 → `COUI-VISUAL-01` 视觉审计 → `COUI-COPY-01` 最终审计 → `COUI-TEST-01`。

### 1.5 开放问题与不在本轮直接实现的事项

- `COUI-GAP-08`：食品、服装、艺术等民用生产子分类与 CPCB 最终映射未定；当前可先实现五类顶层方面，但不得在本轮自行拆分类别或修改 CPCB 条件。等待 CPCB 重构决策。
- `COUI-GAP-09`：SpaceProject 节点到生产方面的映射未定；`COUI-DEV-01` 只实现 `NotMapped` 隐藏和已映射摘要，不展示未实装内容。
- CPCB 主基地/附加基地是否最终取消，当前按 `09` §2.6 保留主基地字段作为季度日历基准；若改变，应先更新 `09`、`10` 及本 TODO。
- VEF 反射接口兼容性由运行时检测承担；VEF 版本变化时先记录风险，不修改 VEF 自身关系逻辑。
- `CO-008` 的四个 TipCard 场景不在 `01`～`10` 的 2026-11 规格中，暂缓，待 UI 重构完成后重新确认是否保留。

### 1.6 RimSage 检索与绘制接口记录（2026-11-18）

| 任务 | 状态 | 结果 |
|---|---|---|
| `RIMSAGE-01` RimSage 官方索引重建 | ✅ 已完成 | RimWorld `1.7.5013 rev95`；C# 源文件 `11447`、类型索引 `12668`；Def XML `1562`、Def 索引 `13436`；旧索引备份至 `D:\PJ\RimSage_DB\backups\dist_1.7.5005_rev1082`。 |
| `RIMSAGE-02` 当前窗口绘制接口检索 | ✅ 已完成 | 当前游戏内窗口仍以 `Verse.Window` / `Verse.WindowStack` 为入口，`DoWindowContents(Rect)` 为内容绘制契约；自定义窗口框架使用 `Verse.IWindowDrawing` / `DefaultWindowDrawing`。当前绘制后端为 `UnityStubs.Gui.IGuiBackend` / `GuiBackend.Current`，由 `RimWorld.Imgui.ImGuiGuiBackend` 实现；`RimWorld.Imgui` 为当前 ImGui 后端命名空间。`Waylith.Windowing` 是独立原生窗口层，不是游戏内 UI 窗口 API。 |

关键路径：

- `Assembly-CSharp/Assembly-CSharp/Verse/Window.cs`
- `Assembly-CSharp/Assembly-CSharp/Verse/WindowStack.cs`
- `Assembly-CSharp/Assembly-CSharp/Verse/IWindowDrawing.cs`
- `Assembly-CSharp/Assembly-CSharp/Verse/DefaultWindowDrawing.cs`
- `UnityStubs/UnityStubs/Gui/IGuiBackend.cs`
- `UnityStubs/UnityStubs/Gui/GuiBackend.cs`
- `RimWorld/RimWorld/Imgui/ImGuiGuiBackend.cs`
- `Waylith.Windowing/Waylith.Windowing/IWindow.cs`
- `Waylith.Windowing/Waylith.Windowing/IWindowHandler.cs`
- `Waylith.Windowing/Waylith.Windowing/WindowOptions.cs`

接口要点：

- `Window.DoWindowContents(Rect inRect)` 仍是由派生窗口覆写的唯一内容绘制入口。
- `Window(IWindowDrawing customWindowDrawing = null)` 允许替换窗口背景、关闭按钮、分组和灰化等框架绘制。
- `IWindowDrawing` 当前方法：`EmptyStyle`、`DoWindowBackground`、`DoCloseButton`、`DoClostButtonSmall`、`BeginGroup`、`EndGroup`、`DoGrayOut`。
- `GUI.Window(...)` 只把窗口加入待处理队列；`GUI.ProcessPendingWindows()` 由 `ImguiDispatch` 执行，实际绘制通过 `GuiBackend.Current`。
- `IGuiBackend` 当前新增/保留的文字与绘制接口包括 `RegisterFont`、`UnregisterFont`、`DrawText`、`FillRect`、`PushGroup`、`PopGroup`、`BeginWindowContent`、`EndWindowContent`、`PushClipRect`、`PopClipRect`、`ScreenToGuiPoint`、`GuiToScreenPoint`、`GuiToDevicePoint`。
- `Waylith.Windowing.IWindow` / `IWindowHandler` / `WindowOptions` 是操作系统原生窗口层；不要把它们与 `Verse.Window` 混用。

---

## 2. 历史遗留与暂缓项

### 2.1 `CO-008` — TipCard 引导扩展（暂缓/待复核）

- **原状态**：⬜ 待办（旧版 TODO）
- **当前状态**：⏸ 暂缓；不纳入 2026-11 COUI 排期
- **优先级**：T3
- **暂缓原因**：本项来自旧 TODO，旧文中的“GAP-03”与本轮框架 `COUI-GAP-03`（支援页关系标签）不是同一编号事项；`01`～`10` 未定义以下四个 TipCard 场景。需在 UI 重构后由产品重新确认。
- **依赖**：2026-11 COUI 页面结构稳定后，再确认提示卡入口、触发时机和存档 flag。
- **来源文档**：本条历史草案；[DMSNF_ColonialOffice_Frontend_DevGuide.md](./DMSNF_ColonialOffice_Frontend_DevGuide.md) §10.2；新框架无对应条目。
- **关联代码路径**：
  - `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeTipCard.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`
  - `Source/DMSNF/ColonialOffice/Pages/Page_ColonialOfficeBlocked.cs`
  - 对应 `GameComponent` 的 seen flags
- **原草案验收标准（待重新确认）**：
  - [ ] 首次进资质 Tab 无任何证时提示“如何申请 CPCB”。
  - [ ] 首次打开征购页提示“合约季度周期 / 收益分配可调窗口”。
  - [ ] 首次打开支援页军事频道时提示“CPCB 数量解锁许可等级”。
  - [ ] 首次触发敌对封锁页时提示“如何恢复关系”。
  - [ ] 每个场景有独立存档 seen flag；关闭后不再出现。
- **结论**：保留需求文本，不删除历史；未完成产品确认前不计入本轮 COUI 进度。

### 2.2 历史遗留备注

- `CO-018` 的派系过滤已实现并实机验证，但原版特殊制作/发射调用路径仍建议后续做源码级抽查；该事项为 T3 复核建议，不阻塞本轮 UI 重构。
- `ColonialOffice.md` 与 `DMSNF_ColonialOffice_Frontend_DevGuide.md` 中仍保留旧六 Tab、旧主页三卡等当前实现描述；它们是现状参考，不是本轮目标状态。本轮不顺手修改这些文档，待代码实现后再同步。

---

## 3. 已完成 / 已验证历史

> 以下记录不再属于活动待办；保留用于回归基线、审计追溯与验收复现。

### 3.1 实机验证记录

- ✅ `VERIFIED-2026-10-18` — `xyzf2023` 分支殖民办公室合约征购、委托板、资格、物资、支援及 UI 修复实机验证通过。
- ✅ `CO-005`（T1）— ColonialOffice 全链路玩家实测
  - 验收标准：ColonialOffice 全链路 8 子项全部通过。
  - 关联文件：`Source/DMSNF/ColonialOffice/`
  - 备注：2026-08-12 Phase A 全部 12 子项（A-1-1~A-1-8 + L11~L14）玩家实测通过。
  - 子项验收：
    - ✅ A-1-1 研究阈值（CR-C1）— 新档无研究时 MN/SE/WP/PM 前置「❌ 未完成」，不可申请
    - ✅ A-1-2 研究阈值（CR-C1）— 完成 Electricity 但未完成 Machining 时 MN 显示部分满足，仍不可申请
    - ✅ A-1-3 CPCB 全流程 — 依次申请 BS→MN→SE→WP→PM，首次发证 +500，后续每季度持证×500
    - ✅ A-1-4 制作记录 CE/非 CE — 破片手榴弹品质计数与 CE 堆叠数量正确
    - ✅ A-1-5 征购保底修复 — 200 银合约军事 20% → 声望保底 1 点
    - ✅ A-1-6 敌对封锁 — DMS_Army 好感 -100 时主内容封锁页 + 导航灰显 + 跑马灯无文字
    - ✅ A-1-7 跑马灯 NEWS v4 — 开关开/关/敌对三态正确，8 槽位组合多样不重复
    - ✅ A-1-8 无 Royalty 降级 — 征购无军事第三行；后勤无工人队；无红字

### 3.2 已完成业务项
- ✅ `CO-007`（T2）— 火力支援 UI 恢复 + 后端接通（GAP-01）
  - 验收标准：① `FireSupportBriefUiEnabled = true` 打开且 UI 无红字 ✅；② 迫击炮 / 榴弹炮分段切换正常，KV 效果表刷新 ✅；③ 条件列表真实显示并通过/失败 ✅；④ 点击按钮进入真实选点，发起时按弹种扣配额（192～1024）并记录冷却 ✅；⑤ 已取消原版 LineOfSight 与请求者距离限制，远程可越视距/越距离选点 ✅；开始选点时自动关闭办公室 UI ✅；⑥ 作战支援设备面板原功能无回退 ✅；⑦ CE 环境下可正常生成炮弹（与 DMS 原版一致的非 CE 弹头回退路径）✅。
  - 关联文件：`Source/DMSNF/ColonialOffice/Pages/Page_Cooperation.cs`、`Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs`、`Source/DMSNF/ColonialOffice/Support/ColonialOfficeFireSupportEffectUtility.cs`、`Source/DMSNF/ColonialOffice/Support/ColonialOfficeFireSupportAmmo.cs`、`Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeSupportDeployments.cs`
  - 备注：2026-08-13 完成 Phase C-1 前端-only 占位模式；后续已接通后端：效果表动态读取 DMS Core `AirSupportDef`、发起时扣配额 + 记录 DMSNF 独立冷却、取消视线/距离限制、条件文案区分迫击炮/榴弹炮，并支持迫击炮多弹种选择；CE 兼容采用 DMS 原版同款非 CE 弹头回退路径；已完成 code-review 清理：移除 mock 与 legacy 方法、反射改缓存委托、克隆 `AirSupportComp_Bombard` 避免修改共享 Def、缓存 Def/弹种标签。

- ✅ `CO-009`（T3）— 工人队配额消耗调整
  - 验收标准：工人队申请价格由 32 配额点数调整为 1024 配额点数（DMS `favorCost` 4 × 256），文档与 UI 同步。
  - 关联文件：`Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportCosts.cs`、`Source/DMSNF/Docs/ColonialOffice.md`
  - 备注：2026-08-18 完成。

- ✅ `CO-002`（原 `WN-005`，T3）— 殖民办公室 UI 精修（Phase B 6 子项）
  - 验收标准（6 子项，Phase B 通过后定稿）：
    - B-1 顶栏右侧定居点控件长文案保护（超长春/俄/德语派系名 0.38 安全宽钳制 + "…" 截断 + Tooltip 全量）
    - B-2 主导航 Tab 字体自适应兜底（长译名超 0.92 均分宽时降 Tiny）
    - B-3 物资三栏纵向层次强化（购物车 2% alpha 提亮）
    - B-4 征购 55:40 右栏收益分配设备面板化（已含 DrawPanelChrome L 角标 + 描边，无需改动）
    - B-5 主页三卡悬停动效一致化（左 4px 竖条 0↔4px ease-out 0.12s 荧光衰减插值）
    - B-6 FAQ 条目分割线 78% 宽左边距 12% 对齐问句 "›" 起始
  - 关联文件：`Source/DMSNF/ColonialOffice/Shell/Dialog_DMSColonialOffice.cs`，`Page_Home.cs`，`Page_MaterialAllocation.cs`，`Page_ProcurementContract.cs`（Phase B 设计文档原位于本地 `.trae` 工作区，未纳入仓库）
  - 备注：2026-08-13 全部 6 子项人工目视验收通过。B-4 经核查已含 `DrawPanelChrome`，无需改动；B-3 验收标准中「顶栏类别选中态左 2px 暖铜微条」并入 B-5 统一为 4px 绿条动画方案，不再单独实现。

- ✅ `CO-006`（T3）— 跑马灯默认开关文档矛盾修复
  - 验收标准：`ColonialOffice_NewChat_Handoff.md` 中跑马灯默认开关描述统一为「默认 true」（与代码 `DMSNF_ModSettings.cs:27,37` 一致）。
  - 关联文件：`Source/DMSNF/Docs/ColonialOffice_NewChat_Handoff.md`
  - 备注：2026-08-02 已通过 CR-D1 完成。文档变更摘要表（L244）与末次构建记录（L285）两处「默认关」统一为「Mod 设置默认开」；UseDynamicDiplomaticRelations 默认关在同格备注已明确区分。

- ✅ `CO-001`（原 `WN-003`，T2）— 通讯入口与多页 UI 壳层
  - 验收标准：`DMS_Army` 经通讯台打开殖民办公室多页 UI；侧栏四分区 + 占位文案；VEF 存在时办公室内可开雇佣/合同窗且通讯台无重复项；无 VEF 时可打开且无红字。详见 [ColonialOffice.md](./ColonialOffice.md)。
  - 关联文件：`Source/DMSNF/ColonialOffice/`，`1.7/Languages/**/Keyed/DMSNF_ColonialOffice.xml`，`About/About.xml`（loadAfter USAC）
  - 备注：业务逻辑已落地（CPCB 评定/合约征购/物资配给/支援服务/配额经济均已完成），见 `CO-003`/`CO-004`。旧六 Tab 壳层与页面布局将由 2026-11 COUI 重构覆盖。

- ✅ `CO-003`（原 `WN-006`，T2）— CPCB 五档评定专页（资质只读）
  - 验收标准：顶栏或专页展示只读资质/配额。
  - 关联文件：`Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - 备注：已完成。`Page_QualificationNotice.cs` 实现了 CPCB 五档评定专页（左栏评定记录 + 右栏详情 + 底栏申请评定按钮）。

- ✅ `CO-004`（原 `WN-007`，T2）— 征购/兑换闭环
  - 验收标准：占位页替换为可玩最小闭环（交易或兑换入口 + 结算规则文档化）。
  - 关联文件：`Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`，`Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeProcurement.cs`
  - 备注：已完成。`Page_ProcurementContract.cs` 实现双栏征购 UI；`GameComponent_DMSNFColonialOfficeProcurement.cs` 季度首日 `ProcurementContractGenerator.GenerateDraft` → 签订 → `hasCalledShuttleThisQuadrum` 穿梭机 → `ProcurementSettlement.PayBaseContract` 离图结算链路完整。
  - 备注：2026-08-02 修复。小额合约军事分成换算不足 1 点时结算为 0（256 配额点/点声望，整数除法），全选军事且合约 <256 银时三项收益全空；改为军事比例 >0 时保底 1 点声望，见 `ProcurementSettlement.PayBaseContract`。

- ✅ `EN-001`（P3/T3）— 英文翻译补全（CR-T1，历史完成项，已从旧“待办”移入历史）
  - 验收标准：`1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml` 补齐 16 键后，PowerShell 解析中文 665 键 vs 英文键之差为 0。翻译文案由人工提供，不自动生成。
  - 关联文件：`1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`，[EN-001 翻译清单](./EN-001_Translation_Key_Gaps.md)
  - 备注：16 键分组：配额发放消息 ×3、开局配额场景 ×2、定居点申报与附属管理 UI ×11。2026-08-17 已补齐。详见 `Docs/EN-001_Translation_Key_Gaps.md`。
  - 历史口径说明：该项验收对应 2026-08 的“中英键数完全一致”要求；2026-11 新框架改为“中文优先 + 英文中文回退”，本轮不再要求为所有新 Key 补齐英文，见 `COUI-COPY-01`。
  - 2026-11-17 基线核对：当前中英文 Keyed 文件各解析出 726 个 Key；该数字只说明仓库现状，不作为未来新增 Key 必须同步英文的验收门槛。

### 3.3 2026-09-16 全量审计发现

> 2026-10-18 更新：`xyzf2023` 分支已完成实机验证，以下 `CO-010`～`CO-018` 均已修复并关闭；单项验收标准中未覆盖的外部路径保留在原备注。

> 来源：2026-09-16 对 `Source/DMSNF/ColonialOffice/` 的静态审计，重点覆盖配额点数、数量/计数、取整与 UI 显示一致性。

- ✅ `CO-010`（T1）— 火力支援在开始选点时就扣除配额与冷却，取消选点会白扣
  - 验收标准：只有真正确认目标并下令后才扣除配额、记录冷却；右键/ESC 取消选点不扣任何资源。
  - 关联文件：`Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs`（`TryBeginFireSupport` L275-L287、`FireSupportQuotaTargetingSource.OrderForceTarget` L557-L569）
  - 备注：已修复：扣费与冷却移入 `FireSupportQuotaTargetingSource.OrderForceTarget`，并重新检查服务暂停/配额；2026-10-18 `xyzf2023` 分支实机验证取消选点不扣费。

- ✅ `CO-011`（T2）— 物资空投提交后取消选址会丢失购物车并留下悬空订单
  - 验收标准：取消选址后购物车/草稿恢复，或保留到订单真正成功落地后才清空；`pendingStacks` 不残留。
  - 关联文件：`Source/DMSNF/ColonialOffice/Pages/Page_MaterialAllocation.cs`（`ExecuteSubmit` L1278-L1289）、`Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeMateriel.cs`（`BeginDropPlacement` L459-L478）、`Source/DMSNF/ColonialOffice/Materiel/Designator_DMSNFMaterielDropPod.cs`（L50-L53）
  - 备注：已修复：`ExecuteSubmit` 只快照并交给 `GameComponent`，`Designator` 取消/失败时保留快照，`Page_MaterialAllocation` 重开时回填；2026-10-18 `xyzf2023` 分支实机验证通过。

- ✅ `CO-012`（T2）— 征购收益预览的军事点缺少保底 1 逻辑
  - 验收标准：UI 预览与实际结算使用同一军事收益计算函数，包含 `Mathf.Max(1, ...)` 保底。
  - 关联文件：`Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`（L537-L540）、`Source/DMSNF/ColonialOffice/Procurement/ProcurementSettlement.cs`（L27-L30）
  - 备注：已修复：新增 `ProcurementPayoutMath` 供预览与结算共用，含军事保底 1；单元测试通过。

- ✅ `CO-013`（T2）— 收益比例调整使用全局 `GenMath.RoundRandom`，消耗游戏随机序列
  - 验收标准：UI 比例调整使用确定性取整，不调用全局 `Rand` / `GenMath.RoundRandom`。
  - 关联文件：`Source/DMSNF/ColonialOffice/Procurement/ProcurementSplitMath.cs`（L36-L38）
  - 备注：已修复：改用 `Math.Round(..., AwayFromZero)`，不再消费全局 RNG；新增确定性单元测试。

- ✅ `CO-014`（T2）— 合同生成调量可能把某行 `required` 减成 0 或负数
  - 验收标准：`TuneToTargetAg` 减少后 `required >= 1`；契约总额与结算不出现负数/异常。
  - 关联文件：`Source/DMSNF/ColonialOffice/Procurement/ProcurementContractGenerator.cs`（L160-L164）
  - 备注：已修复：新增 `ProcurementQuantityMath.ReduceRequiredToFit`，扣减后钳制 `>= 1`；单元测试通过。

- ✅ `CO-015`（T3）— 征购物资表未显示已交付/剩余进度
  - 验收标准：进行中物资表显示 `delivered/required` 或 `Remaining`，并与实际装舱数量一致。
  - 关联文件：`Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`（L403-L410）
  - 备注：已修复：进行中显示 `已交付 {0}/{1}`，新增 Keyed 中英文；单元测试通过。

- ✅ `CO-016`（T3）— 评定范围为空时条件列表为空，`AllMet` 视为全部通过
  - 验收标准：无有效评定地图/范围时不得申请 CPCB，UI 明确显示失败原因。
  - 关联文件：`Source/DMSNF/ColonialOffice/Qualification/CpcbQualificationEvaluator.cs`（L66-L70、L298-L308）、`Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`（L725-L739）
  - 备注：已修复：空范围返回失败条件，`AllMet(empty)=false`；新增 Keyed 中英文。

- ✅ `CO-017`（T3）— 反向解析目录条目按 `ThingDefName` 匹配，重复 `thingDef` 时会取错下标
  - 验收标准：`catalogEntries` 精确解析到对应 `MaterielCatalogEntryDef`，同 `thingDef` 多条目时不串位。
  - 关联文件：`Source/DMSNF/ColonialOffice/Materiel/MaterielCatalog.cs`（L293-L355）
  - 备注：已修复：`Offer` 记录 `CatalogEntryDefName`，反查改为精确按条目 defName 匹配；当前 XML 已校验。

- ✅ `CO-018`（T3）— 制作/运输仓发射记录未按玩家派系过滤（待确认调用路径）
  - 验收标准：CPCB 制作/发射条件只统计玩家派系行为；非玩家制作/发射不计数。
  - 关联文件：`Source/DMSNF/ColonialOffice/Harmony/HarmonyPatch_GenRecipe_RecordCraftedItem.cs`（L14-L40）、`Source/DMSNF/ColonialOffice/Harmony/HarmonyPatch_CompLaunchable_RecordTransportPodLaunch.cs`（L11-L17）
  - 备注：已按玩家派系过滤实现：制作检查 `worker.Faction`，发射检查 `parent.Faction`；2026-10-18 分支实测未发现非玩家记录；原版特殊调用路径仍建议后续源码级抽查。

### 3.4 关联审查问题

详见 [CodeReview 分表](./TODO_CodeReview.md)，属于 ColonialOffice 模块的条目：

- ✅ `CR-C1`（P0）— CPCB 资质研究完成判定阈值错误，Critical（2026-08-12 Phase A A-1-1/A-1-2 验证通过）
- ✅ `CR-L1`（P0）— 火力支援/工人队 TryGet null NPE（2026-08-12 Phase A A-1-5 验证通过）
- ✅ `CR-L2`（P0）— FairPawnGroupFill Rand.PushState 无 try/finally（2026-08-02 编译通过）
- ✅ `CR-L3`（P0）— 法令任务 RandomElement 空列表异常（2026-08-02 编译通过）
- ✅ `CR-L4`（P0）— MaterielEconomyRates 份额 >100%（2026-08-02 编译通过，归一化至 1.0；MaxPerOrder 当前无调用点）
- ✅ `CR-P1`（P1）— ModLister.CheckRoyalty 每 tick 调用（2026-08-02 改 ModsConfig.RoyaltyActive）
- ✅ `CR-P2`（P1）— CE 制作记录循环逐次字典操作（2026-08-02 批量更新）
- ✅ `CR-P3`（P1）— QuotaPerUnitForDef 遍历全部目录条目（2026-08-02 惰性缓存）
- ✅ `CR-P4`（P1）— CommsTargetsFilter 反射未缓存（2026-08-02 FieldInfo 缓存）
- ✅ `CR-X1`（P1）— Faction_TryOpenComms 完全跳过原生（2026-08-02 MCP 核验：原生无副作用，当前实现合理）
- ✅ `CR-T1`（P3）— ColonialOffice 中英文翻译键数不匹配（**追踪项：EN-001**，2026-08-17 已补齐 16 键）
- ✅ `CR-M1`~`CR-M7`（P2/P3）— ColonialOffice Minor 问题（2026-08-02 全部完成）

---

## 4. 相关文档

- 总索引：[ColonialOffice_UI_Framework.md](./ColonialOffice_UI_Framework.md)
- 信息架构：[01_Information_Architecture.md](./ColonialOffice_UI_Framework/01_Information_Architecture.md)
- 关系与权限：[02_Relationship_And_Permissions.md](./ColonialOffice_UI_Framework/02_Relationship_And_Permissions.md)
- 生产能力模型：[03_Production_Capability_Model.md](./ColonialOffice_UI_Framework/03_Production_Capability_Model.md)
- 主页：[04_Home_Page.md](./ColonialOffice_UI_Framework/04_Home_Page.md)
- 殖民发展页：[05_Development_Page.md](./ColonialOffice_UI_Framework/05_Development_Page.md)
- 业务与支援页：[06_Business_And_Support_Pages.md](./ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md)
- 文案、术语与本地化：[07_Copy_Terminology_And_Localization.md](./ColonialOffice_UI_Framework/07_Copy_Terminology_And_Localization.md)
- 验收与测试：[08_Acceptance_And_Test_Plan.md](./ColonialOffice_UI_Framework/08_Acceptance_And_Test_Plan.md)
- 已知差异与开放问题：[09_Known_Gaps_And_Open_Questions.md](./ColonialOffice_UI_Framework/09_Known_Gaps_And_Open_Questions.md)
- 实现契约：[10_Implementation_Contracts.md](./ColonialOffice_UI_Framework/10_Implementation_Contracts.md)
- 当前实现说明：[ColonialOffice.md](./ColonialOffice.md)
- 当前前端开发资料：[DMSNF_ColonialOffice_Frontend_DevGuide.md](./DMSNF_ColonialOffice_Frontend_DevGuide.md)
- 瑞士国际主义设计参考：[ColonialOffice_UI_Swiss_Design_Reference.md](./ColonialOffice_UI_Swiss_Design_Reference.md)
