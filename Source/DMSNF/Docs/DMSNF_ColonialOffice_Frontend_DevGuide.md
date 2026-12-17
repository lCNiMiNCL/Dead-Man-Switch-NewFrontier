# DMSNF殖民办公室前端开发资料

> 本文档从 `ColonialOffice.md` 中提取与**前端开发**直接相关的内容，聚焦视觉规范、布局骨架、交互动画、通用控件与性能策略，剥离业务逻辑（CPCB 评定条件、特许采办套餐生成、任务策展等），供前端开发与美术对照使用。
>
> 权威实现说明见同目录 [ColonialOffice.md](./ColonialOffice.md)；继承提示词见 [ColonialOffice_NewChat_Handoff.md](./ColonialOffice_NewChat_Handoff.md)。

---

## 1. 设计定位与风格

| 项 | 规范 |
| --- | --- |
| **产品身份** | DMS_Army（武装殖民舰队）官方「联络终端」风格的一体化多页窗口 |
| **视觉风格** | **暖调暗色 v2.1（唯一规范色板）+ 直角 IMGUI** |
| **设计哲学** | 瑞士国际主义网格 + 复古未来/磁带朋克 CRT 终端；单行「登记字段」、暖铜链接、无 Tab 级长 Tooltip |
| **字体策略** | 统一使用 RimWorld 内置 `GameFont`（Tiny / Small / Medium），**不加载模组内嵌 TTF/OTF** |
| **装饰边界** | **无**全窗扫描线、**无**主内容/遮罩层稀疏噪点、**无**圆角 |
| **滚动条** | 仍用 RimWorld 默认 `BeginScrollView` 皮肤（未做像素级换肤） |

**缺字形处理**：`ColonialOfficeUIUtility.SafeSymbol`（Tiny 宽度检测），`☐`/`☑`/emoji 等缺字形时回退 ASCII。

---

## 2. 色板规范

所有色值集中在 `ColonialOfficeUIUtility`，**勿自造别名**。

| 角色 | 色值 | 用途 |
| --- | --- | --- |
| `ColWindowBg` | `#0D1018` | 窗底、网址栏、底栏条带 |
| `SpecBarBg` | — | 顶栏背景 |
| `SpecPanelBg` | `#151A22` | 面板 |
| `SpecPanelBgHighlight` | `#1A1F28` | 选中态提亮（后勤卡片等） |
| `SpecDivider` | `#2E343D` | 分割线、四角 L 形描边、FAQ 纤维纹理 |
| `SpecTextTitle` | `#E6ECF2` | 标题正文 |
| `SpecTextMutedBlue` | `#889196` | 次级文字、网址栏地址、次要说明 |
| `SpecDisabledBg` | `#4A5568` | 禁用态、顶栏第三行叙事装饰 |
| `SpecMarqueeText` | `#4E5868` | 跑马灯文字（相对 v2 冷灰蓝微调） |
| `SpecWarmCopper` / `SpecWarmCopperHover` | 暖铜 | 链接、关闭钮、登记字段、军事接收人链接 |
| `SpecMilitaryButton` | `#5A7A4A`（军绿深） | 主按钮背景、身份竖条 |
| `SpecStatusGreen` | `#6B8E5A`（军绿亮） | Tab 强调条、成功状态、上一页悬停 |
| `SpecAmber` | 战术琥珀 | 警告/库存不足 |
| `SpecDanger` | 危险红 | 敌对封锁、错误标记 |

**别名映射**（文档旧称 → 代码真名）：

| 文档别名 | 代码真名 |
| --- | --- |
| `SpecTextSecondary` | `SpecTextMutedBlue` |
| `SpecTextDisabled` | `SpecDisabledBg` |
| `SpecWarningAmber` | `SpecAmber` |
| `SpecDangerRed` | `SpecDanger` |
| `DrawCornerDecorations` | `DrawCornerLBrackets` |

**主导航选中态底色**：硬编码 `(0.08, 0.1, 0.14, 1)`，与 `SpecBarBg` 区分层次。

---

## 3. 窗口与布局骨架

