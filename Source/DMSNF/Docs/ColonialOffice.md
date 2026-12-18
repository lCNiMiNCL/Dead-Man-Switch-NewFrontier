# 殖民办公室 UI（DMSNF）

> **文档性质：当前实现说明，不是视觉验收规范。** 本文记录旧 UI 的现状与历史效果；与 `ColonialOffice_UI_Rework_TODO.md` §1.0 或 `ColonialOffice_UI_Swiss_Design_Reference.md` 冲突时，以三风格规则文档为准。特别地，标题叠影、纤维纹理、双线、硬编码颜色、卡片化表述和字符化控件均为待收敛旧实现，不得作为新设计依据。

本文说明 **The Dead Man's Switch - New Frontier（DMSNF）** 模组内「殖民舰队殖民办公室」交互界面的**定位、行为、代码结构、当前 UI 实况与后续计划**。界面为 **暖调暗色夜间色板（v2.1，唯一规范色板）+ 直角 IMGUI** 壳层，含 **六分区导航（含主页）**、**主页 / FAQ / 值班官** 叙事入口。该功能属于 **DMSNF**，**不属于** DMS Core；不将 VEF 列为 `modDependencies`，雇佣/合同通过**运行时检测 + 反射**对接。

**文档同步**：2026-11-15 已更新「特许采办」改版：指定物品清单、特许采办货柜、DMS 货柜资产复用、无 Quest 的现有逻辑闭环；2026-12-17 文档收敛：按源码复核统计与状态，原交接/前端资料的独有细节并入正文。

**维护提示**：改代码前先读 **§2 / §4 / §6**；历史变更见根目录 [CHANGELOG.md](../../../CHANGELOG.md)。底栏跑马灯新闻生成的**分步教程**见 [跑马灯新闻生成机制.md](./跑马灯新闻生成机制.md)（含一步步添加新闻的实例）；历史代码审查记录见 [archive/TODO_CodeReview.md](./archive/TODO_CodeReview.md)。

---

## 1. 玩家侧行为

1. 殖民者使用通讯台，在目标列表中选择 **武装殖民舰队（`DMS_Army`）** 并发起通讯时，**不再**打开原版 `Dialog_Negotiation`，而是打开 **`Dialog_DMSColonialOffice`**（一体化联络终端风多页窗口）。
2. 其他派系通讯逻辑**不受影响**。
3. 若启用 **Vanilla Factions Expanded - Core**（包名 `oskarpotocki.vanillafactionsexpanded.core`）且 DMS Core 提供了对应的 `HireableFactionDef`：
  - 通讯台浮窗中 **移除** 与 `DMS_Army` 重复的 **VEF「雇佣」列表项**，以及指向 `DMS_Army` 的 **合同管理项**（避免与办公室内入口重复）。
  - 在办公室的 **「支援服务」** 页中，可通过 **新订雇佣** / **合同管理** 按钮，经反射打开 VEF 的 `Dialog_Hire` / `Dialog_ContractInfo`。
4. 未启用 VEF 时：办公室仍可打开；协作页按钮灰显，并显示说明文案。

---

## 2. 当前 UI 内容汇总（与实现对齐）

以下描述与 **当前仓库实现** 一致。**物资配给**、**特许采办**（草案/签署/特许采办货柜/封缄清单核验/结算）、**敌对封锁页** 等业务逻辑已接入 **`GameComponent`** 与对应 **`Page_*`**。**顶栏**已移除右侧指标卡；配额等数据在 **物资配给** 等业务页展示。Keyed **`Metric_*`** 仍保留供将来复用，**当前 UI 不引用**。

### 2.1 窗口与全局

| 项 | 现状 |
| --- | --- |
| 尺寸 | `InitialSize` **1280×720**；`Margin` 为 **0**（整窗自绘）。 |
| 安全区 | 相对 `inRect` **左右各 32px、上下各 24px** 收缩后布置主体，净区约 **1216×672**。 |
| 垂直分区 | **网址栏 26px**（`UrlBarHeight`）→ 间距 **8px** → **顶栏 96px**（`HeaderHeight`）→ 间距 **8px** → **主导航 40px** → 间距 **8px** → **主内容区**（`mainH = safe.height - UrlBar - Header - Nav - Footer - 4×SectionGap`，下限 **120px**；其中 **四处** `SectionGap` 对应网址栏后、顶栏后、导航后，以及 **主内容区与底栏之间的 8px**）→ **底栏跑马灯 24px**（`safe.yMax - FooterHeight` 起画，不与主内容重叠）。 |
| 背景与装饰 | 全窗 **暖调暗色 v2.1**（`ColonialOfficeUIUtility`）：窗底 **`ColWindowBg` `#0D1018`**、分割线 **`SpecDivider` `#2E343D`**、次级字 **`SpecTextMutedBlue` `#889196`**、跑马灯字 **`SpecMarqueeText` `#4E5868`**（相对 v2 冷灰蓝微调）；安全区四角 **L 形 1px 描边**（`SpecDivider`）。**无**全窗扫描线、**无**主内容/遮罩层稀疏噪点装饰。 |
| 时间 | 打开窗口时暂停、关闭后恢复原时间速度（与既有 `Window` 行为一致）。 |

#### 2.1.1 网址栏与底栏跑马灯（与实现对齐）

- **网址栏**：背景 **`ColWindowBg`**，**顶边与底边各一条** `SpecDivider` 横线。**左侧**：地址由代码拼接 **`cf://colony-office/`** + 路径段（小写 ASCII，尾 `/`），与 **`ColonialOfficeSection`** 对应：`home/`、`qualifications/`、`materiel/`、`tasks/`、`procurement/`、`support/`；**`GameFont.Tiny` + `Widgets.Label`**，字色 **`SpecTextMutedBlue`**，**`GUI.BeginGroup` 裁剪**；地址区最大宽度为 **`rect.width - rightBlockW - 左缘 padding`**（`rightBlockW` 由右侧 **三枚**操作区宽度与 **`UrlBarActionGap`（16px）× 2** 间距累加，较原四键布局 **URL 可视区略宽**）。**右侧**（自右向左）：**关闭**（`UrlBar_Close` + `UrlBar_CloseTip`）、**主页**（`UrlBar_Home`；点击时 **`ClearUrlBarHistory`**、**`ResetHomeToLanding`**、**`NavigateToSection(Home, recordHistory:false)`**；非「已在主页门面」可用，悬停 **`SpecStatusGreen`** 插值）、**上一页**（`UrlBar_Back`；**`List<UrlBarHistoryFrame>`** 栈非空时可点，悬停军绿；栈空字色 **`SpecDisabledBg`**、**无** Tooltip、**无**命中）。单钮命中盒宽度为 **`Text.CalcSize` + 16**（左右各 **8px** 内边距），与 **`Widgets.ButtonInvisible`** 对齐；关闭钮暖铜 **`SpecWarmCopper` → `SpecWarmCopperHover`** 由 **`urlCloseHoverVisual`** 插值（`unscaledDeltaTime*12`）；主页/上一页悬停插值字段 **`urlHomeHoverVisual` / `urlBackHoverVisual`**。历史帧为 **`UrlBarHistoryFrame(Section, HomeSub)`**（非 Home 时 `HomeSub` 存 `Landing` 且仅在回到 Home 时忽略）；在 **主导航 Tab 切换**、**`NavigateToSection`**（FAQ 跳转）、**`BeginDutyOfficerView` / `BeginHomeLandingView`** 于目标帧与当前帧不同前 **`TryPushHistoryBeforeTransition`**；**`ApplyHistoryFrame`** 弹栈恢复；**`PreOpen` / `PostClose` / 主页键** 清空栈。不嵌入自定义字体文件。
- **底栏跑马灯（官网新闻）**：
  - **产品定位**：DMS_Army **官方门户网站**底栏滚动公告；文案以舰队/殖民办公室为主语，服务舰队对外叙事（**非**中立截获电讯、**非**教程口吻、**不写**具体游戏数值）。
  - **功能开关**：**`DMSNF_ModSettings.colonialOfficeMarqueeEnabled`**（**默认 `true`**）；模组设置 → **新边疆** → Keyed **`DMSNF_Mod_Settings_ColonialOfficeMarquee`**；运行时 **`DMSNF_ModSettings.ResolveColonialOfficeMarqueeEnabled()`**；**`ResetToDefaults`** 重置为开。**关闭**或 **§2.5.8 敌对**时：仍绘 **24px** 条带（**`ColWindowBg`** + 顶线），**不绘任何文字**。
  - **动态外交关系检测**：**`DMSNF_ModSettings.useDynamicDiplomaticRelations`**（**默认 `false`**）；Keyed **`DMSNF_Mod_Settings_UseDynamicDiplomaticRelations`**；开启后跑马灯**单派系槽位**面向友好与中立派系（排除敌对/海盗，**Renegades 例外**），按好感分流 Friendly（Ally/好感≥75）/ Neutral；关闭时单派系槽位排除敌对派系（**Pirate/Renegades 例外**，走专属池）、Friendly/Neutral 池合并按「敌对/非敌对」选池。双派系槽位两种模式均按目标关系选池（默认模式 Friendly/Neutral 合并）。
  - **组装时机**：**`PreOpen`** 末尾 **`RebuildMarqueeText()`** → **`ColonialOfficeMarqueeText.BuildMarquee`** 写入 **`marqueeBuiltText`**，并重置 **`marqueeTextWidth` / `marqueeOffset`**；**`PostClose`** 置 **`marqueeBuiltText = null`**。**`DrawFooterMarquee`** 在开关关闭时提前 return（仅条带）。
  - **语料（Def 驱动）**：Keyed **`DMSNF_ColonialOffice_Marquee_NEWS_{A-K}_{01-06}`**（**§5** NEWS 体系，28 条，条目由 **`NewsEntryDef`**（`Def/NewsEntryDef.cs`）承载，注册于 **`1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`**，按 **`NewsScene`**（Fleet/Army）× **`NewsCategory`**（Friendly/Neutral/Hostile/PirateOnly/RenegadesOnly）经 **`BuildNewsPool`**（`DefDatabase<NewsEntryDef>` 查询）聚合为池）+ 固定开头 **`Marquee_Opener`** + 兜底 **`Marquee_Idle`** + 运行时 **`Faction.Name`**。**第三方扩展**：① 纯 XML 追加 `NewsEntryDef` 节点 + 语言键（推荐，零代码）；② 运行时向 **`ColonialOfficeMarqueeExtension.ExtraNewsKeys`** 追加 Keyed 键（Harmony 预留钩子，适用于动态场景）。旧 **`Pattern_*`** 句型已由 NEWS 取代（含旧 **1-1** / **Fallback**），全部**保留于 XML 作注释备份**。DMS 侧优先 **`ContactFaction`**（**`IsDMSArmyFaction`**），否则 **`FirstFactionOfDef(DMS_Army)`**；仍无则回退 **`DMSArmyFactionUtil.DMSArmyFactionDef.LabelCap.Resolve()`**。**原版/DLC 他派系**仅 **`FirstFactionOfDef` 非空** 时入池（**不**用 Def 标签冒充）。可选 DLC：**`GetNamedSilentFail`**（`Empire`、`HoraxCult`、`Entities`、`TradersGuild`、`Salvagers`）。**加载期校验**：`NewsEntryDefValidator`（`[StaticConstructorOnStartup]`）逐条检查 key **非空 / 去重 / 语言文件存在性**（`LanguageDatabase.activeLanguage.HaveTextForKey`），第三方 Def 错 key 立即 `Log.Error` 提示。
  - **组装规则（与实现对齐）**：**`Marquee_Opener`** 固定开头；槽位选派系为**确定性洗牌**（候选 Fisher-Yates 打乱后顺序取，候选充足时槽位内派系唯一）；**单派系槽位 ×4** 从 Fleet 池抽取（**`ResolveFleetPool`**：默认模式 Friendly 合并 Neutral；动态模式按好感分流，`Translate(target.Name)`）；**双派系槽位 ×4** 从 Army 池抽取（**`ResolveArmyPool`**：默认模式 Friendly 合并 Neutral；动态模式友好 → `ArmyFriendlyNews`、中立 → `ArmyNeutralNews`，其余回退 `ArmyHostileNews`，`Translate(dmsFac.Name, target.Name)`）；**`ResolveCategoryFor`** 按目标关系分类（Pirate → PirateOnly；**Renegades（`DMSRC_RenegadeClan`）→ RenegadesOnly**；其余敌对 → Hostile；非敌对 → Friendly（默认）或 Friendly/Neutral 分流（动态））。仅剩固定开头（无任何语料）→ 追加 **`Marquee_Idle`**。多句 **`Rand` 洗牌**后以 **`"    |    "`** 拼接。
  - **绘制**：**`GUI.BeginClip`** 内 **`GameFont.Tiny` + `Widgets.Label`** 将整段横向平铺 **`MarqueeTileCount`（3）份**；间距 **`marqueeTextWidth + rect.width * MarqueeTileGapWidthFactor`**（**`= 1`**）；**`Text.WordWrap = false`**；**`marqueeOffset += Time.unscaledDeltaTime * scrollPps`**：悬停 **`MarqueeScrollPixelsPerSecondHover`（60f）**，否则 **`MarqueeScrollPixelsPerSecond`（20f）**；字色 **`SpecMarqueeText`**。缓存为空时 **`RebuildMarqueeText()`** 兜底。

### 2.2 顶栏（全宽左对齐 · 96px）

- **高度与背景**：**96px**（`HeaderHeight`）；背景 **`SpecBarBg`**，底边 **`SpecDivider`** **1px** 横线。**暖调暗色 v2.1**、军徽资源路径、标题暖铜叠影逻辑与既有实现一致。
- **水平**：三行文案与安全区 **左缘**对齐（即窗体 **`SafePadH` 32px** 后）。有军徽时 **48×48** `Textures/UI/DMSNF_ModIcon.png`（`ContentFinder`，缺失则不画）；**图标右缘至标题文本起点**间距 **10px**。
- **垂直**：左侧三行间距固定：**第一→第二 6px**、**第二→第三 4px**（`y3 = y2 + contactH + 4`，**不**随右侧双行抬高）。顶栏内总高 **`row1 + 6 + Max(contactH+4+statusH, row2RightH)`** 用于垂直居中，避免画出导航区。右侧定居点控件在 **`y2`** 起独立绘制，行高 **`MeasureHeaderSettlementRightHeight`**。
- **第一行**：Keyed **`DMSNF_ColonialOffice_WindowTitle`**（含 ◈ 与中英正文）；**`DrawColoredLabel` + `GameFont.Medium`**（`MiddleLeft`），正文色 **`SpecTextTitle` `#E6ECF2`**；阴影为向右下各 **1px** 的 **`SpecWarmCopper`** 低 alpha（约 **0.35**）叠字。军徽与标题 **同行**：标题矩形与第一行块 **垂直居中**（`MiddleLeft`）。
- **第二行**：左：**`DMSNF_ColonialOffice_Header_ContactLine`**（`{0}` = **`ContactFaction.Name`**）；右：**`DrawHeaderSettlementRight`**（两行、右对齐）：上行 **主要定居点**（只读）+ 多殖民地 **`变更申报 ▼`**；下行 **`管理附属定居点`** → **`OpenColonyScopeManagementDialog`**。宽度 **`MeasureHeaderSettlementRightWidth`** 动态计算。Tooltip：**`Header_AuditBaseSummary_Tip`** / **`AuditBase_SwitchPrimary_Tip`** / **`AuditBase_ManageAnnex_Tip`**。
- **第三行**：**`DMSNF_ColonialOffice_Header_StatusLine`**（Keyed，中英各一条）；**不承载游戏数据**（无配额、考察、特许采办进度）。**`GameFont.Tiny` + `SpecDisabledBg` `#4A5568`**（代码常量 **`SpecDisabledBg`**），非粗体。

### 2.3 字体

殖民办公室 UI **统一使用 RimWorld 内置 `GameFont`（Tiny / Small / Medium）**，经 **`ColonialOfficeUIUtility.DrawColoredLabel`**（底层 `Widgets.Label`），**不**加载模组内嵌 TTF/OTF。**`SafeSymbol`**（Tiny 宽度检测，`☐`/`☑`/emoji 等缺字形时回退 ASCII）位于 **`ColonialOfficeUIUtility`**。

### 2.4 主导航与底栏

- **六枚 Tab**（顺序）：**主页**、资质许可、**物资配给**、任务承接、特许采办、支援服务；各占一行内均分宽度；长译名超过均分宽 **0.92** 时降为 **`GameFont.Tiny`**（`Dialog_DMSColonialOffice` 缓存 `cachedNavTabFont`）。**默认打开主页**。切换到**不同** Tab 时，在改 `currentSection` 前 **`TryPushHistoryBeforeTransition`**（与 **`NavigateToSection`** 同源规则），并关闭 FAQ；主内容区播放 **`SectionSwitchDuration`（0.18s）** ease-out **`t*(2-t)`**：**alpha** `0.3→1`，**Y** `+6px→0`（`DrawMainContent` 内 `BeginGroup`）；再点当前已选 Tab **不**重播。
- **选中态**：Tab 底缘 **2px** **军绿色**（`#6B8E5A`）强调条；悬停有轻微高亮/描边感。**无** Tab 级长 Tooltip（历史 `MainNav_Tip_*` 键已移除，FAQ/主页承担说明职能）。
- **底栏跑马灯**：实现细节见 **§2.1.1**（`GameFont.Tiny` + `Widgets.Label` + `BeginClip`）。

### 2.5 主内容分区（六 Tab 对应页）