| 项 | 规范 |
| --- | --- |
| **尺寸** | `InitialSize` **1280×720**；`Margin = 0`（整窗自绘） |
| **安全区** | 相对 `inRect` **左右各 32px、上下各 24px** 收缩，净区约 **1216×672** |
| **安全区装饰** | 四角 **L 形 1px 描边**（`SpecDivider`） |
| **时间** | 开窗暂停、关窗恢复原速度（与既有 Window 一致） |

**垂直分区（自上而下）**：

```
网址栏 26px (UrlBarHeight)
  ↓ 8px
顶栏 96px (HeaderHeight)
  ↓ 8px
主导航 40px
  ↓ 8px
主内容区 (mainH = safe.height - UrlBar - Header - Nav - Footer - 4×SectionGap, 下限 120px)
  ↓ 8px
底栏跑马灯 24px
```

其中 **4 处 `SectionGap`（各 8px）** 对应：网址栏后、顶栏后、导航后、主内容区与底栏之间。

---

## 4. 网址栏（§2.1.1）

**背景**：`ColWindowBg`，顶边与底边各一条 `SpecDivider` 横线。

**左侧地址**：
- 代码拼接 `cf://colony-office/` + 路径段（小写 ASCII，尾 `/`），与 `ColonialOfficeSection` 对应：`home/`、`qualifications/`、`materiel/`、`tasks/`、`procurement/`、`support/`
- `GameFont.Tiny` + `Widgets.Label`，字色 `SpecTextMutedBlue`
- `GUI.BeginGroup` 裁剪；地址区最大宽度 = `rect.width - rightBlockW - 左缘 padding`

**右侧三键（自右向左）**：

| 钮 | 行为 | 视觉 |
| --- | --- | --- |
| **关闭** | 关闭窗口 | 暖铜 `SpecWarmCopper → SpecWarmCopperHover`，`urlCloseHoverVisual` 插值（`unscaledDeltaTime*12`） |
| **主页** | `ClearUrlBarHistory` + `ResetHomeToLanding` + `NavigateToSection(Home, recordHistory:false)`；非「已在主页门面」可用 | 悬停 `SpecStatusGreen` 插值（`urlHomeHoverVisual`） |
| **上一页** | `List<UrlBarHistoryFrame>` 栈非空时可点 | 悬停军绿（`urlBackHoverVisual`）；栈空字色 `SpecDisabledBg`、无 Tooltip、无命中 |

**按钮命中盒**：宽度 = `Text.CalcSize + 16`（左右各 8px 内边距），与 `Widgets.ButtonInvisible` 对齐。

**浏览历史**：
- 帧结构：`UrlBarHistoryFrame(Section, HomeSub)`（非 Home 时 `HomeSub` 存 `Landing`）
- 压栈时机：主导航 Tab 切换、`NavigateToSection`（FAQ 跳转）、`BeginDutyOfficerView` / `BeginHomeLandingView`（目标帧与当前帧不同前）
- 弹栈：`ApplyHistoryFrame`
- 清空时机：`PreOpen` / `PostClose` / 主页键

---

## 5. 顶栏（§2.2）

**规格**：高度 **96px**（`HeaderHeight`）；背景 `SpecBarBg`，底边 `SpecDivider` 1px 横线。

**军徽**：48×48 `Textures/UI/DMSNF_ModIcon.png`（`ContentFinder`，缺失不画）；图标右缘至标题起点间距 **10px**。

**左侧三行**（间距固定：行1→行2 **6px**、行2→行3 **4px**）：

| 行 | 内容 | 样式 |
| --- | --- | --- |
| **第一行** | `DMSNF_ColonialOffice_WindowTitle`（含 ◈ 与中英正文） | `DrawColoredLabel` + `GameFont.Medium`，正文色 `SpecTextTitle`；阴影为向右下各 1px 的 `SpecWarmCopper` α≈0.35 叠字 |
| **第二行·左** | `DMSNF_ColonialOffice_Header_ContactLine`（`{0}` = `ContactFaction.Name`） | — |
| **第二行·右** | 主要定居点（只读）+ 多殖民地「变更申报 ▼」+「管理附属定居点」 | 两行、右对齐；宽度由 `MeasureHeaderSettlementRightWidth` 动态计算 |
| **第三行** | `DMSNF_ColonialOffice_Header_StatusLine`（纯叙事装饰，**不承载游戏数据**） | `GameFont.Tiny` + `SpecDisabledBg`，非粗体 |

**关键约束**：左侧三行间距固定（`y3 = y2 + contactH + 4`），右侧双行**不**抬高左侧第三行。顶栏内总高用 `Max(leftStack, row2RightH)` 仅用于垂直居中。

---

## 6. 主导航（§2.4）

**六枚 Tab（顺序）**：主页、资质许可、物资配给、任务承接、特许采办、支援服务。

| 项 | 规范 |
| --- | --- |
| **布局** | 一行内均分宽度；长译名超 0.92 均分宽时自动降 `Tiny` |
| **默认** | 打开主页 |
| **选中态** | Tab 底缘 **2px `SpecStatusGreen`** 军绿强调条；底色硬编码 `(0.08, 0.1, 0.14, 1)` |
| **悬停** | 轻微高亮/描边感；**无** Tab 级长 Tooltip |
| **切换动画** | 0.18s ease-out `t*(2-t)`：alpha `0.3→1`，Y `+6px→0`（`DrawMainContent` 内 `BeginGroup`） |
| **连点当前 Tab** | 不重播动画 |
| **历史栈** | 切换到不同 Tab 时，改 `currentSection` 前 `TryPushHistoryBeforeTransition`，并关闭 FAQ |

---

## 7. 底栏跑马灯（§2.1.1）

**产品定位**：DMS_Army 官方门户网站底栏滚动公告；文案以舰队/殖民办公室为主语，**非**中立截获电讯、**非**教程口吻、**不写**具体游戏数值。

**绘制规格**：

| 项 | 规范 |
| --- | --- |
| **高度** | 24px |
| **字体** | `GameFont.Tiny` + `Widgets.Label` |
| **字色** | `SpecMarqueeText` |
| **裁剪** | `GUI.BeginClip` |
| **平铺** | `MarqueeTileCount = 3` 份横向平铺 |
| **间距** | `marqueeTextWidth + rect.width × MarqueeTileGapWidthFactor`（系数 = 1） |
| **滚动速度** | 常态 `MarqueeScrollPixelsPerSecond`（20f）；悬停 `MarqueeScrollPixelsPerSecondHover`（60f） |
| **换行** | `Text.WordWrap = false` |

**组装时机**：`PreOpen` 末尾 `RebuildMarqueeText()` → `ColonialOfficeMarqueeText.BuildMarquee`；`PostClose` 置 `marqueeBuiltText = null`。

**开关与状态**：
- 开关：`DMSNF_ModSettings.colonialOfficeMarqueeEnabled`（**默认 `true`**）
- 关闭或敌对时：仍绘 24px 条带（`ColWindowBg` + 顶线），**不绘任何文字**

**语料（Def 驱动）**：
- 固定开头：`Marquee_Opener`
- 兜底：`Marquee_Idle`
- 新闻条目：`NewsEntryDef`（`Def/NewsEntryDef.cs`），注册于 `1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`（28 条）
- 分类：`NewsScene`（Fleet/Army）× `NewsCategory`（Friendly/Neutral/Hostile/PirateOnly/RenegadesOnly）
- 动态外交：`useDynamicDiplomaticRelations`（默认 `false`）

**第三方扩展**：① 纯 XML 追加 `NewsEntryDef` 节点 + 语言键（推荐，零代码）；② 运行时向 `ColonialOfficeMarqueeExtension.ExtraNewsKeys` 追加 Keyed 键（Harmony 预留钩子）。

---

## 8. 主内容六页前端设计

### 8.1 主页（`Page_Home`）

**垂直结构**：