| Tab（枚举） | 页面类型 | 当前内容概要 |
| --- | --- | --- |
| **主页** | `Page_Home` | **舰队形象区**（**140px**；**`Home_ShowcaseTitle`** + **`Home_ShowcaseWelcome`**）；**了解更多** 2 页档案（**`max(测算,200px)` 全高**、**仅门面外层** `homeScroll`、标题 **Medium**/正文 **Small**、**`PageTurnLeft/Right`** 翻页）；**关窗 / 网址栏主页** → **`ResetAboutArchive`**。**常见咨询** 三卡 + 点击 **FAQ**（见 **§2.5.3**）：遮罩与面板行为不变；FAQ 滚动区内 **条目间** 另有 **80% 宽**水平分割线（见 §2.5.3）；三卡分别传入 **`qualification` / `procurement` / `support`** 锚点以预设 **`faqScroll.y`**（占位数值，待文案定稿后校准）。FAQ **`tasks`** 锚点占位 **`540`**（§2.5.3），供未来条目跳转「任务承接」。**联络值班官** 军绿按钮进入 **主页内二级页**（立绘占位 `UI/Lin.png`，**无底栏署名条**；气泡左侧 **3px** **`SpecMilitaryButton`** 竖条；底栏 **`DrawDutyOptionButton`** 选项左侧 **`>`** 前缀，见 §2.5.3）；**水平推入** 动画。其下 **约 6px** 为 **`DrawLandingFooterRow`**：**全员** **`SpecWarmCopper`** **`GameFont.Tiny`** **「切换原版通讯」**（非 DevMode 时单行靠右；悬停 **`Home_SwitchVanillaCommsTip`**）；**`Prefs.DevMode`** 时二者 **靠右成簇**（开发者在切换左侧 **`linkGap`**），开发者打开 **`Dialog_DMSColonialOfficeDeveloper`**（**`DMS_Army`** 好感 ±10、物资配额 ±2000/清零、**「在任务列表生成舰队任务」** → **`ColonialOfficeDevQuestSpawn.OpenDevQuestListInQuestsTab`**（**`DMS_ProcessDocumentQuest`**、**`OpportunitySite_BanditCamp`**、**Biotech `PollutionDump`**、**Royalty 策展列表**，见 **`Dialog_DMSColonialOfficeDevQuestList`**），对齐原版 **`FactionDialogMaker.DebugOptions`** 与 **`QuestUtility.GenerateQuestAndMakeAvailable`**）。门面 **`contentH`** 恒 **`+LandingFooterExtraH`（28px）**。主页整体过高时 **垂直滚动**。 |
| 资质许可 | `Page_QualificationNotice` | **`MainAxisInset` 24px** 双栏（左 240px + 右详情）；**无**页内标题条、**无**定居点管理底栏（入口在 **§2.2 顶栏**）。**CPCB 五档**：左栏评定记录；右详情 **`DrawCornerLBrackets`** + 底栏 **申请评定**（**`BottomActionUsedWidth`** / **`BottomActionVerticalComfort`**）。见 **§2.5.6**。 |
| **物资配给** | `Page_MaterialAllocation` | **第三版三栏**。目录由 **`MaterielCatalogEntryDef`** XML 维护（**`1.7/Defs/ColonialOffice/DMSNF_MaterielCatalog.xml`**；CE 子弹 **`1.7/Mods/Combat Extended/Defs/DMSNF_MaterielCatalog_CE.xml`**，**LoadFolders** 按需加载）。顶栏**固定七类**（**技术资料**置顶 + 「武器」+「弹药」常显）；CE 仅决定 **`Ammo_*`** 是否进档，**不**再切换栏数。炮弹（如 **`Shell_HighExplosive`**、**`Shell_BlasterSmoke`**）在主目录 **`category=Ammo`**（弹药栏，非 CE 专属）。**`quotaPerUnit` / `maxPerOrder` 完全手写**；申领资格见 **§2.5.6**。原材料、织物与弹药栏 **Shift ±100 / Ctrl ±10**（**§2.5.4**）。 |
| 任务承接 | `Page_TaskUndertaking` | **双栏（左 220px + 竖分割线 alpha 0.25 + 右弹性详情）**；数据来源 **`CommissionBoard`**（`WorldComponent`）：每 **7 天**刷新 **3** 条委托配方（`QuestScriptDef` + `CanRun` 校验；Royal 槽候选见 **§4.2** **`ResolvedRoyalAutomaticBoardDefNames`**；Biotech 且 Def 存在时池内可含 **`CommissionKind.PollutionDump`**）；左栏顶 **28px** 条内 **`Tasks_BoardHeader`** + **`Tasks_NextRefresh`**；委托行高 **70px**；右栏 **DRAFT-ORDER**、Keyed 摘要（最多 6 行）、预估奖励虚线框、**发布任务至调度网络**（`QuestUtility.GenerateQuestAndMakeAvailable`，匪营 **`EnsureDmsArmyInvolvedForOffice`**）；**不**在此承接任务；底链 **打开任务标签页**。 |
| 特许采办 | `Page_ProcurementContract` | **双栏（左约 55% + 间距 24px + 右约 40%）**。左：**采办状态追踪**（季度内剩余天数、特别调拨提示、封缄清单、签署/调拨特许采办货柜）。右：**采办权益分配** ±10%、**军事支援接收人**（Royalty）、预期权益预览、确认。详见 **§2.5.9**。 |
| 支援服务 | `Page_Cooperation` | **v4 军事**：左导航 **164px**；商贸 **880**；军事 **760×2**（**战斗增援** 编群×规模 Segmented + 编成表；**火力支援** 第二张简报；**编群×规模** 受 **CPCB 持有数量** 解锁，见 **§2.5.7**；火力支援见 **§2.5.10**）；外部雇佣 **480**；后勤仍为旧卡。 |

### 2.5.1 主页子状态（`Dialog_DMSColonialOffice` 实例字段）

- **`homeSubViewTarget` + `homeSlideProgress`**：`Landing`（门面）与 `DutyOfficer`（值班官）之间 **时间驱动** 横滑：**进入值班官 0.3s**、**返回门面 0.2s**，两段均对线性进度使用 **ease-out** `t*(2-t)`（与进入曲线形状一致，仅 `HomeSlideEnterDuration` / `HomeSlideExitDuration` 区分时长；`homeSlideAnimFrom` / `To` / `StartRealtime` / `Duration`，每帧套 ease-out 后再 `Lerp`）。过渡中 **`0 < p < 1`** 时，**门面**子组内 **`DrawLandingScrollable` 之后** 叠 **`alpha = p * 0.15` 全屏黑矩形**（仅随门面平移的主内容区，**不**压暗顶栏/导航/跑马灯）；同区间对门面 **`GUI.enabled = false`** 防误触卡片。
- **FAQ**：`faqModalOpen` / `faqClosing` / `faqOpenStartRealtime` 等控制显隐与渐隐；`BeginDutyOfficerView` 会关闭 FAQ；`NavigateToSection`（含 FAQ 内「前往相关页面」）会关闭 FAQ。遮罩显示期间对 **顶栏、主导航、主内容区、跑马灯** 绘制包一层 **`GUI.enabled = false`**（网址栏除外），避免 IMGUI 穿透点到下层卡片或 Tab；`Page_Home.DrawConsultCards` 在 `FaqOverlayBlocksHomeChrome` 时亦关闭悬停高亮与卡片点击逻辑（双保险）。
- **切到其他业务 Tab 不重置** 值班官子状态；**仅 `PostClose`**（完全关闭窗口）时重置为门面并清空 FAQ/对话缓冲。

#### 2.5.2 文档别名与 `ColonialOfficeUIUtility` 常量（夜间 v2 对齐）

设计文档若出现 `SpecTextSecondary`、`SpecTextDisabled`、`SpecWarningAmber`、`SpecDangerRed`、`DrawCornerDecorations` 等别名，**代码中**应分别使用 **`SpecTextMutedBlue`**、**`SpecDisabledBg`**、**`SpecAmber`**、**`SpecDanger`**、**`DrawCornerLBrackets`**。军绿语义：`#5A7A4A` 为 **`SpecMilitaryButton`**（主按钮/深身份条），`#6B8E5A` 为 **`SpecStatusGreen`** / Tab 强调等。

**暖调暗色 v2.1**：在 v2 夜间色板基础上，将 **`ColWindowBg` / `SpecDivider` / `SpecTextMutedBlue` / `SpecMarqueeText`** 微偏向暖中性灰；其余色值与 v2 一致。**无** `DayMode` / 双模式。FAQ 遮罩压暗底色与 **`ColWindowBg`** 同源。主导航 Tab **选中态**底色为硬编码 **`(0.08, 0.1, 0.14, 1)`**，与 **`SpecBarBg`** 区分层次。**面板选中提亮**：**`SpecPanelBgHighlight` `#1A1F28`**（后勤商队卡片选中态等）。

#### 2.5.3 主页门面补充实现（形象区 / 档案翻页 / FAQ 分割线 / 锚点 / 值班官选项 / Dev 入口）

- **形象区 `DrawShowcase`**：**`ShowcaseHeight = 140`**；**`DrawLightGrid`** step **32** α**0.06**；**仅右下**十字准线（inset **16**、臂 **8**、α**0.10**）；军徽左 **12px** 垂直居中；文字区 **emblem 右缘 + 10px**；行1 **`Medium` + `SpecTextTitle`**（**`Home_ShowcaseTitle`**）、行2 **`Small` + `SpecTextMutedBlue`**（**`Home_ShowcaseWelcome`**，`CalcHeight` 多行），间距 **4px** 块垂直居中；**无**运行时派系名；**`[+ 了解更多]`** 右置垂直居中。
- **了解更多档案 `DrawAboutArchive`**：高度 **`max(两页测算, 200px)`**，**不封顶**；溢出由门面 **`DrawLandingScrollable`** 外层 **`homeScroll`** 滚动（**无**档案内 `ScrollView`）；主区 **Medium/Small**；翻页 **`PageTurnLeft/Right`**。
- **常见咨询三卡（D3）**：**`CardFixedH = 80`**；仅 **32×32** 图标 + 短标题（**不再**绘制 **`Home_Card*_Summary`**）；悬停 **`SpecPanelBgHighlight`** + 左侧 **`SpecStatusGreen`** 竖条由 **0 动画至 4px**（`GetEaseTowardTarget("homeCardStrip_"+i, hover, 0.12f)`，ease-out）；图标 **`DrawConsultCardIcon`**（优先 **`UI/ColonialOffice/ConsultCard_*`** PNG，缺失则 **`Widgets.DrawLine`** 矢量，`ConsultCardIconLineWidth = 2f`）；整卡 **`Mouse.IsOver`** 驱动图标 **`SpecTextMutedBlue` → `SpecWarmCopper`** 插值。
- **FAQ 面板**：**`body`** 内横向纤维纹理（**`FaqPanelFiberAlpha = 0.06`**，**`SpecDivider`**）；标题栏右 **`Home_FaqArchiveRef`**（**`Tiny`** + **`SpecDivider`**）；问句 **`›`** 仅来自 Keyed（代码 **不** 另画 bullet）；问句下 **双线**（实线 + 虚线）；回答左 **1px** 竖线。
- **值班官立绘**：**`Duty_PortraitCaption`** 绘制于 **24px** **`ColWindowBg` α0.5** 保护条内（叠于立绘之上）；底 **2px** 暖铜线不变。
- **FAQ 条目间分割线**：在 `BeginScrollView` 内容坐标内、相邻 Q&A 之间绘制 **1px 高** **`Widgets.DrawBoxSolid`**；水平宽度 **`viewInnerW × 0.8`**，左边距 **`viewInnerW × 0.1`**（左右各约 **10%** 留白）；颜色 **`SpecDivider`**，alpha **`0.45 × rowMul`**（与条目 **stagger** 一致），随列表滚动。
- **三卡 → FAQ 锚点**：**`Dialog_DMSColonialOffice.OpenFaqFromCard(int cardIndex, string faqScrollAnchor = null)`** → **`Page_Home.ResetFaqScroll`** 后 **`ApplyFaqScrollAnchorIfAny`**。占位映射：**`qualification` → 120**、**`procurement` → 260**、**`support` → 400**、**`tasks` → 540**（`faqScroll.y`，文案加长后需重测；**`tasks`** 供未来 FAQ「任务承接」条目跳转预留）。
- **值班官预设选项**：**`ColonialOfficeUIUtility.DrawDutyOptionButton`** 在标签左侧 **`Tiny`** 绘制 **`>`**；**`SpecStatusGreen`**，常态 alpha **0.45**、悬停 **1.0**；主文案仍在按钮内 **居中**（左侧为 **`>`** 预留列宽）。
- **主页底栏（开发者 / 切换原版通讯）**：**`LandingFooterExtraH = 28`**；值班官按钮后 **`y += buttonH + 6`** 再 **`DrawLandingFooterRow`**。**切换原版**：**`DrawTextLink`**（**`SpecWarmCopper` / `SpecWarmCopperHover`**），**`TooltipHandler.TipRegion`**（**`Home_SwitchVanillaCommsTip`**）；点击 **`Dialog_DMSColonialOffice.OpenVanillaCommsNegotiationAndClose`** → **`Dialog_Negotiation`** + **`FactionDialogMaker.FactionDialogFor`**（**`radioMode: true`**，**`SoundDefOf.RadioComms_Ambience`**），与原版 **`Faction.TryOpenComms`** 一致。**开发者**：仅 **`Prefs.DevMode`** 且与切换同排：**`GameFont.Tiny`** **`Text.CalcSize`** 实测宽度 + 水平 **`padH`**，二者 **右对齐成簇**（间距 **`linkGap`**），窄行时 **`clusterLeft`** 钳制；**`OpenDeveloperToolsDialog`** → **`Dialog_DMSColonialOfficeDeveloper`**（需 **`ContactFaction`** 仅作门面文案；调试好感对象为 **`DMS_Army`** 实例）。非 DevMode 时不绘制开发者链接，切换仍显示。

#### 2.5.4 物资配给：± 批量步进（修饰键）

- **适用控件**：中间目录每行的草稿 **− / +**，与右侧申领清单每行的 **− / +**（与 **`ColonialOfficeUIUtility.DrawSmallStepButton`** 同源外观）。
- **步长（默认栏）**：无修饰键 **±1**；**Shift** **±10**；**Ctrl**（Windows）或 **Command**（macOS）**±5**；**Shift+Ctrl 同时按下**取较大档（**±10**）。
- **步长（大宗栏）**：**原材料**（栏 1）、**织物**（栏 2）、**弹药**（栏 5，炮弹 + CE 子弹）：**Shift** **±100**、**Ctrl|Command** **±10**、否则 **±1**；同时按下 Shift+Ctrl 取 **±100**。由 **`MaterielCatalog.UsesBulkQuantityStep(categoryIndex)`** 判定；目录与购物车均按**该行物品所属分类**取步长（非仅当前选中顶栏）。
- 读取 **`UnityEngine.Event.current`**（点击时刻），与 RimWorld IMGUI 惯例一致。
- **减量下限**：草稿或购物车数量减去步长后 **≤0** 则结果为 **0**（购物车行 **移除**）。例：数量为 **4** 时 **Ctrl+减号**（步长 5）→ **0**。
- **增量上限**：仍受 **`MaxPerOrder`**（购物车 + 草稿合计）、**`materielQuota`**（购物车配额合计 + 全部草稿配额消耗 ≤ 结余）钳制；可增量少于步长时 **只增加可增部分**（不弹错）。
- **实现入口**：**`Page_MaterialAllocation.MaterielStepDeltaFromModifiers(int categoryIndex)`**；购物车批量加 **`AdjustCartLineQuantity`** 内按结余件数取 **`Min(步长, 空位, ⌊剩余配额÷单价⌋)`**。

#### 2.5.5 经济母尺 v0.1（策划参考，游戏内不互换）

殖民办公室三种资源 **不在 UI 中互相兑换**；下列兑率仅供特许采办结算、物资配给定价、支援服务标价、任务奖励等模块 **统一口径**。

**标准银当量（SE）**：与原版 **`MarketValue`（银）** 对齐，**1 Ag = 1 SE**。

| 符号 | 玩家可见名（简中） | 名义锚定 | 说明 |
| --- | --- | --- | --- |
| **Ag** | 白银 | 1 Ag = 1 SE | 原版商队/交易 |
| **Q** | 配额点数 | 1 Q = 1 SE（总账） | 物资目录单件扣费见 **`MaterielCatalogEntryDef.quotaPerUnit`**（XML 手写） |
| **M** | 军事支援 | 1 M = 256 Q = 256 SE | DMS Core **Royal Favor**；特许采办 UI 第三项文案为「荣誉点」，存档字段 **`militaryPercent`** |

**换算（心算）**

| 关系 | 比率 |
| --- | --- |
| Q : Ag | 1 : 1（仅总预算/发奖） |
| M : Q | 1 : 256 |
| M : Ag | 1 : 256 |

**标准采办期（满额基准，与 `Page_ProcurementContract` / `MaterielEconomyRates` 一致）**

| 资源 | 满额（100% 槽位） | 默认 50/30/20 实得 |
| --- | --- | --- |
| 白银 | 10 000 | 5 000 |
| 配额 | 1 200 | 360 |
| 军事支援 | 5 | 1 |

公式：`TotalQ = Σ(required × quotaPerUnit)` ≈ **`contractSilverValue`**；回报在穿梭机**离图后**按三项比例结算；首次结算额冻结并持久化剩余余额，未结清时安全续付（见 **§2.5.9**）。

**配额点数结余**：新游戏默认 **0**（`MaterielEconomyRates.DefaultQuotaBalance`）。**CPCB 经济**（`GameComponent_DMSNFColonialOfficeMateriel`）：首次发证 **+500** 配额点数（后勤部消息，`MaterielEconomyRates.CpcbFirstGrantBonusQuotaPoints`）；**每季度（15 天）第 1 天**发放 `持证档位数 × 500`（与特许采办演示常数无关）。Scenario 非 0 开局：`Integration/ScenPart_ColonialOfficeInitialQuota` + Def **`DMSNF_ScenPart_ColonialOfficeInitialQuota`**。季度切换与配额发放使用固定审计经度并按当地日判定，避免跨时区/读档时序偏差。

**物资配给定价（`MaterielCatalogEntryDef` XML，运行时唯一来源）**

- **配额单价 / 单次上限**：分别对应 XML **`quotaPerUnit`**（**可 <1，0.1 粒度，须 >0**；如 CE 弹药按配方成本 0.1/0.2/0.5）、**`maxPerOrder`**（≥1；启动时 **`MaterielCatalogEntryValidator`** 校验）。
- **申领资格**：XML **`qualificationRequirement`**（四类 **`QualRequirement_*`**）；运行时 **`QualificationRequirement.IsMet`** → **`Has(branch)`**。详见 **§2.5.6**。
- **维护文件**：主目录 **`1.7/Defs/ColonialOffice/DMSNF_MaterielCatalog.xml`**（文件头含价值兑换说明与 **MV×k / Q_period×α** 估算公式注释）；CE 弹药 **`1.7/Mods/Combat Extended/Defs/DMSNF_MaterielCatalog_CE.xml`**（仅 **`Ammo_*`**，勿收录飞升巨企等特殊弹种）。
- **第三方**：补丁追加 **`<DMSNF.ColonialOffice.MaterielCatalogEntryDef>`** 节点；须设 **`displayOrder`** 与 **`qualificationRequirement`**（余额按 `MaterielCatalogEntryDef.defName` 等稳定身份保存；仍建议保持 `displayOrder` 稳定以维持 UI 顺序，但顺序变化不应再导致余额串位）。
- **上架顺序**：**`displayOrder`** 升序，再 **`defName`**；**`MaterielCatalog.BuildOffers`** 过滤 **`thingDef` 缺失** 的条目。

#### 2.5.6 CPCB 与物资申领资格

**流程（玩家）**：在 **资质许可** 页完成 CPCB 考证（含 **BS 自持**）→ 写入存档 **`obtainedMask`**（**玩家派系全局**，非 per-settlement）→ **物资配给** 页按每条目录的 **`qualificationRequirement`** 判定灰显/锁定；申领时**只读**存档，**不**在加购或空投时重复跑地图条件。

**主要定居点 / 附属定居点**（玩家文案；存档字段仍为 `primaryAuditMapUniqueId` / `annexMapUniqueIds`）：**`GameComponent_DMSNFColonialOfficeColonyScope`**。

| 操作 | 入口 |
| --- | --- |
| 查看当前主要定居点 | 顶栏第二行右侧（只读，`AuditBase_PrimaryLabel` + 地名） |
| **变更申报**（换主基地） | 顶栏 **`变更申报 ▼`**（仅 **`PlayerHomeSettlementCount >= 2`**）→ **`OpenColonySwitcherFloatMenu`** |
| **管理附属定居点** | 顶栏 **`管理附属定居点`**（`AuditBase_ManageAnnexHeader`）→ **`OpenColonyScopeManagementDialog`** → **`Dialog_DMSColonialOfficeColonyScope`**（勾选列表） |
| Dev 同功能 | **`DevTools_ManageAuditBase`** |

**评定范围**：**`CpcbQualificationEvaluator`** 在 **主基地 Map + 已勾选 annex** 上聚合现场条件。**CPCB 证照**（`obtainedMask`）为**派系全局**，变更申报**不**撤证。多殖民地首次进资质 Tab 弹 **`AuditBase_Intro_*`**（`dmsnfSeenAuditBaseIntro`）。

**附属候选规则**（`ColonialOfficeColonyScopeUtility`）：扫描 **`Find.Maps`**；排除主基地；已勾选或图上有玩家殖民者/建筑则进列表；**`PocketMap`** 父级 Def 显示 **(口袋地图)**。无候选时见 **`AnnexMaps_Empty`**。

**顶栏布局注意**：左侧三行（标题 / 联络 / 状态）间距固定（`y3 = y2 + contactH + 4`）；右侧双行**不**抬高左侧 `y3`（`DrawHeader` 内 **`Max(leftStack, row2RightH)`** 仅用于顶栏内垂直居中总高）。**勿**再用 `row2TotalH` 驱动左侧第二行高度（曾导致间距撑开并侵占导航）。

**BS（自持经营）**：新游戏 **`obtainedMask` 默认 0**（不再进档默认 BS）；条件由 **`CpcbQualificationEvaluator.BuildConditions(BS)`** 检测：在 **主基地 + 已勾选 annex** 范围内，**至少一张**地图的 **`map.Biome.defName`** 不在禁止列表即通过（**OR** 逻辑；**非**要求全部地图均合规）。禁止：**`SeaIce`**、**`Underground`**、**`Undercave`**、**`Labyrinth`**、**`MetalHell`**；冰原、极端沙漠及 Mod 新 biome 默认允许。不检查 TileMutator。未通过时 UI 追加列出各纳入地图及其 biome。申请费用 **0**。旧存档已拥有的 BS 位保留。

**规则类型（XML `Class`，非 per-item C#）**

| Class | 语义 |
| --- | --- |
| **`QualRequirement_None`** | 始终可申领（如 **`MealSurvivalPack`**） |
| **`QualRequirement_Single`** | 须 **`Has(branch)`**（如药品 **`PM`**、武器 **`WP`**） |
| **`QualRequirement_AnyOf`** | 所列分支**任一**已获即可（如钢/铀/基础织物：**BS,MN,SE,WP,PM**） |
| **`QualRequirement_AllOf`** | 须**全部**已获（如 **`ComponentControlChip`**：**MN+SE**） |

**配表模板（维护 XML 时对照；禁止在 C# 按 `thingDef` 硬编码）**

| 品类 | 建议规则 |
| --- | --- |
| 生存食品 | **None** |
| 药品（`WakeUp` 等） | **Single(PM)** |
| 钢、铀、基础织物/皮革 | **AnyOf(五证)**（织物栏见上行；**Synthread 不上架**） |
| 高端原料、`Plasfiber`、`Polyester` | **AnyOf(MN,SE)** |
| 普通制造件 | **AnyOf(MN,SE)** |
| 稀有制造件 / 火控等 | **Single(SE)** 或 **AllOf** 按条 |
| 轻型武器（武器栏） | **Single(WP)** |
| 炮弹 / CE 子弹（弹药栏） | 炮弹 **AnyOf(WP,SE)**；CE 弹 **Single(WP)** |

锁定 Tooltip：**`Materiel_QualRequirement_Locked_*`**（显示 CPCB 名称，非演示档位）。

**实现文件**：**`Qualification/QualificationRequirement.cs`** 及 **`QualRequirement_*.cs`**；**`MaterielCatalog.Offer.QualificationRequirement`**；**`Page_MaterialAllocation`** 监听 **`ObtainedMask`** 变化后重钳草稿数量。分支配置加载时会校验 `AllOf`/`AnyOf` 至少包含一个合法子项，非法配置将被拒绝，不再被 `AllMet(empty)` 误放行；CPCB 条件与评定范围缓存会随证照、地图及殖民地状态变化而失效。

**策划估算公式（仅用于填 XML 前心算，见主 XML 注释）**

| 品类 | k | α（占一期配额收入 360Q） | 参考 hardMax |
| --- | --- | --- | --- |
| 食品与药品 | 1.25 | 0.35 | 40 |
| 原材料 | 1.0 | 0.25 | 200 |
| 织物 | 1.0 | 0.25 | 200 |
| 制造与工程（普通 / 稀有） | 1.1 / 0.6 | 0.18 | 25 |
| 武器 | 1.3 | 0.10（CE 武器栏 α 可另计 0.06） | 2 |
| CE 弹药 | 1.0 | 0.04 | 500 |

**CPCB 申请**：资质许可页申请评定**不消耗**物资配额点数（仅校验现场条件）。正式发证入口 **`TryGrantFirstTime`**（即时 500 配额点数）。

**CPCB 评定条件（`CpcbQualificationEvaluator`）**（五证**可乱序**申请；条件分为**研究完成**、**制作记录**、**时间/财富/发射**三类）：

| 档位 | 条件 |
| --- | --- |
| **BS** | 1) 纳入评定地图中 **≥1** 张 biome **不在**禁止列表（`SeaIce` / `Underground` / `Undercave` / `Labyrinth` / `MetalHell`）；2) 评定范围内至少一张地图已**经营 ≥30 天**；3) 评定范围内至少一张地图**财富值 > 30 000 白银** |
| **MN** | 1) `Electricity`；2) `Machining`；3) `Smithing`；4) 累计制作 **5 个**一般及以上品质的**破片手榴弹**（`Weapon_GrenadeFrag`；**CE 激活时改为 20 个**，CE 下该物为弹药、无品质，按堆叠数量计数） |
| **SE** | 1) `AdvancedFabrication`；2) `TransportPod`；3) 累计制作 **5 个高级零部件**（`ComponentSpacer`）；4) 至少**发射过一次运输仓** |
| **WP** | 1) `Gunsmithing`；2) `Smithing`；3) 累计制作 **5 把**一般及以上品质的**栓动步枪**（`Gun_BoltActionRifle`；**CE 激活时改为 3 把**）；4) **CE 激活时**额外累计制作 **200 发 .303 British 弹药**（`Ammo_303British_*` 任一弹种合计） |
| **PM** | 1) `DrugProduction`；2) 累计制作 **12 个医药**（`MedicineIndustrial`） |

**制作记录系统**：由 **`GameComponent_DMSNFColonialOfficeCraftingHistory`** 全局追踪玩家派系累计制作数（按 `ThingDef` + 品质分类），通过两个 Harmony Patch 自动记录：
- **`HarmonyPatch_GenRecipe_RecordCraftedItem`**：Postfix on `GenRecipe.PostProcessProduct`，每次配方完成时记录 `(defName, quality)`；按产物实际件数/堆叠数量（`product.stackCount`）计数，原版批量配方（如医药 x4）与 CE 多件配方均按件数累计。
- **`HarmonyPatch_CompLaunchable_RecordTransportPodLaunch`**：Postfix on `CompLaunchable.TryLaunch`，记录运输仓发射状态。

品质类物品（破片手榴弹、栓动步枪）区分「品质达标」（≥Normal）与「品质未达标」（<Normal）计数，UI 中分别显示进度；无品质物品（医药、高级零部件）全部视为达标。制作记录版本号（`craftingVersion`）纳入 CPCB 条件缓存指纹，制作完成后自动失效缓存。

**BS 兼容示例**：主基地温带 + annex 地下 → **过**（主基地符合）；主基地 SeaIce + annex 温带 → **过**（annex 符合）；全部地图均在禁止列表 → **不过**。已获 BS 后迁址至禁止 biome **不**撤证（派系全局 **`obtainedMask`**）。

#### 2.5.7 CPCB 数量与军事支援许可等级

**规则**：军事支援「编群 × 规模」解锁等级 = **已持有 CPCB 档位数**（`GameComponent_DMSNFColonialOfficeCpcbQualifications.ObtainedBranchCount`，**0～5**）；**与具体持有哪几档无关**（例如仅持 **PM** 亦为 **1 级**）。**0 档** = **0 级**（战斗增援全部编群/规模 Segmented **灰显**，`SpecDisabledBg`，无交互）。

| CPCB 数量 | 许可等级 | 解锁概要（战斗增援） |
| --- | --- | --- |
| 0 | 0 | 全部灰显 |
| 1 | 1 | 线列轻量、突击轻量 |
| 2 | 2 | +线列/突击标准、机动轻量 |
| 3 | 3 | +线列/突击加强、机动标准 |
| 4 | 4 | +机动加强、特遣加强（特遣仅加强规模） |
| 5 | 5 | 全部可用（特遣仍仅加强） |

**实现**：矩阵 **`ColonialOfficeSupportCombatPermitUtility`**（`Support/`）；当前等级 **`ResolveCurrentPermitLevel()`** ← **`GetSupportCombatPermitLevelOrDefault()`**；UI **`Page_Cooperation`** 编队/规模 **`enabledMask`** + 灰显 Tooltip（**`Support_CombatPermit_NeedLevel`** / **`InvalidCombo`**）；请求 **`ColonialOfficeMilitaryAidUtility.IsCombatCombinationAllowed`**。好感消耗恒 **-25**，不因等级减免。

**验收（DevMode）**：**开发者 → 打开 CPCB 档案调试**（**`Debug/Dialog_DMSColonialOfficeDevQualifications`**）Grant/Revoke，勿使用已移除的独立军事许可调试项。

**当前目录上架（`thingDef`，见 XML）**

| 栏 | 条目 |
| --- | --- |
| 0 食品与药品 | `Neuroglue`、`DMS_CombatRation`、`WakeUp`、`MealSurvivalPack` |
| 1 原材料 | `Steel`、`Plasteel`、`Uranium`、`DMSNF_Ceramet`、`Tungsteel`、`DMS_Ceramics` |
| 2 织物 | `Polyester`、`Plasfiber`（DMS 可制造）、`DevilstrandCloth`、`WoolMuffalo`、`Leather_Bluefur`（**不含**原版 `Synthread`，已从目录移除） |
| 3 制造与工程 | `ComponentIndustrial`、`ComponentSpacer`、`ComponentFireControl`、`Artifuscle`、`ComponentStamped`、`Neurocomputer`、`ComponentTransmitter`、`DMS_Schematic`、`ComponentControlChip` |
| 4 武器 | `DMS_TacticalPistol`、`DMS_PDW`、`DMS_AssaultPiercer`（**`MilitaryGun_Light.xml`**） |
| 5 弹药（常显） | 炮弹：`Shell_HighExplosive`、`Shell_BlasterSmoke`（主目录）；CE 激活时另含**常规弹种**：`Ammo_50AE_*`（FMJ/AP，qpu 0.1、上限 150）、`Ammo_338Lapua_*`（FMJ/AP，qpu 0.2、上限 150）、`Ammo_12Gauge_*`（鹿弹/EMP 弹，上限 18/9）、`Ammo_50BMG_*`（FMJ/AP，qpu 0.5、上限 90/60）、`Ammo_20x102mmNATO_*`（仅 AP，上限 27）、CE 破片手榴弹 `Weapon_GrenadeFrag`（qpu 11、上限 23）（`DMSNF_MaterielCatalog_CE.xml`，**不含空尖/燃烧/高爆/脱壳特殊弹**）；原材料栏另含 `Prometheum`（苯基液体燃料）、`FSX`（含胺乳化燃料）（`AnyOf(五证)`、Bulk、初始约 15/11 个） |

说明：**`DevilstrandCloth`** 为原版 def（非 `Devilstrand`）；**`Leather_Bluefur`** 为雪牛毛皮；**`DMSNF_Ceramet`** 在 NF **`DMSNF_Item.xml`**。武器 **`quotaPerUnit`** 按手工估值 MV×1.3 写入 XML。CE 子弹对应 DMS **`MiliGuns_CE.xml`** 中 **`AmmoSet_50AE` / `AmmoSet_338Lapua`**，不含 **`Bullet_*`**。

**军事支援获得（DMS Core 征募中介，不改机制）**：上贡按 **`RoyalFavorValue`**；攒 1 M 约需 **600～700 Ag** 当量独占件（与名义 8 Ag/M 的「发奖锚」分离）。

#### 2.5.8 敌对封锁页（`Page_ColonialOfficeBlocked`）

**触发**：玩家与 **`DMS_Army`** 关系为 **敌对**（`ColonialOfficeRelationUtility.IsPortalAccessBlocked()`）。仍可打开殖民办公室，但 **主导航 / 顶栏业务入口** 灰显禁用；主内容区绘制封锁页。**网址栏关闭钮** 始终可用。**底栏跑马灯**：敌对时仅保留 **24px** 条带（背景 + 顶线），**不绘制任何文字**（与 Mod 设置 **关闭跑马灯** 时条带表现一致，见 **§2.1.1**）。

**布局（主内容区 `body`）**

| 层 | 规格 |
| --- | --- |
| 整区背景 | **`SpecPanelBg`** 填满 `inRect`；四角 **`DrawCornerLBrackets`**，色 **`SpecDanger`**；**无**黑遮罩 |
| 双栏 | 左 **55%** / 右 **40%**；侧 inset **48px**；顶对齐 **64px** |
| 左栏 | 标题 **`Medium` + `SpecDanger`**；分割线 **`SpecDanger` α0.6**；原因 **`Small` + `SpecTextMutedBlue`**；主钮 **200×40 暖铜**；底链（切换原版 / 开发者）；页脚；可展开联络官对话（3px 军绿条 + `SpecBarBg`）；超出 **`BeginScrollView`** |
| 右栏 | 三张信息卡（`SpecBarBg`、左 **3px** `SpecDivider` α0.4、内边距 **16px**） |

**信息卡内容**

| 卡 | 标题 Keyed | 内容 |
| --- | --- | --- |
| 1 | `Blocked_Info_LockdownID` | `CF-WEB-LOCKDOWN-{quadrumKey}` |
| 2 | `Blocked_Info_EffectiveTime` | `GenDate.DateFullStringAt(TicksAbs, Vector2)`（**无** Keyed 日期模板） |
| 3 | `Blocked_Info_Recovery` | `Blocked_Recovery_Body`（含「立即恢复访问」） |

**交互**：底链可 **`OpenVanillaCommsNegotiationAndClose`** / **`OpenDeveloperToolsDialog`**；封锁页 **不** 受 FAQ 式 `GUI.enabled = false` 影响。