| 区块 | 规格 |
| --- | --- |
| **舰队形象区** | `ShowcaseHeight = 140`；`DrawLightGrid` step 32 α0.06；仅右下十字准线（inset 16、臂 8、α0.10）；军徽左 12px 垂直居中；行1 `Medium`+`SpecTextTitle`（`Home_ShowcaseTitle`）、行2 `Small`+`SpecTextMutedBlue`（`Home_ShowcaseWelcome`），间距 4px；右置 `[+ 了解更多]` |
| **了解更多档案** | 高度 `max(两页测算, 200px)`，**不封顶**；溢出由门面外层 `homeScroll` 滚动（**无**档案内 ScrollView）；标题 Medium/正文 Small；翻页 `PageTurnLeft/Right`；关窗/网址栏主页 → `ResetAboutArchive` |
| **常见咨询三卡** | `CardFixedH = 80`；仅 32×32 图标 + 短标题（不画摘要）；悬停 `SpecPanelBgHighlight` + 左 2px `SpecStatusGreen` 竖条；图标 `SpecTextMutedBlue → SpecWarmCopper` 插值；整卡 `Mouse.IsOver` 驱动 |
| **FAQ 浮层** | 遮罩 + 面板；面板内横向纤维纹理（`FaqPanelFiberAlpha = 0.06`，`SpecDivider`）；问句 `›` 仅来自 Keyed；问句下双线（实线+虚线）；回答左 1px 竖线；条目间 80% 宽分割线（`viewInnerW × 0.8`，左边距 `viewInnerW × 0.1`） |
| **三卡 → FAQ 锚点** | `qualification → 120`、`procurement → 260`、`support → 400`、`tasks → 540`（占位，文案定稿后重测） |
| **值班官二级页** | 立绘占位 `UI/Lin.png`，无底栏署名条；气泡左侧 3px `SpecMilitaryButton` 竖条；底栏选项左 `>` 前缀（`DrawDutyOptionButton`）；水平推入动画 |
| **主页底栏** | `LandingFooterExtraH = 28`；暖铜「切换原版通讯」（全员）；`Prefs.DevMode` 时与「开发者」靠右成簇 |

**主页子状态机**（`homeSubViewTarget` + `homeSlideProgress`）：
- `Landing` ↔ `DutyOfficer` 横滑：进入 0.3s、返回 0.2s，ease-out `t*(2-t)`
- 过渡中（`0 < p < 1`）：门面子组叠 `alpha = p * 0.15` 全屏黑矩形；门面 `GUI.enabled = false` 防误触
- 切到其他业务 Tab **不重置**值班官；**仅 `PostClose`** 时重置

**FAQ 遮罩穿透防护**：遮罩显示期间对顶栏、主导航、主内容区、跑马灯包一层 `GUI.enabled = false`（网址栏除外）；`Page_Home.DrawConsultCards` 在 `FaqOverlayBlocksHomeChrome` 时双保险关闭悬停高亮与点击。

### 8.2 资质许可（`Page_QualificationNotice`）

| 项 | 规范 |
| --- | --- |
| **布局** | `MainAxisInset 24px` 双栏（左 240px 评定记录 + 右详情） |
| **页内** | **无**页内标题条、**无**定居点管理底栏（入口在顶栏） |
| **右详情** | `DrawCornerLBrackets` + 底栏「申请评定」（`BottomActionUsedWidth` / `BottomActionVerticalComfort`） |

### 8.3 物资配给（`Page_MaterialAllocation`）

| 项 | 规范 |
| --- | --- |
| **布局** | 第三版三栏 |
| **目录** | 顶栏固定七类（技术资料置顶 + 武器 + 弹药常显）；CE 仅决定 `Ammo_*` 是否进档，不再切换栏数 |
| **数据** | `MaterielCatalogEntryDef` XML 维护（`1.7/Defs/ColonialOffice/DMSNF_MaterielCatalog.xml`；CE 子弹在 `1.7/Mods/Combat Extended/Defs/DMSNF_MaterielCatalog_CE.xml`） |
| **批量步进（默认栏）** | 无修饰键 ±1；Shift ±10；Ctrl/Command ±5；Shift+Ctrl 取 ±10 |
| **批量步进（大宗栏）** | 原材料、织物、弹药：Shift ±100、Ctrl ±10、否则 ±1；Shift+Ctrl 取 ±100 |
| **减量下限** | 减后 ≤0 则结果为 0（购物车行移除） |
| **增量上限** | 受 `MaxPerOrder`、`materielQuota` 钳制；可增量少于步长时只增可增部分 |
| **TipCard** | 物资配给页首发「批量操作提示」场景 |

### 8.4 任务承接（`Page_TaskUndertaking`）

| 项 | 规范 |
| --- | --- |
| **布局** | 双栏（左 220px + 竖分割线 α0.25 + 右弹性详情） |
| **左栏** | 顶 28px 条内 `Tasks_BoardHeader` + `Tasks_NextRefresh`；委托行高 **70px** |
| **右栏** | DRAFT-ORDER、Keyed 摘要（最多 6 行）、预估奖励虚线框、「发布任务至调度网络」按钮 |
| **交互** | **不在此承接**任务；底链「打开任务标签页」 |

### 8.5 特许采办（`Page_ProcurementContract`）

| 项 | 规范 |
| --- | --- |
| **布局** | 双栏（左约 55% + 间距 24px + 右约 40%）；`MainAxisInset 24px` |
| **左栏** | 状态徽章（待签署/执行中/已履行，α0.1 底）、`Procurement_DaysRemaining`、特别调拨提示、DefIcon 封缄清单（32×32 + 名称 Small + ×{required} 右对齐）、`Procurement_ContractAg`、主按钮（签署采办合约 / 调拨特许采办货柜后在目标地图选点，168×36） |
| **右栏** | 采办权益分配 ±10%（单项可至 0%，允许 100/0/0）、军事支援接收人登记行（Royalty）、预期权益预览 |
| **军事接收人 UI** | 左 `Contract_MilitaryRecipient_Label`（Tiny/SpecTextMutedBlue）；右暖铜 `DrawTextLink` + ▼ → `FloatMenu`；**无肖像** |

### 8.6 支援服务（`Page_Cooperation`）

| 项 | 规范 |
| --- | --- |
| **布局** | 左导航 164px；商贸 880；军事 760×1；外部雇佣 480 |
| **军事** | 战斗增援编群×规模 Segmented + 编成表；编群×规模受 CPCB 持有数量解锁（0～5 级）；0 级全部灰显（`SpecDisabledBg`） |
| **火力支援** | 第二张简报已接通后端；含 Segmented / 效果表 / 条件清单 / 「请求炮击」按钮 |
| **后勤** | 仍为旧卡 |

---

## 9. 敌对封锁页（`Page_ColonialOfficeBlocked`，§2.5.8）

**触发**：玩家与 `DMS_Army` 关系敌对（`ColonialOfficeRelationUtility.IsPortalAccessBlocked()`）。

**状态**：主导航/顶栏业务入口灰显禁用；主内容区绘制封锁页；网址栏关闭钮始终可用；底栏跑马灯仅 24px 条带无文字。

**布局（主内容区 body）**：

| 层 | 规格 |
| --- | --- |
| **整区背景** | `SpecPanelBg` 填满 `inRect`；四角 `DrawCornerLBrackets`，色 `SpecDanger`；无黑遮罩 |
| **双栏** | 左 55% / 右 40%；侧 inset 48px；顶对齐 64px |
| **左栏** | 标题 `Medium`+`SpecDanger`；分割线 `SpecDanger` α0.6；原因 `Small`+`SpecTextMutedBlue`；主钮 200×40 暖铜；底链（切换原版/开发者）；可展开联络官对话（3px 军绿条 + `SpecBarBg`）；超出 `BeginScrollView` |
| **右栏** | 三张信息卡（`SpecBarBg`、左 3px `SpecDivider` α0.4、内边距 16px） |

**信息卡内容**：

| 卡 | 标题 Keyed | 内容 |
| --- | --- | --- |
| 1 | `Blocked_Info_LockdownID` | `CF-WEB-LOCKDOWN-{quadrumKey}` |
| 2 | `Blocked_Info_EffectiveTime` | `GenDate.DateFullStringAt(TicksAbs, Vector2)` |
| 3 | `Blocked_Info_Recovery` | `Blocked_Recovery_Body` |

---

## 10. 通用控件与组件

### 10.1 按钮

| 控件 | 规范 |
| --- | --- |
| **主操作按钮** | 启用：背景 `#5A7A4A`、悬停 `#6B8E5A`、字色 `#FAF7F2`；禁用：灰底灰字 |
| **小步进按钮（▲▼）** | 常态深底线框，悬停军绿填充 |
| **文本链接（`DrawTextLink`）** | `SpecWarmCopper` / `SpecWarmCopperHover`；`TooltipHandler.TipRegion` 配 Tooltip |