**与违约暂停区别**：**敌对** → 封锁页；**本季度违约** → 仍可浏览 Tab，业务 API 拒绝，**不**显示封锁页。

#### 2.5.9 特许采办页（`Page_ProcurementContract`）

**定位**：殖民办公室面向持证殖民地签发的**专项、额外、认证采办**。它与 DMS Core 的「舰队补给 / 补给合约」共存，但属于不同业务链：

- DMS 补给合约：原生 Quest、宽泛类别、常规后勤补给、原生奖励物资。
- DMSNF 特许采办：殖民办公室自定义合约、指定物品与数量、封缄清单、采办权益结算。
- 特许采办**不生成原生 Quest**，不进入 DMS 的任务池，也不复用 `DMS_SupplyChain` 的类别抽取。

**数据**：**`GameComponent_DMSNFColonialOfficeProcurement`**（草案/签署/货柜/核验/结算/违约）；**`GameComponent_DMSNFColonialOfficeProcurementSplit`**（三项权益比例 + **军事支援接收人**，允许 **100/0/0**）；**`ProcurementPayoutState`**（冻结首次结算义务并持久化剩余额度）；**`ProcurementContractGenerator`** + **`ProcurementBundleSelector`**；规模系数 **`DMSNF_ModSettings.procurementContractScale`**。

**草案生成**：
- **套餐池**：`1.7/Defs/ColonialOffice/DMSNF_ProcurementBundles.xml` 当前共 **10** 个 `ProcurementBundleDef`（**BS / MN / SE / WP / PM** 各 2 个，5 种主题 ×2）；CE 弹药扩展另见 `1.7/Mods/Combat Extended/Defs/DMSNF_ProcurementBundles_CE.xml`。
- 无 CPCB：空清单、`contractSilverValue = 0`，显示 `EmptyDraft_NoQual`；有 CPCB 但生成失败显示 `EmptyDraft_Failed`（`Page_ProcurementContract`，Keyed 中英文均含）。
- 候选池：玩家已持证主题对应的 **`ProcurementBundleDef`**；目标总行数在 `minTotalLines`～`maxTotalLines` 之间随机，槽位洗牌后从 `catalogEntries` 抽指定行；生成后立即形成**固定 Def + 固定数量**的采办清单。
- **填充兜底**：若 `filled.Count < bundle.minTotalLines`，则从剩余候选按 `weight` 换下一个套餐重试（`ProcurementBundleSelector.SelectAndFill`；全部套餐耗尽仍不足则返回空清单并 `Log.Warning`）。
- **银价锚定与调量**：以持证 `CpcbBranch` **最高档**（`ResolveHighestObtainedBranch`）的基础银价 × 地图财富系数 × `procurementContractScale` 得到 `contractSilverValue`；再由 `AllocateInitialQuantities` 配初始数量、`TuneToTargetAg` 调量收敛至目标银价（`ProcurementContractGenerator.GenerateDraft`）。
- 套餐内容只允许 DMSNF 专项物品（技术档案、认证机械件、自动机/火控湿件、特许军械、医疗保障等）；不得放回普通口粮、普通药品、基础织物、石材或通用补给。
- **UI 不显示套餐名**：当前界面不展示 `ProcurementBundleDef` 名称/主题；v1 仅按 `requiredBranch` 主题匹配。
- **规模系数生效时点**：`procurementContractScale` 仅在季度草案生成（`GenerateDraft`）时读取，修改后在**下季度首日**生效。

**货柜**：**`DMSNF_CharteredProcurementPod`** 复用 DMS 补给货柜的贴图、`DMS_SupplyPodIncoming` / `DMS_SupplyPodLeaving` 与 `DMS_LifterPlatform`，但使用 **`CompCharteredProcurementPod`** 独立核验封缄清单：

- 只匹配清单中的精确 `ThingDef`，不按 `ThingCategoryDef` 放行；
- 自动装填只指派清单指定物品；
- 检视面板逐项显示“已装 / 需求”；
- 所有条目均满足后才能点击「确认特许采办交付」；
- 交付只消耗清单要求的数量，多余物品在离场时退回；
- 货柜被摧毁或合约违约时，活动货柜会撤离并把本次采办判为违约。
- 库存口径：UI 库存显示与自动装填共用 **`ProcurementColonyInventory`**；`IsEligibleProcurementStock` 排除已销毁与被禁止（forbidden）的物品，保证两处一致。
- 原版装载对话框经 `HarmonyPatch_TransporterUtility_CharteredProcurement` 过滤：只显示封缄清单内的精确物品，殖民者候选为空；不修改 DMS 普通补给货柜。
- 原版装载 Gizmo 在特许采办货柜上隐藏；玩家只使用「装填特许采办清单」命令自动指派精确物品。Harmony 过滤作为第三方入口的防线保留。

**双栏布局**：**`MainAxisInset 24px`**；**55 : 40**；列间距 **24px**；面板 chrome 同前。

**左栏 · 采办状态追踪**：
- 标题 `Contract_MonitorTitle` + 状态徽章（待签署 / 执行中 / 已履行；`Tiny` 居中，完成态 `SpecStatusGreen`、其余 `SpecAmber`，底色同色 **α0.1**）；
- 剩余天数（`Procurement_DaysRemaining`）；
- `CharteredProcurement_Notice` 特别调拨提示；
- 封缄清单：行高 **44px**，**32×32** `DefIcon`、物品名 `Small`（悬停暖铜、点击 `Dialog_InfoCard`）、右侧数量列 `Tiny` 右对齐；进行中显示已交付进度；库存不足时数量列用 `SpecAmber`；
- 采办价值（`Procurement_ContractAg` / `ContractAgUnset`）与主按钮（**168×36**）：
  - 待签署：**签署采办合约**；
  - 执行中：**调拨特许采办货柜**（每季度 1 次）；
  - 已履行无按钮。
- 签署不要求库存；部署货柜前按**实际目标地图**复核库存。

**右栏 · 采办权益分配**：
- 白银 / 配额 / 军事（Royalty）各行 **±10%**，单项可至 0%；
- 可调窗口：`!违约 && !已履行 && !开始结算`；
- 点击「确认权益分配方案」写入 `ProcurementSplit`；
- 军事支援接收人：左 `Contract_MilitaryRecipient_Label`（`Tiny` / `SpecTextMutedBlue`），右为暖铜 `DrawTextLink` + `▼`，点击弹 **FloatMenu** 立即保存；**无肖像**。
- **候选池**：`ProcurementMilitaryRecipientUtility.EnumerateCandidates` 取 `PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoSuspended`（全地图 + 商队 + 旅行运输舱中的自由殖民者），并要求 `pawn.royalty != null`（`IsEligible`）。
- **默认链**：最近联络员 → 领袖 → 首个合格殖民者；`Dialog_DMSColonialOffice.PreOpen` 调用 `GameComponent_DMSNFColonialOfficeProcurementSplit.RecordOfficeNegotiator(Negotiator)` 记录联络员（仅玩家派系）供默认链使用；指定失效（`Contract_MilitaryRecipient_Invalid`）时清空并回退默认链。
- 预期权益预览与 `Contract_ExpectedHeader` 一致。

**流程摘要**：季度首日草案 → 签署 → 选择投放点并调拨特许采办货柜 → 精确清单自动/手动装填 → 全部条目满足并确认交付 → `ProcurementSettlement` 按白银/配额/军事三项余额结算 → 已履行。交付确认后结算与离场解耦，`ProcurementPayoutState` 可断点续付。

**投放规则**：调拨后进入 `Designator_CharteredProcurementPodDrop`，玩家在目标殖民地地图上指定 3×3 投放点；`DropCellFinder.SkyfallerCanLandAt` 校验安全落点，最终投放前再次复核目标地图库存。

**2026-11 改版要点**：
- 旧 `ProcurementShuttleDelivery`、`Designator_DMSNFProcurementShuttle` 与 `TransportShip` 状态已移除；
- 不再调用 `RoyalTitlePermitWorker_CallShuttle`；
- 货柜位置由玩家通过 `Designator_CharteredProcurementPodDrop` 在目标地图指定；
- 货柜可见标签为「特许采办货柜」，检视文本强调「特别调拨 · 封缄清单」。

#### 2.5.10 火力支援（后端已接通）

**当前状态**：依赖 **DMS Core**（`DMS_Call_MortarSupport` / `DMS_Call_ArtillerySupport` 等 Royalty 许可）与 **Fortified (FFF)**（`RoyalTitlePermitWorker_CallAirSupport`）。后端流程已接通，UI 显示第二张简报。

| 项 | 说明 |
| --- | --- |
| 玩家可见 | 支援服务 → 军事 Tab **显示「战斗增援」+「火力支援」两张 760px 简报**；火力支援含 Segmented / 效果表 / 条件清单 / 「请求炮击」按钮。 |
| 开关 | **`Page_Cooperation`** 内 **`FireSupportBriefUiEnabled = true`**（第二张简报已显示；原 mock/前端回退开关已移除）。 |
| 后端链路 | **`ColonialOfficeSupportPermitBridge.TryBeginFireSupport`**：检查条件 → 设置 Fortified Targeter → **发起时按弹种扣配额**（迫击炮 192～1024 配额点数 / 榴弹炮 512 配额点数）→ **记录 DMSNF 独立冷却**（读取 DMS permit `cooldownDays`）→ 进入选点。 |
| 派发复验 | 最终确认时重新检查工人/火力条件，在扣费前准备派发参数；已登记工人任务遇回调异常仍保留在役期限；外部派发异常后保留扣费并阻止同一选址器重复派发。校验地图与派发地图不一致时拒绝。 |
| 效果表 | **`ColonialOfficeFireSupportEffectUtility`** 优先读取 DMS Core `AirSupportDef`（`DMS_Mortar_Bombard` / `DMS_155mm_Bombard`）中的 `AirSupportComp_Bombard` 字段；Def 缺失时回退内置常量。 |
| 弹种 | 迫击炮开放 **高爆 / 燃烧 / EMP / 烟雾 / 灭火泡沫**；榴弹炮暂只开放高爆。不同弹种有不同配额消耗。 |
| 安全隔离 | 触发时通过克隆 `AirSupportComp_Bombard` 并临时替换 `AirSupportDef.comps` 来切换弹种，不再修改共享 Def 的原始弹头字段；触发后立即恢复原 comps 列表。 |
| CE 兼容 | 与 DMS 原版一致：**不切换到 CE 弹头**，继续使用原版/DMS 弹头。FortifiedCE 对非 CE 弹头会回退到 Fortified 原版发射路径，因此可像 DMS 原版 Royalty 火力支援一样在 CE 下正常工作。 |
| 视线/距离限制 | 已通过 `FireSupportQuotaTargetingSource` 覆写 `CanHitTarget` / `ValidateTarget` / `DrawHighlight` / `OnGUI` **取消原版 LineOfSight 与以请求者为中心的距离限制**；远程火力只受迷雾、厚屋顶约束。申请成功进入选点时自动关闭殖民办公室 UI，并保留原版目标高亮圈与“点击目标”提示。 |
| 条件文案 | 迫击炮 / 榴弹炮使用各自独立的条件 Keyed（`Support_Mortar_Cond_*` / `Support_Artillery_Cond_*`（显示名“榴弹炮”）），并新增 DMSNF 侧冷却条件。 |
| 本地化 | **`Support_FireSupport_*`**、**`Support_Mortar_*`**、**`Support_Artillery_*`** 等 Keyed 已补齐中英文。 |
| 勿混淆 | 战斗增援编成表中的 **`Support_CompGroup_Heavy_Entry_3_Role`**（「火力支援」角色名）等为 **编成文案**，与本节 **远程炮击** 功能无关。 |

#### 2.5.11 Royalty DLC 门控与解耦边界

**定位**：当前为 **「门控式解耦」**（无 DLC 时功能降级、隐藏不可兑现选项），**非**「架构式解耦」（零 Royalty 编译依赖）。**`About.xml`** 未将 Royalty 列为 **`modDependencies`**（强制依赖仍为 Biotech + DMS Core + FFF）；Royalty 为**运行时可选能力**，完整军事分成与工人队体验**建议启用 Royalty**。

**统一门控**：**`Integration/ColonialOfficeRoyaltyIntegration.cs`**

| 旗标 | 语义 |
| --- | --- |
| **`IsRoyaltyActive`** | `ModsConfig.RoyaltyActive` |
| **`SupportsMilitaryPayoutSplit`** | 特许采办第三项「军事支援」UI 与 `GainFavor` 结算 |
| **`SupportsWorkerTeam`** | 支援服务 · 后勤频道工人队 |
| **`RedistributeMilitaryPercentToSilverQuota`** | 无 Royalty 时将存档/草稿 `militaryPercent` 归零并按银/配额比例重分 |

**无 Royalty 时玩家可见行为**

| 模块 | 行为 |
| --- | --- |
| 特许采办 · 收益分配 | 不绘制军事行与军事预览；仅白银↔配额 |
| 特许采办 · 结算 | 不执行 `GainFavor`；`militaryPct`/`mGain` 为 0 |
| 支援 · 后勤 | 不绘制工人队卡；后勤频道视为 **Empty** |
| 委托接受 UI | 不显示头衔后缀；不展示 `QuestPart_GiveRoyalFavor` 奖励行 |

**有 Royalty 时（当前唯一交付通道）**

- 特许采办军事回报经 **`pawn.royalty.GainFavor`**，接收人见 **§2.5.9 军事支援接收人**；指定失效走默认链；全无受体 → **`Procurement_Payout_MilitarySkipped`**
- 工人队仍经 **`RoyalTitlePermitDef` / `DMS_WorkerTeam`** 与 **`ColonialOfficeSupportPermitBridge`**

**主窗体定居点 Map**：**`Dialog_DMSColonialOffice.PrimarySettlementMap`**（原 `DemoSelectedHomeMap`）；特许采办/支援/物资/定居点弹窗均引用此属性。

**残余风险（后续迭代）**

| 等级 | 风险 | 说明 |
| --- | --- | --- |
| **高** | 特许采办货柜资产依赖 | **`DMSNF_CharteredProcurementPod`** 复用 DMS 的贴图、skyfaller 与 **`DMS_LifterPlatform`**；DMS 若调整 defName、贴图或升降资产，需同步复核。 |
| **高** | 军事 M 无替代交付 | 无 Royalty 时 UI 已隐藏；Keyed/FAQ 仍可能提及荣誉点 |
| **高** | 许可桥接编译期绑定 | **`ColonialOfficeSupportPermitBridge`** 仍直接引用 Royalty Worker 类型 |
| **中** | 商贸头衔商队 | **`TitleAllowsTrade`** 在 `TitleRequiredToTrade != null` 时需 `negotiator.royalty` |
| **中** | 委托 Honor 奖励 | Royal 任务池已门控；vanilla 含 `QuestPart_GiveRoyalFavor` 的任务仍可能触达 |
| **低** | Keyed 与门控不同步 | FAQ/关于页等叙事文案待按能力旗标条件化 |

**后续扩展挂点**（当前未实现）：`ProcurementMilitaryPayout.Deliver` 策略接口、非许可版劳工投放、穿梭机着陆与 Royalty Worker 解绑。见计划 §3.6 / §7。

#### 2.5.12 初次引导提示卡片（`ColonialOfficeTipCard`）

通用非阻塞引导提示模板，用于页面首次访问时告知玩家隐藏功能。

**视觉**：
- 从容器右上角**侧边滑入**的叠加式卡片（不推动布局），右边缘抵容器右边界
- **4px 暖铜**（`SpecWarmCopper`）左竖条 + `SpecPanelBg` 背景 + `SpecDivider` 1px 描边
- 宽度 ≤ 320px 或容器宽 55%（取小），高度自适应（52px 起）
- 标题 `GameFont.Small` / 正文 `GameFont.Tiny`

**动效**：
- 入场 0.25s、退出 0.18s，ease-out `t*(2-t)`，X 轴滑动
- 内部 `Dictionary<string, float>` 自维护动画状态（独立于 `AnimStates`），`ClearState(tipKey)` 供窗口关闭清理

**存档**：单项 `bool` flag（`Scribe_Values.Look`），放对应 `GameComponent` 中

**关闭条件**：仅手动点击 `[×]`（悬停变 `SpecDanger`），无自动消失

**首发场景**：物资配给页「批量操作提示」— 告知玩家 Shift/Ctrl 修饰键 ± 快速增减

| Keyed 键 | 中文 | English |
| --- | --- | --- |
| `*_Tip_BulkStep_Title` | 批量操作提示 | Bulk quantity |
| `*_Tip_BulkStep_Body` | 按住 Shift 或 Ctrl 点击 ± 按钮可批量调整数量。 | Hold Shift or Ctrl while clicking ± to adjust quantity in bulk. |

**代码位置**：`Shell/ColonialOfficeTipCard.cs`（通用组件）、`Pages/Page_MaterialAllocation.cs`（首个调用点）、`GameComponents/GameComponent_DMSNFColonialOfficeMateriel.cs`（`hasSeenBulkStepTip`）

**复用方式**：其他页面在 `Draw()` 尾部调用 `ColonialOfficeTipCard.Draw(containerRect, tipKey, visible, title, body, accentColor)`，返回值 `true` 时标记已看。

### 2.6 全局控件与配色（规范节选）