### 10.2 初次引导提示卡片（`ColonialOfficeTipCard`，§2.5.12）

通用非阻塞引导提示模板，用于页面首次访问时告知玩家隐藏功能。

| 项 | 规范 |
| --- | --- |
| **视觉** | 从容器右上角**侧边滑入**的叠加式卡片（不推动布局），右边缘抵容器右边界；**4px 暖铜**（`SpecWarmCopper`）左竖条 + `SpecPanelBg` 背景 + `SpecDivider` 1px 描边 |
| **尺寸** | 宽度 ≤ 320px 或容器宽 55%（取小），高度自适应（52px 起） |
| **字体** | 标题 `GameFont.Small` / 正文 `GameFont.Tiny` |
| **动效** | 入场 0.25s、退出 0.18s，ease-out `t*(2-t)`，X 轴滑动 |
| **状态** | 内部 `Dictionary<string, float>` 自维护动画状态（独立于 `AnimStates`），`ClearState(tipKey)` 供窗口关闭清理 |
| **存档** | 单项 `bool` flag（`Scribe_Values.Look`），放对应 `GameComponent` |
| **关闭** | 仅手动点击 `[×]`（悬停变 `SpecDanger`），无自动消失 |
| **复用** | 其他页面在 `Draw()` 尾部调用 `ColonialOfficeTipCard.Draw(containerRect, tipKey, visible, title, body, accentColor)`，返回 `true` 时标记已看 |

---

## 11. 动画系统

| 动画 | 曲线 | 时长 | 说明 |
| --- | --- | --- | --- |
| **Tab 切换** | ease-out `t*(2-t)` | 0.18s | alpha `0.3→1`，Y `+6px→0` |
| **主页门面↔值班官** | ease-out `t*(2-t)` | 进入 0.3s / 退出 0.2s | X 轴横滑；过渡中门面叠黑 + `GUI.enabled=false` |
| **FAQ 显隐** | 渐入渐隐 | — | `faqModalOpen` / `faqClosing` / `faqOpenStartRealtime` |
| **TipCard** | ease-out `t*(2-t)` | 入场 0.25s / 退出 0.18s | X 轴滑动 |
| **档案展开** | lerp | 0.2s | `aboutExpandVisual` |
| **档案翻页** | lerp | 0.15s | `aboutPageFadeVisual` |
| **三卡悬停竖条** | ease-out 0.12s | — | 左 2px→4px 军绿竖条荧光衰减 |
| **跑马灯** | 匀速 | — | 20px/s 常态 / 60px/s 悬停 |
| **网址栏钮悬停** | `unscaledDeltaTime*12` | — | 关闭钮暖铜、主页/上一页军绿插值 |

**悬停插值字段命名**：`urlCloseHoverVisual` / `urlHomeHoverVisual` / `urlBackHoverVisual` 等。

---

## 12. 性能策略（§8，P-01~P-13 已落地）

### 12.1 总体原则

- 驱动频率：窗口打开期间 `DoWindowContents` 随 GUI 刷新每帧执行（~数十次/秒）
- 作用域：仅当玩家打开殖民办公室时生效；关闭窗口后开销归零
- 无地图遍历、无寻路、无大量实体查询

### 12.2 已落地缓存

| ID | 项 | 实现要点 |
| --- | --- | --- |
| **P-01** | 特许采办库存 UI 快照 | `EnsureStockUiSnapshot`：30 tick TTL + scope 指纹 |
| **P-02** | 物资目录行高 | `EnsureCatalogLayouts` + scratch 列表 |
| **P-03** | 主导航 Tab `CalcSize` | `EnsureMainNavMetricsCached`（窗宽+语言失效） |
| **P-04** | 顶栏测量 + Map 列表 | `EnsureHeaderLayoutCached`；`EnsurePlayerHomeMapsCacheFresh` + 指纹节流 |
| **P-05** | 网址栏三键宽度 | `EnsureUrlBarButtonWidthsCached`（语言失效） |
| **P-06** | CPCB 条件求值 | `GetCachedConditions` + granted/pending scratch |
| **P-07** | 资质左栏标题截断 | `EnsureLeftRowTitleLayouts` |
| **P-08** | 任务页测量 | 倒计时分割 + 详情 `CalcHeight` 缓存 |
| **P-09** | 购物车 pending 栈 | `pendingStacksScratch` + `CanFulfillCartAllowance` 指纹缓存 |
| **P-10** | 主页 FAQ / 值班官 | FAQ Q&A 高度 + 气泡高度缓存 |
| **P-11** | 支援服务页 | 审查确认已有 scratch + `compositionCache`，无改动 |
| **P-12** | 跑马灯 | profiling 门控，默认保持 `MarqueeTileCount=3` |
| **P-13** | 长列表裁剪 | 特许采办 `DrawItemList`、物资 `DrawCatalog` 仅绘可见行 |