- **设计定位与风格**：DMS_Army（武装殖民舰队）官方「**联络终端**」风格的一体化多页窗口；设计哲学为 **瑞士国际主义网格 + 复古未来 / 磁带朋克 CRT 终端**，单行「登记字段」、暖铜链接、无 Tab 级长 Tooltip；装饰边界：**无**全窗扫描线、**无**主内容/遮罩层稀疏噪点、**无圆角**。滚动条仍用 RimWorld 默认皮肤。
- 主操作按钮（含支援页 VEF 按钮）：**启用**时背景 **`#5A7A4A`**、悬停 **`#6B8E5A`**，字色 **`#FAF7F2`**；**禁用**灰底灰字。
- 小步进按钮（▲▼）：常态深底线框，悬停 **军绿** 填充。
- 规范色集中在 `ColonialOfficeUIUtility`（**暖调暗色 v2.1** 夜间深渊底 **`#0D1018`**、面板 **`#151A22`**、**`SpecPanelBgHighlight` `#1A1F28`**、分割线、主/次文本、暖铜链接、战术琥珀、危险红、跑马灯字色等；军绿 **`SpecMilitaryButton` / `SpecStatusGreen` / `SpecAccentMilitary`** 与 v2 一致）。
- **滚动条**：仍使用 RimWorld 默认 `BeginScrollView` 皮肤（**未**做像素级换肤/Harmony）。

---

## 3. 依赖与资源


| 项            | 说明                                                                                                                     |
| ------------ | ---------------------------------------------------------------------------------------------------------------------- |
| **Harmony**  | `brrainz.harmony`；**仅** `AutoFacilities/HarmonyPatches/AutoMiner.cs` 对 **`Assembly.GetExecutingAssembly()`** 调用 **`PatchAll`** 一次（勿在其它 `StaticConstructorOnStartup` 中重复 `PatchAll` 同一程序集，否则 Transpiler 会叠加损坏 IL）。殖民办公室模块的 Harmony Patch 包括：通讯入口 `TryOpenComms` / `GetCommTargets`、公平选兵 Transpiler、**制作记录** `GenRecipe.PostProcessProduct`、**运输仓发射记录** `CompLaunchable.TryLaunch`、任务策展 `PollutionDump` Transpiler。 |
| **DMS Core** | `DMS_Army` 派系与（可选）`HireableFactionDef` 等 Def 来自 Core；About 已声明对 `Aoba.DeadManSwitch.Core` 的依赖。                         |
| **Royalty**  | **不**写入 `modDependencies`；军事分成（`GainFavor`）、工人队、部分穿梭机着陆与委托 Honor 奖励经 **`ColonialOfficeRoyaltyIntegration`** 运行时门控（见 **§2.5.11**）。 |
| **VEF**      | **不**写入 `modDependencies`；**不**添加对 VEF 的 `csproj` 引用。                                                                  |
| **顶栏 / 主页军徽** | `Textures/UI/DMSNF_ModIcon.png`，路径 `UI/DMSNF_ModIcon`（`TryLoadColonialOfficeHeaderIcon`；主页形象区与顶栏共用占位）。 |
| **值班官立绘占位** | `Textures/UI/Lin.png`，路径 `UI/Lin`（`TryLoadLinPortrait`，缺失则不绘制立绘）。 |
| **字体**       | **无**模组内嵌字体；殖民办公室文本均 **`GameFont`**（见 §2.3）。 |
| **GameComponent** | 见 **`GameComponents/`**；均由 **`Game.FillComponents`** 反射挂载（**无** `GameComponentDef` XML）。**`Procurement`**：特许采办草案/签署/特许采办货柜/核验/结算；**`ProcurementSplit`**：三项比例 + **军事支援接收人**（`favorRecipientPawn`）；**`Materiel`**：**`materielQuota`** / **`TrySpendQuota`**；**`CpcbQualifications`**：**`cpcbObtainedMask`**（新档 **0**）+ **`ObtainedBranchCount`**（军事支援许可等级）；**`ColonyScope`**：主/附属 Map ID；**`SupportDeployments`**：工人队结束 tick；**`CraftingHistory`**：玩家派系全局制作记录（`craftingRecords` + `transportPodLaunched`，按 `ThingDef`+品质累计），供 CPCB 资质评定条件使用。 |
| **XML Def** | 物资目录 **`DMSNF_MaterielCatalog.xml`**（+ CE 子目录）；特许采办套餐 **`DMSNF_ProcurementBundles.xml`**、特许采办货柜 **`DMSNF_CharteredProcurement.xml`**（+ CE 子目录）；**`ProcurementBundleDef`** / **`MaterielCatalogEntryDef`** |
| **模组设置** | **`DMSNF_ModSettings`**：`procurementContractScale`（0.5～3.0）；**`colonialOfficeMarqueeEnabled`**（底栏跑马灯，**默认开**）；**`useDynamicDiplomaticRelations`**（动态外交关系检测，**默认关**）；物资配给 **`materielRestockIntervalDays`** / **`materielAllowanceMultiplier`**；**`ResetToDefaults`**（Keyed **`DMSNF_Mod_Settings_ResetDefaults`**） |


---

## 4. 代码结构

殖民办公室 C# 位于 **`Source/DMSNF/ColonialOffice/`**，按子文件夹分类（**102** 个 `.cs`、**21 403** 行，2026-12-17 实测，口径：`Source/DMSNF/ColonialOffice/**/*.cs` 递归、含空行；非空行 18 277）；**`DMSNF.csproj`** 使用 **`**\*.cs`** 通配编译，**移动文件不改命名空间**（仍以 **`DMSNF.ColonialOffice`** 为主；通讯 Harmony 为 **`DMSNF.ColonialOffice.Harmony`**）。完成度与耦合见 **§9**。

### 4.0 目录一览

| 文件夹 | 职责 |
| --- | --- |
| **`Shell/`** | 主窗体、分区枚举、子页接口、**`ColonialOfficeUIUtility`**、跑马灯、主页子状态类型 |
| **`Pages/`** | 六 Tab 对应 **`Page_*`** |
| **`GameComponents/`** | 全部 **`GameComponent_DMSNFColonialOffice*`**（CPCB、定居点、物资配额、特许采办比例、工人队 tick） |
| **`ColonyScope/`** | 主要/附属定居点工具与 **`Dialog_DMSColonialOfficeColonyScope`** |
| **`Qualification/`** | CPCB 申领资格规则 **`QualRequirement_*`**、**`CpcbQualificationEvaluator`** |
| **`Def/`** | **`MaterielCatalogEntryDef`**、**`MaterielCategory`**、**`ProcurementBundleDef`**、**`ProcurementBundleSlot`**、**`NewsEntryDef`**（跑马灯新闻条目） |
| **`Materiel/`** | 目录 **`MaterielCatalog`**、经济母尺、空投 **Designator** |
| **`Procurement/`** | 特许采办生成（**`ProcurementContractGenerator`**、**`ProcurementBundleSelector`**、**`ProcurementBundleValidator`**）、库存、**`ProcurementMilitaryRecipientUtility`**、结算、**`CompCharteredProcurementPod`** / **`CompProperties_CharteredProcurementPod`** / **`CharteredProcurementPodDelivery`**、**`ProcurementSplitMath`**、**`ProcurementPayoutState`** |
| **`Support/`** | 军事/商贸/后勤支援、编群规模、公平填点；**火力支援**（UI 已接通，见 **§2.5.10**） |
| **`Commission/`** | **`CommissionBoard`** / **`CommissionEntry`** |
| **`Quest/`** | 舰队任务策展、委托过滤、PollutionDump Harmony（**`DMSNF.ColonialOffice`** 命名空间） |
| **`Harmony/`** | 通讯入口、公平选兵 Transpiler（**`DMSNF.ColonialOffice.Harmony`**） |
| **`Integration/`** | VEF 桥、CE 检测、通讯台过滤、**`DMSArmyFactionUtil`** |
| **`Debug/`** | 开发者窗、CPCB 调试、舰队任务选单、Actions 菜单好感 |

### 4.0.1 按目录文件索引（维护时查路径）

**`Shell/`** — `Dialog_DMSColonialOffice.cs`（主 `Window`、网址栏/顶栏/六 Tab/FAQ/历史栈）、`ColonialOfficeSection.cs`、`IColonialOfficePage.cs`、`ColonialOfficeUIUtility.cs`、`ColonialOfficeMarqueeText.cs`（跑马灯语料：Pattern + NEWS + 池分发）、**`ColonialOfficeMarqueeExtension.cs`**（Harmony 预留扩展钩子）、`ColonialOfficeHomeTypes.cs`、**`ColonialOfficeTipCard.cs`**（通用初次引导提示卡片）

**`Pages/`** — `Page_Home.cs`、`Page_QualificationNotice.cs`、`Page_MaterialAllocation.cs`、`Page_TaskUndertaking.cs`、`Page_ProcurementContract.cs`、`Page_Cooperation.cs`（支援 v4；CPCB 许可灰显 §2.5.7）、**`Page_ColonialOfficeBlocked.cs`**（敌对封锁）

**`GameComponents/`** — `GameComponent_DMSNFColonialOfficeCpcbQualifications.cs`（**`obtainedMask`**、**`ObtainedBranchCount`**、**`GetSupportCombatPermitLevelOrDefault`**）、`GameComponent_DMSNFColonialOfficeColonyScope.cs`、`GameComponent_DMSNFColonialOfficeMateriel.cs`、**`GameComponent_DMSNFColonialOfficeProcurement.cs`**、**`GameComponent_DMSNFColonialOfficeProcurementSplit.cs`**、`GameComponent_DMSNFColonialOfficeSupportDeployments.cs`、**`GameComponent_DMSNFColonialOfficeCraftingHistory.cs`**（制作记录 + 运输仓发射状态，供 CPCB 评定条件）

**`ColonyScope/`** — `ColonialOfficeColonyScopeUtility.cs`、`Dialog_DMSColonialOfficeColonyScope.cs`

**`Qualification/`** — `QualificationRequirement.cs`、`QualRequirement_*.cs`、`QualificationRequirementUtility.cs`、`CpcbQualificationEvaluator.cs`

**`Def/`** — `MaterielCatalogEntryDef.cs`、`MaterielCategory.cs`、**`ProcurementBundleDef.cs`**、**`ProcurementBundleSlot.cs`**、**`NewsEntryDef.cs`**（跑马灯新闻条目 + `NewsScene`/`NewsCategory` 枚举 + 校验器）

**`Materiel/`** — `MaterielCatalog.cs`（含 **`TryResolveOfferByCatalogEntryDefName`**）、`MaterielEconomyRates.cs`、`Designator_DMSNFMaterielDropPod.cs`

**`Procurement/`** — **`ProcurementContractGenerator.cs`**、**`ProcurementBundleSelector.cs`**、**`ProcurementBundleValidator.cs`**、`ProcurementColonyInventory.cs`、**`ProcurementMilitaryRecipientUtility.cs`**、`ProcurementSettlement.cs`、**`CharteredProcurementPodDelivery.cs`**、**`CompCharteredProcurementPod.cs`**、**`CompProperties_CharteredProcurementPod.cs`**、**`CharteredProcurementManifestMath.cs`**、**`Designator_CharteredProcurementPodDrop.cs`**、`ProcurementSplitMath.cs`、**`ProcurementPayoutState.cs`**；旧 `ProcurementShuttleDelivery.cs` / `Designator_DMSNFProcurementShuttle.cs` 已移除。

**`Support/`** — `ColonialOfficeMilitaryAidUtility.cs`、`ColonialOfficeSupportCombatPermitUtility.cs`、`ColonialOfficeSupportPermitBridge.cs`、`ColonialOfficeSupportCombatGroup.cs`、`ColonialOfficeSupportCombatTier.cs`、`ColonialOfficeCombatCompositionUtility.cs`、`ColonialOfficeFairPawnGroupFill.cs`、`ColonialOfficeCaravanRequestUtility.cs`、`ColonialOfficeFireSupport*.cs`、`ColonialOfficeSupportConditionRow.cs`、`ColonialOfficeSupportCosts.cs`

**`Commission/`** — `CommissionBoard.cs`、`CommissionEntry.cs`、`CommissionEntryDisplayKeys.cs`

**`Quest/`** — `ColonialOfficeDevQuestSpawn.cs`、`ColonialOfficeArmyOfferedVanillaQuestSpawn.cs`、`ColonialOfficeArmyOfferedRoyaltyQuestSpawn.cs`、`ColonialOfficeQuestFilters.cs`、`ColonialOfficeQuestAcceptUtility.cs`、`ColonialOfficeQuestSlateDmsPatron.cs`、`HarmonyPatch_QuestNode_Root_PollutionDump_ForceDmsAsker.cs`

**`Harmony/`** — `HarmonyPatch_Faction_TryOpenComms.cs`、`HarmonyPatch_Building_CommsConsole_GetCommTargets.cs`、`HarmonyPatch_ChoosePawnGenOptionsByPoints_ColonialOfficeFair.cs`、**`HarmonyPatch_GenRecipe_RecordCraftedItem.cs`**（制作记录 Postfix）、**`HarmonyPatch_CompLaunchable_RecordTransportPodLaunch.cs`**（运输仓发射记录 Postfix）、**`HarmonyPatch_TransporterUtility_CharteredProcurement.cs`**（特许采办装载候选过滤 Postfix）

**`Integration/`** — `VefColonialOfficeBridge.cs`、`CombatExtendedIntegration.cs`、`CommsTargetsFilter.cs`、`DMSArmyFactionUtil.cs`、**`ColonialOfficeRoyaltyIntegration.cs`**

**`Debug/`** — `Dialog_DMSColonialOfficeDeveloper.cs`（好感/配额/任务/特许采办 **模拟结算** `CanDevSimulateSettlement` / **CPCB 档案调试**）、`Dialog_DMSColonialOfficeDevQualifications.cs`、`Dialog_DMSColonialOfficeDevQuestList.cs`、`DmsnfDebugActionsFactionGoodwill.cs`

### 4.0.2 核心类型速查（原 §4 表摘要）

| 类型 | 路径 | 职责摘要 |
| --- | --- | --- |
| 通讯入口 | `Harmony/HarmonyPatch_Faction_TryOpenComms.cs` | `DMS_Army` → **`Dialog_DMSColonialOffice`** |
| 通讯过滤 | `Harmony/…GetCommTargets.cs` + `Integration/CommsTargetsFilter.cs` | 去重 VEF 雇佣/合同项 |
| 制作记录 | `Harmony/HarmonyPatch_GenRecipe_RecordCraftedItem.cs` | Postfix on `GenRecipe.PostProcessProduct`，记录 `(defName, quality)` |
| 运输仓记录 | `Harmony/HarmonyPatch_CompLaunchable_RecordTransportPodLaunch.cs` | Postfix on `CompLaunchable.TryLaunch`，标记发射状态 |
| CPCB 存档 | `GameComponents/…CpcbQualifications.cs` | **`Grant`/`Revoke`**；军事许可等级 = **持有数量** |
| 制作历史 | `GameComponents/…CraftingHistory.cs` | **`CraftingRecord`**（totalCrafted / qualifiedCount / unqualifiedCount）+ transportPodLaunched；数据持久化 |
| 军事增援 | `Support/ColonialOfficeMilitaryAidUtility.cs` | **`RaidFriendly`**，好感 **-25**，编群 kind |
| 许可矩阵 | `Support/ColonialOfficeSupportCombatPermitUtility.cs` | 编群×规模所需等级 1–5；**0 级全锁** |
| 委托板 | `Commission/CommissionBoard.cs` | 7 日刷新 3 槽；**`TryPublishCommission`**；委托条目保存地图身份/层信息，拒绝失效原图；首次填充延迟、刷新后恢复有效选中，发布异常停止自动重试并防重复登记 |
| 物资空投 | `GameComponents/…Materiel.cs` + `Materiel/Designator_*.cs` | **`TrySpendQuota`**、地图选址 |
| 特许采办套餐 | `Def/ProcurementBundleDef.cs` + `Procurement/ProcurementBundleSelector.cs` | 持证主题池加权抽选；槽位引用 **`MaterielCatalogEntryDef.defName`**；生成后形成固定物品与数量清单 |


### 4.1 DMS_Army 委托原版任务策展（pilot）

| DefName | 出处 | 约束委托方方式 | 备注 |
|--------|------|------------------|------|
| **`OpportunitySite_BanditCamp`** | Core `Data/Core/Defs/QuestScriptDefs/Script_BanditCamp.xml`（`QuestNode_GetPawn` → **`asker`**） | 生成前 Slate **预填 `asker` = `DMS_Army.leader`**（须领袖可用） | 生成后 **`ShouldListInOffice`**；必要时 **`QuestPart_InvolvedFactions`** 兜底 |
| **`PollutionDump`** | Biotech `Data/Biotech/Defs/QuestScriptDefs/Script_PollutionDump.xml`（**`QuestNode_Root_PollutionDump`**） | **`TestRunInt`/`RunInt`** 内对 **`FindAsker()`** 的调用由 **`HarmonyPatch_QuestNode_Root_PollutionDump_ForceDmsAsker`** Transpiler 替换为 **`DMS_Army.leader`**（与匪营 **`TryGetDMSArmyLeaderAsQuestAsker`** 同条件）；委托板 Slate 仍 **`map`/`points`** | 发布后 **`QuestPart_InvolvedFactions`** 仍可兜底 |
| **`TradeRequest`**（物资购买请求） | — | **不兼容**（本期不做） | 依赖替换 **`QuestNode_GetNearbySettlement`** 或 Harmony，复杂度高 |

### 4.2 委托板 Royal 文案、Infestation 策展排除与任务链说明

**Keyed 规则（与文书相同）**

- 委托板左列标题、类型行、难度行、右栏摘要、预估奖励均使用：  
  **`DMSNF_ColonialOffice_Commission_{QuestScriptDef.defName}_{Suffix}`**  
  其中 **`Suffix`** ∈ **`RowTitle` / `RowType` / `RowDifficulty` / `SummaryBody` / `EstReward`**（实现见 **`CommissionEntryDisplayKeys`**，调用见 **`CommissionEntry`**）。