**2026-10-18 追加**：首页档案布局缓存并延迟折叠测量；合作支援复用同次绘制的条件与编队资格快照；物资配给复用绘制汇总并裁剪购物车行；资格公告复用条件缓存；壳层缓存长文本截断结果。绘制透明度改为独立传递，页面/详情/频道/任务行不再重复合成父透明度；暂停时资格选择动画按实时时间推进。

### 12.3 残余低风险项

1. **底栏跑马灯**：每帧 `GUI.BeginClip` 内 3 次 `Widgets.Label`；`marqueeTextWidth` 仅语料变化后首次 `CalcSize`
2. **滚动视图**：RimWorld 自带裁剪与滚动条；P-13 已减列表行绘制量
3. **支援页 `Text.CalcSize`**：仅 2 处，商贸/军事 scratch 与编成缓存已达标

---

## 13. 前端代码结构索引

源码根目录：`Source/DMSNF/ColonialOffice/`（约 98 个 `.cs`，~17760 行；2026-10-18 统计）

### 13.1 壳层（Shell/）

| 文件 | 职责 |
| --- | --- |
| `Dialog_DMSColonialOffice.cs` | 主 Window、网址栏/顶栏/六 Tab/FAQ/历史栈、主页子状态机 |
| `ColonialOfficeUIUtility.cs` | 色板常量、`DrawColoredLabel`、`SafeSymbol`、`DrawCornerLBrackets`、`DrawDutyOptionButton`、`DrawTextLink`、`DrawSmallStepButton` 等 |
| `ColonialOfficeSection.cs` | 分区枚举（Home/Qualifications/Materiel/Tasks/Procurement/Support） |
| `ColonialOfficeHomeTypes.cs` | `ColonialOfficeHomeSubView`（Landing/DutyOfficer）、`DutyChatLine`、`DutyChatSpeaker` |
| `ColonialOfficeMarqueeText.cs` | 跑马灯语料组装与绘制 |
| `ColonialOfficeMarqueeExtension.cs` | Harmony 预留扩展钩子（`ExtraNewsKeys`） |
| `ColonialOfficeTipCard.cs` | 通用初次引导提示卡片 |
| `IColonialOfficePage.cs` | 子页接口 |

### 13.2 页面（Pages/）

| 文件 | 对应 Tab |
| --- | --- |
| `Page_Home.cs` | 主页（门面/FAQ/值班官） |
| `Page_QualificationNotice.cs` | 资质许可 |
| `Page_MaterialAllocation.cs` | 物资配给 |
| `Page_TaskUndertaking.cs` | 任务承接 |
| `Page_ProcurementContract.cs` | 特许采办 |
| `Page_Cooperation.cs` | 支援服务 |
| `Page_ColonialOfficeBlocked.cs` | 敌对封锁 |

### 13.3 相关 Def

| Def | 路径 | 用途 |
| --- | --- | --- |
| `MaterielCatalogEntryDef` | `Def/MaterielCatalogEntryDef.cs` | 物资目录条目 |
| `ProcurementBundleDef` / `ProcurementBundleSlot` | `Def/ProcurementBundleDef.cs` | 特许采办套餐 |
| `NewsEntryDef` | `Def/NewsEntryDef.cs` | 跑马灯新闻条目 |

---

*文档来源：`ColonialOffice.md`（2026-07 同步）。如与代码冲突，以代码实现为准。*