- **`RowTitle`**、**`RowType`**：无占位符（与 **`DMS_ProcessDocumentQuest`** 一致）。
- **`RowDifficulty`**、**`SummaryBody`**、**`EstReward`**：各含 **`{0}`**，运行时传入 **威胁点数**（`float` 格式化为当前 UI 所用字符串；摘要与文书一样用 **单参数** 写难度叙述即可）。

**为何移除 `ThreatReward_Infestation_ItemPod` / `ThreatReward_Infestation_Joiner`**

- Royalty 的 **ThreatReward + Infestation** 类根任务，在流程上往往把 **虫灾（Infestation）** 作为威胁选项之一，并可能与世界地图上的 **敌方据点 / 机会站点（site）** 或 **地图生成** 链式挂钩；具体节点顺序、是否在 **接受任务后** 才落点、是否先出现 **世界任务再切入虫巢地图** 等，依赖 **`QuestScriptDef`** 图与 **`SitePartWorker`** 等原版实现，**本模组未在该入口下做端到端验收**。
- 殖民办公室当前路径仅为：委托板 **`TryPublishCommission`** → 组装 Slate（`asker` / `points` / `map` 等）→ **`QuestUtility.GenerateQuestAndMakeAvailable`**（与匪营、文书同属「从当前殖民地语境生成可用任务」）。**若**某脚本的威胁解析假设了与「纯当前地图委托」不同的世界态，则可能出现 **CanRun 极慢**、**发布后行为与委托板摘要不一致** 等风险。
- 因此在 **`ColonialOfficeArmyOfferedRoyaltyQuestSpawn.CuratedQuestScriptDefNames`** 中 **暂不收录** 上述两条 Infestation 变体；若将来要支持，需单独对照 **`QuestScriptDef`** 全图、**`Site`** / **`MapParent`** 创建时机，并补齐 **按 defName 的委托板文案** 与验收清单。

**已从 `CuratedQuestScriptDefNames` 移除（不再进入开发者选单、`ResolvedCuratedDefNames`、`ResolvedRoyalAutomaticBoardDefNames`）**

- **`Mission_BanditCamp`**（Royalty **`QuestNode_Root_Mission_BanditCamp`**，`Data/Royalty/Defs/QuestScriptDefs/Scripts_Missions.xml`）：原版 **`factionsToDrawLeaderFrom`** 仅为 Empire / Outlander 等，与殖民办公室为策展 Royal 注入的 **DMS 领袖 + `ColonialOfficeQuestSlateDmsPatron`** 不兼容，**`CanRun`** 在开发者探针下长期失败。匪营类委托请使用 Core **`OpportunitySite_BanditCamp`**（**`ColonialOfficeArmyOfferedVanillaQuestSpawn`** / **`CommissionKind.BanditCamp`** 路由）。
- **`ShuttleCrash_Rescue`**：帝国穿梭机救援线，与「委托板仅 DMS 发布」产品方向不一致。

**存档**：`CommissionBoard.ValidateEntries` 仍要求 Royal 条目的 **`ScriptDefName`** 属于 **`IsCuratedRoyalDefName`**；读档后旧条目中若仍含上述已移除 def，将被 **剔除**。**`1.7/Languages/*/Keyed/DMSNF_ColonialOffice.xml`** 中 **`DMSNF_ColonialOffice_Commission_Mission_BanditCamp_*`**、**`...ShuttleCrash_Rescue_*`** 键可保留作兼容或外部引用，**当前 UI 不再生成**对应 `CommissionEntry`。

**委托板 Royal 自动刷新子池**：**`CommissionBoard.BuildKindPool` / `TryCreateRoyalArmyEntry`** 使用 **`ResolvedRoyalAutomaticBoardDefNames()`**（全策展 **`ResolvedCuratedDefNames`** 顺序与 Def 校验之上，再跳过 **`UsesVanillaPatronOnly`**），避免自动刷新出现不走 DMS 委托人 Slate 的脚本。

**自然刷新 ⊆ 开发者可追加（Royal def 集合）**：自动刷新 Royal 槽的 `ScriptDefName` **必**来自 **`ResolvedRoyalAutomaticBoardDefNames()`**，为 **`ResolvedCuratedDefNames()`** 的真子集；**不会**出现「承接栏有、开发者 Royal 列表无」的 def。**`Dialog_DMSColonialOfficeDevQuestList.ProbeCanRun`**（匪营 / Royal）与 **`TryCreateBanditEntry` / `TryCreateRoyalArmyEntry`** 共用 **`CommissionBoard.MapForSlateProbe()`**（`ResolveRefreshMapTile` + `MapFromTileOrFallback`），与「当前 `Find.CurrentMap`」脱钩，避免玩家在**非主殖民地地图**打开开发者窗时，委托板仍按主图生成成功而点数行全 `[not now]` 的假阴性。

**发布与刷新稳定性（2026-10）**：`CommissionBoard` 保存委托地图 identity/layer，并在原图失效时拒绝该条目；首次填充延迟到地图与组件就绪后执行；空板刷新期限按合法状态判断；刷新后仅在条目仍有效时恢复选中；`TryPublishCommission` 异常后停止自动重试并防止同一委托重复登记。

**策展列表权威顺序**

- 以源码 **`ColonialOfficeArmyOfferedRoyaltyQuestSpawn.CuratedQuestScriptDefNames`**（及 **`AllCuratedRoyalDefNamesInOrder()`**）为准；文档与翻译表应与之 **逐行对齐**，避免漏键。

### 4.3 界面文案：真实数据 vs 占位

| 元素 | 数据来源 |
| ---- | -------- |
| 顶栏第二行左侧 | **`Header_ContactLine`**，`{0}` = **`ContactFaction.Name`** |
| 顶栏第二行右侧 | **主要定居点**（只读）+ **`AuditBase_SwitchPrimary`**（≥2 殖民地）+ **`AuditBase_ManageAnnexHeader`** → 附属管理弹窗 |
| 顶栏第三行叙事装饰 | **`Header_StatusLine`**（无占位符；不展示游戏数据） |
| 网址栏按钮与 Tooltip、主页格言/关于我们/三卡/FAQ/值班官对话与选项、底栏跑马灯 | Keyed（**`UrlBar_*`**）；地址 **`cf://…`** 为代码生成；跑马灯为 **中英分语言文件**，键名 **`DMSNF_ColonialOffice_Marquee_Opener`** + **`NEWS_{A-K}_{01-06}`** + **`Marquee_Idle`**（**§5**；条目注册于 **`1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`**）；**默认显示**（**`colonialOfficeMarqueeEnabled`** 默认开，可在模组设置关闭）；由 **`ColonialOfficeMarqueeText.BuildMarquee`** 在 **`PreOpen`** 组装 |
| 主页子页状态（值班官 / FAQ 打开） | 对话框实例字段；**关窗** 清空 |
| 6.4 特许采办（草案/签署/货柜/核验/结算） | **`GameComponent_DMSNFColonialOfficeProcurement`**：季度首日 `ProcurementBundleSelector` 按持证主题套餐生成指定物品清单；签署后调拨 `DMSNF_CharteredProcurementPod`；殖民者按封缄清单装填；全部精确条目满足并确认后由 `ProcurementSettlement` 按 Ag/Q/M 三项余额结算（`ProcurementPayoutState`，可断点续付；M 经 **§2.5.9 接收人** → `GainFavor`）；违约扣 **1500** 配额、好感 **-10**、`IsServiceSuspended` 暂停后勤。合约不生成 Quest。 |
| 6.4 收益三项比例与接收人 | **草稿** ±10%（**签订后至离港结算前**仍可改，**允许 100/0/0**）；确认后 **`SetSplitTriplet`** 存档；**军事支援接收人** **`favorRecipientPawn`** FloatMenu **立即保存**；预览基数 = **`contractSilverValue`** |
| 6.4 敌对封锁 | **`ColonialOfficeRelationUtility.IsPortalAccessBlocked`** = **`HostileTo`**；**`Page_ColonialOfficeBlocked`** 遮罩；顶栏/导航禁用，仅关闭钮可用；关系恢复后立即解封 |
| 6.5 商贸联络 | **`ColonialOfficeCaravanRequestUtility`**；Keyed **`Trade_*`** / **`Logistics_*`** |
| 6.5 军事支援 | **`Support/ColonialOfficeMilitaryAidUtility`**（好感 -25、`RaidFriendly`、线列/突击/机动/特遣 + 轻/标/加强）；**CPCB 数量** 解锁见 **§2.5.7**；**火力支援后端已接通**（§2.5.10），见 **`ColonialOfficeSupportPermitBridge`** |
| 6.5 后勤服务 | 工人队 **`DMS_WorkerTeam`** 包装（**1024 配额点数**，按 DMS favorCost 4 × 256 换算）；**`GameComponent_DMSNFColonialOfficeSupportDeployments`** 剩余天内联 |
| 6.5 外部雇佣（VEF） | 第四 Tab；**`VefColonialOfficeBridge`** |
| **资质许可页** | **`Page_QualificationNotice`**：Keyed **`DMSNF_ColonialOffice_Qualification_*`**（**`RecordsHeader` / `Section_*` / `Status_*` / 各 `BS`…`PM` 的 `_LeftRowTitle`、`_Name`、`_Description`、`_Requirement_*`、`_Benefit_*`**、**`Apply*` / `ConfirmApply_*` / `Msg_*`** 等；**`PendingGroupLabel`** 当前**不**在 UI 中绘制；左栏**不**再读 **`_ShortDesc`**；数据 **`GameComponent_DMSNFColonialOfficeCpcbQualifications`** + **`CpcbQualificationEvaluator`**（申请**不扣**物资配额）。**不引用**旧四级 **`Tier*`** / **`PWR_*`** / **`Inspect_*`** 键（已从语言文件移除）。 |
| **物资配给页**（目录 + 申领清单） | Keyed **`DMSNF_ColonialOffice_Materiel_*`**（含 **`Materiel_QualRequirement_Locked_*`**）；配额与扣减来自 **`GameComponent_DMSNFColonialOfficeMateriel`**；目录 **`MaterielCatalog`** + CPCB **`qualificationRequirement`**（**§2.5.6**）；**±** 修饰键见 **§2.5.4**。物品名与图标打开 **`Dialog_InfoCard`**。**不引用**特许采办合约结算键。 |
| **任务承接页（委托板）** | **`Page_TaskUndertaking`**：`Keyed` **`DMSNF_ColonialOffice_Tasks_BoardHeader`**、**`NextRefresh`**、**`EmptyTitle`/`EmptyDesc`**、**`NoBoard`**、**`DraftLabel`**、**`SummaryHeader`**、**`EstReward`**、**`PublishBtn`**、**`Disclaimer`**、**`PublishNoSelection`**、**`PublishMissingDef`**、**`DetailSelectPrompt`**、**`DetailSelectHint`**；发布走 **`CommissionBoard.TryPublishCommission`** → **`QuestUtility.GenerateQuestAndMakeAvailable`**。**委托行文案**另需 **`DMSNF_ColonialOffice_Commission_{QuestScriptDef.defName}_*`**（见 **§4.2**）。玩家在**原版任务标签页**正式接受；终端内**不**承接/提交任务，亦无旧版 Demo 列表键。 |
| **支援服务页** | 全宽四 Tab；军事/后勤/商贸为真实逻辑；Keyed **`Support_*`**、**`Trade_*`**、**`Logistics_*`**；XML **`DMS_SupportCombat_*`** + Patch **`DMS_Army`** makers。 |
| VEF 雇佣/合同 | `VefColonialOfficeBridge` 反射，逻辑未改 |


**数据流（简图）**

```mermaid
flowchart TB
  subgraph entry [通讯]
    Comms[Building_CommsConsole]
    Job[JobDriver 使用通讯台]
    FTry[Faction.TryOpenComms]
  end
  subgraph dmsnf [DMSNF]
    P1[Prefix TryOpenComms]
    Office[Dialog_DMSColonialOffice]
    P2[Postfix GetCommTargets]
    Filter[CommsTargetsFilter]
    Vef[VefColonialOfficeBridge]
    GC[GameComponent procurement split]
    GMC[GameComponent materiel quota]
  end
  Job --> FTry
  FTry --> P1
  P1 -->|DMS_Army| Office
  Comms --> P2
  P2 --> Filter
  Office --> Vef
  Office --> GC
  Office --> GMC
```


---

## 5. 本地化

- 中文：`1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`
- 英文：`1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`

键名统一前缀 `DMSNF_ColonialOffice_*`（含顶栏 **`Header_ContactLine`**、**`Header_StatusLine`**、网址栏 **`UrlBar_*`**（上一页/主页/关闭及 Tooltip）、**主页 / FAQ / 值班官**、**主页底栏**（**`Home_SwitchVanillaComms`** / **`Home_SwitchVanillaCommsTip`**、**`DeveloperEntry`**）、**开发者工具窗 `DevTools_*`**（及可选保留 **`DevPlaceholder*`**）、**任务承接 `Tasks_*`**、6.4 合约、**6.5 支援服务 `Support_*`** 等）。历史 **`Fleet_*` / `SupportService_Intro|Overview`** 等键可保留兼容。**`Metric_*`** 等为历史占位键，当前壳层顶栏 **不显示**。

**跑马灯专用键**（两种语言均需维护、占位符一致；口吻为 **DMS 官网新闻**）：

> **`Pattern_*` 表已由 NEWS 体系取代**（2026-07）：下表键（含 `Pattern_1_1` 与 `Marquee_Fallback`）全部保留于 XML **作注释备份**，代码不再引用；固定开头与兜底改用 **`Marquee_Opener`** / **`Marquee_Idle`**（见 §5 NEWS 体系专用键），可随时取消注释恢复。

| 键 | 句型 | `{0}` / `{1}` 约定 |
| --- | --- | --- |
| **`Marquee_Pattern_1_1`** | 纯文本，无派系名（已由 `Marquee_Opener` 取代） | — |
| **`Marquee_Pattern_2_1`** | 单派系·名在左 | `{0}` 派系名 |
| **`Marquee_Pattern_2_2`** | 单派系·名在中 | `{0}` 派系名（或无占位符，纯公告） |
| **`Marquee_Pattern_2_3`** | 单派系·名在右 | `{0}` 派系名 |
| **`Marquee_Pattern_3_1`** | 双派系·双双左端并列 | `{0}` DMS，`{1}` 他派系 |
| **`Marquee_Pattern_3_2`** | 双派系·双双左端连写 | 同上 |
| **`Marquee_Pattern_3_3`** | 双派系·甲左乙中紧邻 | 同上 |
| **`Marquee_Pattern_3_4`** | 双派系·甲左乙中间隔 | 同上（Renegades 专属，暂隐藏） |
| **`Marquee_Pattern_3_5`** | 双派系·甲左乙右（服务） | `{0}` DMS，`{1}` 他派系 |
| **`Marquee_Pattern_3_6`** | 双派系·甲左乙右（申请） | 同上 |
| **`Marquee_Pattern_3_7`** | 双派系·双双居中紧邻 | `{0}` DMS，`{1}` 他派系 |
| **`Marquee_Pattern_3_8`** | 双派系·甲中乙中分隔 | 同上 |
| **`Marquee_Pattern_3_9`** | 双派系·双双右端紧邻 | 同上 |
| **`Marquee_Pattern_3_10`** | 双派系·甲中乙右 | 同上 |
| **`Marquee_Pattern_3_11`** | 双派系·乙左甲右 | `{0}` 他派系，`{1}` DMS |
| **`Marquee_Pattern_3_12`** | 双派系·乙中甲右 | 同上 |
| **`Marquee_Pattern_3_13`** | 双派系·甲左乙作地域修饰 | `{0}` DMS，`{1}` 他派系 |
| **`Marquee_Pattern_3_14`** | 双派系·甲左乙作归属修饰 | `{0}` DMS，`{1}` 他派系 |
| **`Marquee_Fallback`** | 候选池为空时兜底（已由 `Marquee_Idle` 取代） | — |

**NEWS 体系专用键**（v4：Def 条目 → 池；固定结构键 **`Marquee_Opener`**（每条跑马灯固定开头）与 **`Marquee_Idle`**（无语料兜底）；Fleet 型 `{0}`=他派系；Army 型 `{0}`=DMS、`{1}`=他派系）：

| 模板（TPL） | 句型位形 | 键 | Fleet/Army |
| --- | --- | --- | --- |
| **A** | 双双左端（并列） | `NEWS_A_01` / `_02` | Fleet / Army |
| **A** | 甲左（通缉） | `NEWS_A_03` / `_04` | Fleet（RenegadesOnly） |
| **B** | 甲左乙中紧邻 | `NEWS_B_01`～`_06` | Fleet(Hostile)×2 / Army(Hostile) / Fleet(PirateOnly)×2 / Army(Neutral) |
| **C** | 甲左乙右（服务） | `NEWS_C_01` / `_02` | Fleet / Army |
| **D** | 甲左乙右（请求） | `NEWS_D_01` / `_02` | Fleet / Army |
| **E** | 甲中乙中分隔 | `NEWS_E_01` / `_02` | Fleet / Army |
| **F** | 双双右端 | `NEWS_F_01` / `_02` | Fleet / Army |
| **G** | 甲中乙右 | `NEWS_G_01` / `_02` | Fleet / Army |
| **H** | 乙左甲右 | `NEWS_H_01` / `_02` | Fleet / Army |
| **I** | 乙中甲右 | `NEWS_I_01` / `_02` | Fleet / Army |
| **J** | 甲左乙作地域修饰 | `NEWS_J_01` / `_02` | Fleet / Army |
| **K** | 甲左乙作归属修饰 | `NEWS_K_01` / `_02` | Fleet / Army |

共计 **28** 条（Fleet **16** + Army **12**；Friendly **10** + Neutral **11** + Hostile **3** + PirateOnly **2** + RenegadesOnly **2**），由 **`NewsEntryDef`**（`Def/NewsEntryDef.cs`）承载，注册于 **`1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`**；运行时经 `BuildNewsPool` 按 `NewsScene`（Fleet/Army）× `NewsCategory`（Friendly/Neutral/Hostile/PirateOnly/RenegadesOnly）聚合为池（`FleetFriendlyNews` / `FleetNeutralNews` / `FleetFriendlyMergedNews`（默认模式预合并）/ `FleetHostileNews` / `FleetPirateNews` / `FleetRenegadesNews`（RenegadeClan 集成）/ `ArmyFriendlyNews` / `ArmyNeutralNews` / `ArmyFriendlyMergedNews`（默认模式预合并）/ `ArmyHostileNews`）。`BuildMarquee`：单派系槽位（×4）从 Fleet 池、双派系槽位（×4）从 Army 池按目标关系抽取，洗牌拼接。

模组设置键：**`DMSNF_Mod_Settings_ColonialOfficeMarquee`**、**`DMSNF_Mod_Settings_UseDynamicDiplomaticRelations`**。已移除旧键 **`Marquee_Static_*` / `SingleDms` / `DualPlayerDms` / `SingleOther` / `DualDmsOther` / `Footer_Marquee`**。**扩展新闻条目**：①（推荐）在 **`1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`** 追加 `NewsEntryDef` 节点（声明 scene/category/key），并同步中英文 NEWS 键（零代码）；② 运行时向 **`ColonialOfficeMarqueeExtension.ExtraNewsKeys`** 追加 Keyed 键（Harmony 预留钩子，适用于动态场景）。

---

## 6. 手工验证清单

在 RimWorld **1.7** 下建议按序自测：

1. **无 VEF**：DMSNF + DMS Core（+ 可选 USAC）— 呼叫 `DMS_Army` 打开殖民办公室，无原版谈判窗、无加载红字。
2. **导航**：**六** Tab 切换正常；**默认**为 **「主页」**；「**物资配给**」「特许采办」显示名与 Keyed 一致；切至不同 Tab 时主内容区 **0.18s** 淡入+微上移可见，同 Tab 连点无动效。
3. **顶栏**：**96px** 高度不变；**三行 + 军徽**（若图标存在）在顶栏内 **垂直居中**；第三行 **`Header_StatusLine`** 与第二行左侧联络行间距 **4px**（**不**被右侧「主要定居点 / 管理附属」双行撑大）；第二行右侧：**主要定居点** 只读、多殖民地时 **变更申报 ▼** 可换主基地、**管理附属定居点** 打开勾选弹窗；**无**指标卡、**无** chip 跳转资质 Tab。
4. **主页**：形象区 **`Home_ShowcaseTitle` + `Home_ShowcaseWelcome`**；**了解更多** 展开 **0.2s**、档案 **全内容高度**（至少 **200px**）、**仅外层滚动条**、**无**档案内滚动；**箭头贴图**翻页；标题 **Medium**、正文 **Small**；LearnMore 收起/关窗/网址栏主页重置；切 Tab 保持状态。
5. **网址栏 + 跑马灯**：左侧 **`cf://colony-office/…`** 随 Tab 变化；右侧 **三键** 与历史栈符合 §2.1.1。**默认**底栏 **显示滚动文字**（**`colonialOfficeMarqueeEnabled=true`**，模组设置可关）；跑马灯 **Tiny** 横向滚动、悬停加速、**NEWS** 文案（固定开头 `Marquee_Opener` + Fleet/Army 池条目）与派系名正确、单行不折行；**`useDynamicDiplomaticRelations`** 开启后单派系槽位面向友好与中立派系；关窗再开语料重新洗牌。
6. **有 VEF**：殖民办公室内「新订雇佣」可打开 VEF 雇佣窗；通讯台列表中 **无** 与办公室重复的 `DMS_Army` 独立雇佣/合同项。
7. **他派系**：其他派系通讯与列表正常。
8. **合同**：存在在雇兵时「合同管理」可打开合同窗；无在雇兵时按钮灰显、提示合理。
9. **6.4 采办权益与接收人**：比例为草稿；单项可降至 0%（允许 100/0/0）；签署后至开始结算前仍可 ±10% 调节；点击确认权益分配方案并确认后写入存档。军事支援接收人（Royalty）：FloatMenu 点选立即保存；未指定时结算走联络员→领袖→首个合格殖民者；指定失效 → `Contract_MilitaryRecipient_Invalid` 并清空指定。切入「特许采办」Tab 时草稿与已保存快照从组件刷新。
10. **中文界面**：顶栏（含 **`Header_StatusLine`**）、主页与 FAQ 中文可见；**开启跑马灯开关后**底栏中文与派系名单行滚动正常；**`SafeSymbol`**（§2.3）在缺字形环境下回退 ASCII。
11. **物资配给（交互）**：目录与申领清单 **±** 无修饰键 ±1；**Shift** ±10；**Ctrl / Command** ±5；减量低于步长时归零（购物车行消失）；增量受单次上限与配额钳制；空投选址成功后鼠标图标清除。
12. **任务承接（委托板）**：**`CommissionBoard`** 有则左列 **7 日**刷新倒计时（**`Tasks_NextRefresh`**）与委托行（**70px** 行高）可滚动、可选中；右栏 **DRAFT-ORDER**、摘要、预估奖励、**发布** 短动画后经 **`TryPublishCommission`** 写入原版任务列表（**`QuestUtility.GenerateQuestAndMakeAvailable`**）；终端内 **不**承接/提交；底链可打开 **任务** Tab；空板 / 无组件 Keyed（**`Tasks_Empty*`**、**`Tasks_NoBoard`**）合理。**Biotech**：池内可出现 **`PollutionDump`** 行，发布后 asker 由 **§4.1** Harmony 与 Slate 路径一致。**DevMode**：开发者窗 **「刷新委托板」**、选单 **ProbeCanRun** 与委托板 **`MapForSlateProbe`** 行为可对齐抽查。
13. **开发者调试（可选）**：开启游戏 **开发者模式**，**Debug actions → General**：**`DMSNF: Goodwill ±10 (DMS_Army)`** 仅调整玩家与 **`DMS_Army`** 的好感（与原版 **`FactionDialogMaker`** 调试项同源）；殖民办公室 **开发者** 窗另有 **配额 ±2000/清零** 与 **DMS 任务白名单生成**。
14. **资质许可 + 定居点**：资质页 **无** 定居点底栏；**≥2** 殖民地首次进资质 Tab 弹 **`AuditBase_Intro_*`**；顶栏 **变更申报** / **管理附属** 与 §2.5.6 一致；附属弹窗仅列出有玩家存在或已勾选的 Map；口袋图标注 **(口袋地图)**。CPCB 评定：BS 需 biome 合规 + 经营≥30天 + 财富>30000；MN/WP 需制造对应品质武器（手榴弹/步枪）；SE 需制造高级零部件 + 发射运输仓；PM 需制造医药；制作或发射后资质页条件即时刷新。
15. **支援服务（v4 军事）**：军事 Tab **两张 760 简报**（战斗增援 + 火力支援）；编群×规模 Segmented（**CPCB 0～5 档** 对应许可 **0～5**，灰显 + Tooltip **`Support_CombatPermit_*`**）；编成表；条件 `[✗]` 失败标记；Dev 用 **CPCB 档案调试** 发证验收 §2.5.7 表。**火力支援** 已接通后端并可验收（§2.5.10）。
16. **特许采办**：季度首日草案（持证主题套餐加权抽选；无证空表）；签署后清单显示进度；**每季度 1 次**特许采办货柜；殖民者按封缄清单装填；全部条目满足并确认后结算；模组选项规模系数 **0.5～3.0** 滑条显示当前档位 + **恢复默认**；违约后 UI 回到新草案。
17. **敌对封锁**：与 `DMS_Army` 敌对时 **§2.5.8** 全宽双栏封锁页（右栏三信息卡）；导航/顶栏灰显；底栏 **无跑马灯文字**；联络官/切换原版/开发者可点；关系恢复立即解封。
18. **特许采办 UI**：**§2.5.9** 状态徽章三态、DefIcon 物品行、特别调拨提示、进行中不足数量琥珀色、签署不要求库存、封缄清单逐项核验；空表 **`EmptyDraft_*`**、无价 **`ContractAgUnset`**；Royalty 下 **军事支援接收人** 暖铜链接行。
19. **特许采办套餐 XML**：`DMSNF_ProcurementBundles.xml` 槽位 **`catalogEntries`** 均能在 **`DMSNF_MaterielCatalog.xml`** 解析；套餐仅使用专项物品，不再使用普通口粮、普通药品、基础织物或石材。
20. **Dev 特许采办**：开发者窗模拟结算仅在已签署且未履行且未违约时可点；否则灰显 + Tooltip。
21. **Royalty 门控**：无 DLC 隐藏军事分成行与接收人、后勤工人队；有 DLC 时 honor 经指定/默认链 **`GainFavor`**（§2.5.11）。
22. **主导航**：六 Tab **无**长 Tooltip；悬停仅壳层高亮。

**已知限制**：反射依赖 VEF 类型全名与字段布局；大版本升级后需实机回归。滚动条仍为游戏默认皮肤。

---

## 7. 后续计划（路线图）

以下按**推荐顺序**排列；任务 ID 在 [TODO_WorldAndNarrative.md](./TODO_WorldAndNarrative.md) 的 **Now** 小节跟踪（如 `WN-005`～`WN-007`）；总览见根目录 `TODO.md`。


| 阶段               | 内容                                                                   | 说明                |
| ---------------- | -------------------------------------------------------------------- | ----------------- |
| **A. UI 打磨**     | 顶栏与长文案防重叠、滚动条皮肤、更多动效细化；若未来恢复仪表盘式指标区，可考虑圆角卡片的 IMGUI 精绘等。                                                                 | 顶栏现为三行叙事布局（§2.2）。    |
| **B. 品牌与美术**     | 替换或补充非 USAC 的专用图标/背景；与「殖民办公室」叙事一致的视觉资产；**军徽/立绘在夜间深渊底上的对比与层次**。                              | 减少与 USAC 图标的语义混搭。 |
| **C. 资质只读**      | ~~从现有 Def / `GameComponent` 只读展示~~ | **已基本完成**：CPCB 五档申领、`CpcbQualificationEvaluator`、`TryGrantFirstTime` 与配额经济已实装（§2.5.6）；路线图原「只读」表述已过时。 |
| **D. 特许采办闭环** | ~~占位页接入实际交易~~ | **已实现** §2.5.9：指定物品草案/签署/特许采办货柜/精确核验/结算/违约刷新；规模系数见 **`DMSNF_ModSettings`**；比例允许 100/0/0。 |
| **E. 叙事与事件**     | 与 `TODO_WorldAndNarrative` 中 `WN-001` / `WN-002` 等联动：进入太空时代、地标、事件链。  | 殖民办公室可作为叙事入口之一。   |
| **F. 兼容与维护**     | VEF 版本变更时复核反射；可选 Harmony `After` 显式声明（若未来冲突增多）。                      | 文档化兼容 VEF 版本区间。   |


当前交付：**通讯入口**；**夜间壳层 UI（暖调暗色 v2.1）**（六 Tab 含主页、**26px 网址栏** `cf://` 动态路径、**三键**与 **`UrlBarHistoryFrame` 浏览历史栈**、**顶栏三行垂直居中**（**`Header_StatusLine`**）/ 导航/底栏、四角 **L 形描边**）；**主页 / FAQ / 值班官**（FAQ **条目间分割线**、三卡 **FAQ 滚动锚点占位**、值班官选项 **`>`** 前缀、值班官下 **暖铜** **切换原版通讯** + **`Prefs.DevMode`** 时 **开发者** 与 **`Dialog_DMSColonialOfficeDeveloper`**）；推入动画、关窗重置子状态）；底栏跑马灯 **NEWS Def 驱动（`NewsEntryDef`，28 条 + `Marquee_Opener` / `Marquee_Idle`）**（**DMS 官网新闻**口吻，**`colonialOfficeMarqueeEnabled` 默认开**，悬停加速滚动）；**6.4/6.5** 与占位数据、收益比例存档；**`GameFont` 文本**（§2.3）；**VEF 反射桥接**、通讯台过滤与 **i18n**；**开发者模式**下 **`DmsnfDebugActionsFactionGoodwill`** 仅 **`DMS_Army`** 好感 **±10**。**E 及以后**为下一阶段。

### 7.1 待完成事项与验收状态

本节区分 **「已实现并通过验收」**、**「已实现待决策/待扩展」** 与 **「未实现/优化项」**，避免将「实机回归」误写为「代码未落地」。推荐执行顺序大致为：先高优先级验收与行为补全，再中低优先级性能与换肤。

#### 高优先级

| 项 | 状态 | 说明 |
| --- | --- | --- |
| FAQ 浮层鼠标穿透防护 | **已通过验收** | `FaqOverlayBlocksHomeChrome` 时对顶栏/导航/主内容/跑马灯 `GUI.enabled = false`；`Page_Home.DrawConsultCards` 双保险。 |
| 跑马灯悬停加速 | **已实现** | `DrawFooterMarquee`：`Mouse.IsOver(rect)` 时用 **`MarqueeScrollPixelsPerSecondHover`（`60f`）**，否则 **`MarqueeScrollPixelsPerSecond`（`20f`）**；须 **`colonialOfficeMarqueeEnabled`** 开启。 |
| 跑马灯 NEWS 体系 + Mod 开关 | **已实现（默认开）** | **`Marquee_Opener` + `NEWS_{A-K}_{01-06}` + `Marquee_Idle`**（旧 `Marquee_Pattern_1_1～3_14` 与 `Marquee_Fallback` 注释备份）；**`colonialOfficeMarqueeEnabled` 默认 `true`**；敌对/关闭时同条带无字表现。 |
| 跑马灯段距与句间分隔 | **已按产品调整** | `BuildMarquee` 句间为 **`"    |    "`**；`DrawFooterMarquee` 平铺 **`MarqueeTileCount = 3`**，间距系数 **`MarqueeTileGapWidthFactor = 1`**（见 §2.1.1）。极长单段文案时同屏仍可能视觉上偏密，可再调系数或语料长度。 |
| FAQ 条目间 80% 分割线 / 三卡滚动锚点 | **已实现（锚点待校准）** | 见 **§2.5.3**；锚点 Y 为占位，FAQ 文案定稿后需重测。 |
| 值班官选项 `>` 前缀 | **已实现** | **`DrawDutyOptionButton`**，§2.5.3。 |
| 主页底栏：开发者 + 切换原版 | **已实现** | **`DrawLandingFooterRow`**（**`LandingFooterExtraH`**）；切换全员；开发者仅 DevMode；**`Dialog_DMSColonialOfficeDeveloper`**。 |
| 开发者菜单好感 ±10 | **已实现** | **`DmsnfDebugActionsFactionGoodwill`**，`General` 分类，**仅 `DMS_Army`**；门面 **`Dialog_DMSColonialOfficeDeveloper`** 同源 API。 |

#### 中优先级（多数为已实现后的实机验收）

| 项 | 状态 | 说明 |
| --- | --- | --- |
| 值班官推入门面暗化 | **已通过验收** | `0 < p < 1` 时门面叠 `alpha = p * 0.15` 黑矩形；见 `Page_Home.Draw`。 |
| 过渡中门面 `GUI.enabled` | **已通过验收** | 同上区间对门面禁用交互。 |
| FAQ 关闭 `faqAlphaAtCloseStart` | **已通过验收** | `BeginFaqClose` 使用 `CurrentFaqOpenEasedAlpha()`；说明见 **§2.5 主页表行**。 |
| 值班官返回横滑 ease-out | **已通过验收** | `UpdateHomeSlideProgress` 统一 `t*(2-t)`；退出时长仍为 `HomeSlideExitDuration`（0.2s）。 |

#### 低优先级（性能与换肤，见 §8）

| 项 | 状态 | 说明 |
| --- | --- | --- |
| P-01～P-13 UI 缓存 | **已实现** | 逐项实现见 **§8.2**；其中 P-12 跑马灯默认保持 `MarqueeTileCount = 3`。 |
| 滚动条换肤 | 待办 | 仍为 RimWorld 默认 `BeginScrollView`；§6 已知限制。 |

#### 远期备忘（未纳入本仓库排期）

导航 Tab 图标系统；复古未来主义按钮质感；资质许可「申请新资质」；**物资配给**交易快捷入口；特许采办历史记录；支援服务长文折叠与 `[?]` 浮层；顶栏资质/信道类信息若数据管线就绪后的再布局；FAQ 与值班官文案定稿等。

---

## 8. 性能与开销分析

本节基于 **`Dialog_DMSColonialOffice.DoWindowContents`** 及其调用的 **`ColonialOfficeUIUtility`**、各 **`IColonialOfficePage`** 的**静态代码路径**做定性评估；**未**在本仓库内接 Unity Profiler 做帧对比，结论供优化排期参考。

### 8.1 调用模型与总体量级

| 项 | 说明 |
| --- | --- |
| 驱动频率 | 窗口打开期间，`DoWindowContents` 随 RimWorld **GUI 刷新**每帧执行（游戏暂停时 UI 仍可更新），即 **持续 ~数十次/秒** 量级的全窗重绘。 |
| 作用域 | 仅当玩家打开殖民办公室时生效；**不**在全局 Tick 中常驻逻辑。 |
| 与地图规模 | **无**遍历地图、无寻路、无大量实体查询；`GameComponent.TryGet` 为 O(1) 量级组件查找。 |

**结论**：对 **CPU/GPU 帧时间** 的影响局域在该对话框；关闭窗口后开销 **归零**。若单帧成本偏高，主要应看 **每帧重复的几何/布局与分配**，而非「存档或世界状态」。

### 8.2 每帧热点（按风险排序，2026-07 优化后）

**已落地（P-01～P-13，仅 UI 绘制层；业务提交路径保持实时）**

| ID | 项 | 实现要点 |
| --- | --- | --- |
| P-01 | 特许采办库存 UI 快照 | `Page_ProcurementContract.EnsureStockUiSnapshot`：30 tick TTL + scope 指纹；`HasSufficientStockForRemaining` 仍实时 |
| P-02 | 物资目录行高 | `EnsureCatalogLayouts` + `catalogIndicesScratch` / `catalogLayoutsScratch` |
| P-03 | 主导航 Tab `CalcSize` | `Dialog_DMSColonialOffice.EnsureMainNavMetricsCached` |
| P-04 | 顶栏测量 + Map 列表 | `EnsureHeaderLayoutCached`；`EnsurePlayerHomeMapsCacheFresh` + `ComputePlayerSettlementMapsFingerprint` |
| P-05 | 网址栏三键宽度 | `EnsureUrlBarButtonWidthsCached` |
| P-06 | CPCB 条件求值 | `Page_QualificationNotice.GetCachedConditions` + granted/pending scratch |
| P-07 | 资质左栏标题截断 | `EnsureLeftRowTitleLayouts` |
| P-08 | 任务页测量 | 倒计时分割 + 详情 `CalcHeight` 缓存（`Page_TaskUndertaking`） |
| P-09 | 购物车 pending 栈 | `pendingStacksScratch` + `CanFulfillCartAllowance` 指纹缓存 |
| P-10 | 主页 FAQ / 值班官 | FAQ Q&A 高度 + 气泡高度缓存（`Page_Home`） |
| P-11 | 支援服务页 | 审查确认：已有 scratch + `compositionCache`，**无改动** |
| P-12 | 跑马灯 | profiling 门控，**默认保持** `MarqueeTileCount=3`；**`colonialOfficeMarqueeEnabled` 默认开**，注意滚动绘制开销（如卡顿可在模组设置关闭） |
| P-13 | 长列表裁剪 | 特许采办 `DrawItemList`、物资 `DrawCatalog` 仅绘可见行 |

**残余低风险项**

**1）底栏跑马灯 `DrawFooterMarquee`（低～中）**

- 每帧 **`GUI.BeginClip`** 内 **`MarqueeTileCount`（3）次** `Widgets.Label`；`marqueeTextWidth` 仅语料变化后首次 `CalcSize`。
- P-12：仅在 profiling 仍卡顿时再减份数。

**2）滚动视图 `BeginScrollView`（低）**

- RimWorld 自带裁剪与滚动条；P-13 已减列表行绘制量。

**3）支援服务页 `Text.CalcSize`（低）**

- `Page_Cooperation` 仅 2 处 `CalcSize`；商贸/军事 scratch 与编成缓存已达标（P-11）。

### 8.3 一次性与常驻内存

| 项 | 说明 |
| --- | --- |
| `AnimStates` 字典 | 为 Tab/按钮悬停动画存浮点；键数量 **有界**，不随存档膨胀。 |

### 8.4 与游戏主循环的关系

- **无** `GameComponentTick` / `Update` 在殖民办公室模块内对该 UI 做额外驱动；**不增加**地图 Tick 负担。
- `GameComponent_DMSNFColonialOfficeProcurementSplit` 仅在 **ExposeData** 与玩家点击 **▲▼** 时改字段，无每帧逻辑。

### 8.5 优化记录（2026-07 全量性能优化）

1. **P-01～P-13**：实现要点见 **§8.2** 表（P-11 审查确认已达标，无代码改动）。
2. **特许采办右栏**：已移除「预期回报」旁 `[?]` 与 `Contract_TotalPreview_Tip` Keyed。
3. **2026-10 追加**：首页档案布局缓存并延迟折叠测量；合作支援复用同次绘制的条件/编队资格快照；物资配给复用绘制汇总并裁剪购物车行；资格公告复用条件缓存；壳层缓存长文本截断结果。页面/详情/频道/任务行透明度独立传递，绘制颜色只合成一次；暂停时资格选择动画按实时时间推进。

**若 profiling 仍偏高**：可执行 P-12 将 `MarqueeTileCount` 降为 2 或 1；滚动条换肤为产品项，非性能必选项。

---

## 9. 代码库完成度与耦合审查

> **审查基准**：`Source/DMSNF/ColonialOffice/` 全目录（**102** 个 `.cs`、**21 403** 行，2026-12-17 实测，口径同 §4：递归统计、含空行）；与 §2 / §7 / §8 交叉核对。供排期与重构参考，**非** Profiler 实测报告。

### 9.1 总体结论

| 维度 | 评价 |
| --- | --- |
| **完成度（可玩闭环）** | 约 **85～90%**；六 Tab 均已接真实 Page |
| **复杂度** | **中等偏高**；5 个文件超过 **1200** 行（`Page_MaterialAllocation` 1442、`Page_Home` 1286、`Dialog_DMSColonialOffice` 1284、`Page_Cooperation` 1260、`ColonialOfficeUIUtility` 1225；2026-12-17 实测） |
| **对外耦合** | DMS Core（许可 Def / 派系）、Royalty、VEF（反射）、Fortified（火力支援，后端已接通 §2.5.10） |
| **性能** | 局域、可接受；窗口关闭后开销 ≈ 0（§8）；**P-01～P-13 UI 缓存已落地** |

### 9.2 分模块完成度

| 模块 | 完成度 | 说明 |
| --- | --- | --- |
| **壳层** `Dialog_DMSColonialOffice` + `ColonialOfficeUIUtility` | ★★★★★ | 网址栏/历史栈、顶栏、跑马灯、Tab 动画、敌对封锁 |
| **主页** FAQ / 值班官 | ★★★★☆ | 交互完整；叙事 Keyed 大量「占位」；FAQ 锚点待校准（§10） |
| **资质 CPCB** | ★★★★★ | 五档申领 + 配额经济 + `GameComponent` |
| **物资配给** | ★★★★★ | 三栏 + 空投 Designator + CE 条件加载 |
| **任务承接** | ★★★★★ | `CommissionBoard` + 发布至原版任务列表 |
| **特许采办** | ★★★★★ | 套餐驱动指定物品清单→签署→特许采办货柜→封缄清单精确核验→结算；**`ProcurementBundleDef`** XML；不生成 Quest |
| **敌对封锁** | ★★★★★ | `Page_ColonialOfficeBlocked` |
| **定居点** | ★★★★★ | 顶栏 + `ColonyScope/` |
| **支援·军事** | ★★★★☆ | 战斗增援 v4 完整 |
| **支援·火力** | ★★★★☆ | UI 已显示第二张简报（§2.5.10）；待游戏内最终验收 |
| **支援·商贸 / 后勤 / 外部雇佣** | ★★★★☆ | 商队 + 工人队旧卡 + VEF 反射 |
| **开发者工具** | ★★★★★ | 好感/配额/委托板/特许采办/CPCB 调试；特许采办 **模拟结算** 条件灰显 |

### 9.3 仍欠开发 / 待补（按优先级）

**功能与产品**

1. ~~**火力支援 UI**~~（§2.5.10，DMS + FFF 依赖）已接通后端，待游戏内最终验收
2. **FAQ 三卡滚动锚点** Y 占位（120/260/400/540）待文案定稿重测
3. **后勤 Tab**：军事已 v4 简报，后勤仍为 112px「旧卡」；未接 `DMS_WorkerGroup`（8 人）
4. **工程劳工**：许可冷却未在桥接层校验；`DMS_Civilian` 在 Core 仍标 WIP
5. **路线图 E**：叙事事件 / `TODO_WorldAndNarrative` 未接办公室
6. **§7.1 远期**：Tab 图标、支援长文折叠、特许采办历史、顶栏指标区等

**叙事 / 文案 / 美术**

- 主页三卡/FAQ/值班官 Opt1·2 Keyed 已对齐实装（§10.3）；**`Home_Motto` / `Home_AboutBody`** XML 保留、**代码未引用**（档案改用 **`Home_About_Page1/2_*`**）
- 军徽 `UI/DMSNF_ModIcon`、立绘 `UI/Lin.png` 为占位资产
- 英文 `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml` 已与简中同步（Pattern + NEWS 双体系均已翻齐）

**代码卫生**

- `Page_Cooperation` 火力支援 UI 已启用；mock/前端回退辅助方法已移除
- Keyed 中 `Metric_*`、`Page_PeriodicProcurement_Body`、`Contract_*` 旧键等多条 **代码未引用**

### 9.4 耦合与架构风险

| 耦合点 | 位置 | 风险 |
| --- | --- | --- |
| **VEF 反射** | `VefColonialOfficeBridge`、`CommsTargetsFilter` | 类型全名/字段变更即断 |
| **DMS Royalty 许可** | `ColonialOfficeSupportPermitBridge` | 硬编码 Def 名 + Harmony 反射 `RoyalTitlePermitWorker_Targeted` |
| **Fortified** | 火力支援 `CallAirSupport` | 后端已接通，仍需编译依赖 |
| **God Page** | `Page_Cooperation`（四频道 + 火力支援） | 单文件约 1260 行，改一频道易牵动测高 |
| **God Dialog** | `Dialog_DMSColonialOffice`（FAQ/动画/URL/顶栏定居点） | 约 1284 行，职责偏多 |
| **特许采办库存** | `ProcurementColonyInventory` ↔ `ColonyScope` | 正确但 UI 层 per-row 调用频繁 |

**优点**：`Shell / Pages / GameComponents / Support / …` 分层清晰；页面统一 `IColonialOfficePage`；业务状态在 `GameComponent_*`；`Page_Cooperation` 等复用 scratch List 减 GC。

### 9.5 建议推进顺序（维护向）

1. ~~特许采办页库存 UI 缓存~~（**P-01 已完成**）
2. ~~主导航 Tab `CalcSize` 缓存~~（**P-03～P-13 已完成**，见 §8.2）
3. 火力依赖修复或 `#if` 剥离
4. Royalty 架构解耦（穿梭机着陆、军事 M 替代交付、许可桥接反射化，见 **§2.5.11**）  
5. 拆分 `Page_Cooperation`（若继续扩支援频道）  
6. 滚动条换肤（产品决策，§6 已知限制）

---

## 10. 主页完善 — 文件研究索引

> **用途**：后续「主页完善」改代码前的 **文件地图** 与 **欠项清单**。交互规格仍以 §2.5 / §2.5.3 为准。

### 10.1 源码文件（按职责）

| 文件 | 行数（约） | 职责 |
| --- | --- | --- |
| **`Pages/Page_Home.cs`** | ~1286 | **门面**（形象区/关于我们/三卡/底栏）、**FAQ 浮层**、**值班官**全屏子视图；静态 `FaqPairsByCard` |
| **`Shell/Dialog_DMSColonialOffice.cs`** | ~1284 | 主页 **子状态机**（`homeSubViewTarget` / `homeSlideProgress`）、FAQ 开关/动画/遮罩、`dutyChatLines` / `dutyOptionsUsed`、网址栏 Home/Back 与 **`OpenFaqFromCard`** |
| **`Shell/ColonialOfficeHomeTypes.cs`** | ~26 | `ColonialOfficeHomeSubView`（Landing/DutyOfficer）、`DutyChatLine`、`DutyChatSpeaker` |
| **`Shell/ColonialOfficeUIUtility.cs`** | ~1225 | `DrawAboutPageTurnButton`、`TryLoadAboutPageTurnIcon`、`TryLoadAboutBlueprint`、… |
| **`1.7/Languages/.../DMSNF_ColonialOffice.xml`** | — | 前缀 **`Home_*`**、**`FAQ*_*`**、**`Duty_*`**（简中约 **50+** 键与主页相关） |
| **`Textures/UI/DMSNF_ModIcon.png`** | — | 顶栏/主页形象区军徽（`ContentFinder` `UI/DMSNF_ModIcon`） |
| **`Textures/UI/Lin.png`** | — | 值班官立绘（`UI/Lin`；缺失则不绘制） |

**边界**：`Page_Home` 负责绘制；`Dialog_DMSColonialOffice` 负责 FAQ/值班官 **跨帧状态** 与 **网址栏历史**（`UrlBarHistoryFrame` 含 Home 子视图）；切到其他 Tab **不重置** 值班官，**关窗** 才重置（§2.5.1）。

### 10.2 `Page_Home` 方法地图

| 方法 | 说明 |
| --- | --- |
| `Draw` | Landing ↔ DutyOfficer 横滑；过渡中门面叠 15% 黑 + `GUI.enabled=false` |
| `DrawLandingScrollable` | 门面主布局；过高时 `BeginScrollView`；`contentH` 含 `LandingFooterExtraH`（28px） |
| `DrawShowcase` | 军徽 + **`Home_ShowcaseTitle`** + **`Home_ShowcaseWelcome`** + `[+ 了解更多]` |
| `ResolveAboutFullHeight` | `max(两页测算+页脚, 200px)`，不封顶 |
| `DrawAboutArchive` | 2 页档案；Medium/Small 全文绘制；贴图翻页；**无**内层 ScrollView |
| `ResetAboutArchive` | 关窗 / 网址栏主页：收起并重置第 1 页 |
| `DrawConsultCards` | 三卡 → `OpenFaqFromCard(i, anchor)`；anchor：`qualification` / `procurement` / `support` |
| `DrawFaqOverlay` / `DrawFaqPanel` | 遮罩 + 面板；Q&A 来自 `FaqPairsByCard`；条目间 80% 分割线；`Home_FaqLink` 跳转 Tab |
| `ApplyFaqScrollAnchorIfAny` | 硬编码 Y：120 / 260 / 400 / 540（`tasks` 预留） |
| `DrawDutyFull` | 聊天气泡滚动 + 立绘列 + `DrawDutyOptions` |
| `DrawLandingFooterRow` | 暖铜「切换原版通讯」；DevMode 时与「开发者」右对齐成簇 |

### 10.3 文案与实装对齐

**2026-05 主页门面改造**已更新：**`Home_ShowcaseTitle/Welcome`**、**`Home_About_Page1/2_*`**、FAQ、值班官 Opt 等。

| 区域 | 键 | 状态 |
| --- | --- | --- |
| 形象区标题/欢迎 | `Home_ShowcaseTitle`、`Home_ShowcaseWelcome` | **已引用** |
| 形象区旧副标题 | `Home_ShowcaseDept` | XML 保留；**代码未引用** |
| 档案翻页 | `Home_About_Page1/2_Title`、`_Body` | **已引用**（`DrawAboutArchive`） |
| 格言 / 旧关于 | `Home_Motto`、`Home_AboutBody` | XML 保留；**代码未引用** |

**FAQ → Tab 跳转**（`FaqLinkSection` + `Home_FaqLink`）：卡0→资质、卡1→特许采办、卡2→支援；与三卡主题一致。

### 10.4 主页完善候选工作项（未排期）

| 项 | 类型 | 说明 |
| --- | --- | --- |
| **文案定稿** | Keyed | 去占位；FAQ/三卡/关于我们/值班官与 §2.5.6 / §2.5.9 / §2.5.7 数据对齐 |
| **FAQ 锚点校准** | `Page_Home.ApplyFaqScrollAnchorIfAny` | 文案定稿后按实际面板高度重测 Y |
| **关于我们** | UI+文案 | **2 页档案已实装**；`Home_AboutBody` 仅 XML 遗留 |
| **三卡摘要** | Keyed | 可接真实数据 teaser（持证数、特许采办状态、CPCB 等级等）——需产品决策 |
| **值班官选项扩展** | `DrawDutyOptions` + `Dialog` | 现 4 固定选项、一次性消耗；可加「任务承接」等 |
| **立绘/军徽** | 美术 | 替换 `Lin.png` / 专用办公室视觉 |
| **`Home_AboutBody` 展开动画** | 已实现 | `aboutExpandVisual` 0.2s lerp + 翻页 `aboutPageFadeVisual` 0.15s |
| **FAQ `tasks` 锚点** | 预留 | 540f；待 FAQ 增加任务条目或跳转任务 Tab |
| **性能** | 低 | 值班官气泡每帧 `CalcHeight`；会话短、可接受 |

### 10.5 改主页时建议不动的部分

- 网址栏 **Home/Back** 与 `UrlBarHistoryFrame` 语义（§2.1.1）  
- FAQ 遮罩 **`FaqOverlayBlocksHomeChrome`** 双保险（§7.1 已验收）  
- 值班官 **`homeSlideProgress`** ease-out 与门面 **`GUI.enabled`** 规则（§2.5.1）  
- 底栏 **`LandingFooterExtraH`** 与开发者/切换原版布局（§2.5.3）

---

## 11. 相关文档

- 世界观与叙事任务分表：[TODO_WorldAndNarrative.md](./TODO_WorldAndNarrative.md)
- 模块待办：[TODO_ColonialOffice.md](./TODO_ColonialOffice.md)
- 跑马灯新闻生成：[跑马灯新闻生成机制.md](./跑马灯新闻生成机制.md)
- 历史代码审查：[archive/TODO_CodeReview.md](./archive/TODO_CodeReview.md)
- 翻译一致性：`tools/validate_config.py`；历史翻译清单见 [archive/EN-001_Translation_Key_Gaps.md](./archive/EN-001_Translation_Key_Gaps.md)
- 根目录总表：[TODO.md](../TODO.md)
- 历史变更：[CHANGELOG.md](../../../CHANGELOG.md)
- **主页完善**：改代码前读 **§10**；维护提示见文首。
