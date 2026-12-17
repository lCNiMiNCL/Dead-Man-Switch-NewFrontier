# 新对话继承提示词（殖民办公室）



> **状态：历史交接快照（最后同步 2026-07）。** 2026-10 的合约结算持久化、地图绑定、委托/支援复验与 UI 优化未逐项同步到本文；权威实现请以 [ColonialOffice.md](./ColonialOffice.md) 为准。
>
> 将下方「可复制块」整段粘贴到新对话首条消息。权威实现说明见同目录 **`ColonialOffice.md`**（§2.1.1 / §2.2 / §2.5.6～§2.5.11 / §4 / §5）。新闻生成机制教程另见 **`跑马灯新闻生成机制.md`**。末次文档同步：**2026-07**（底栏跑马灯 **NEWS v4 Def 驱动：NewsEntryDef + DMSNF_NewsEntries.xml + BuildNewsPool 池分发 + `ColonialOfficeMarqueeExtension.ExtraNewsKeys` Harmony 预留**、槽位**确定性选派系**、**NewsEntryDef 校验器（key 非空/去重/语言存在性）**、旧 Pattern 备份 + **`UseDynamicDiplomaticRelations`** Mod 设置 + 军事支援接收人、收益比例结算前可调、Royalty 门控、**`ColonialOfficeTipCard` 通用初次引导提示** + **CPCB 评定条件重设：制作记录+经营天数+财富+运输仓发射** + **配额点数小数化（`quotaPerUnit` 可 <1，0.1 粒度，全局非 CE 专属）+ CE 联动弹药目录：常规弹种精简 + Prometheum/FSX 燃料，补货上限人工校准后验收通过**）。



---



## 可复制块（粘贴到新对话）



```markdown

【继承 · DMSNF 殖民办公室】



## 仓库

- 模组：`<RimWorld>/Mods/The-Deadman-s-Switch-New-Frontier`

- 文档：`Source/DMSNF/Docs/ColonialOffice.md`（改代码前先读 §2 / §4）

- 本提示词：`Source/DMSNF/Docs/ColonialOffice_NewChat_Handoff.md`

- 构建：`dotnet build Source/DMSNF/DMSNF.csproj`

- 语言：简体中文；色板用 `ColonialOfficeUIUtility`（`SpecDisabledBg` 等），勿自造别名



## 源码目录（`Source/DMSNF/ColonialOffice/`）

- **`Shell/`** — `Dialog_DMSColonialOffice`、UI 工具、**`ColonialOfficeMarqueeText`**（底栏新闻跑马灯）、**`ColonialOfficeTipCard`**（通用初次引导提示卡片）

- **`Pages/`** — 六 Tab + **`Page_ColonialOfficeBlocked`**（敌对封锁）

- **`GameComponents/`** — CPCB、定居点、物资配额、**特许采办**、特许采办比例（含军事接收人）、工人队、**制作记录**（CraftingHistory）

- **`ColonyScope/`** — 主要/附属定居点

- **`Qualification/`** — CPCB 考证与物资 `QualRequirement_*`

- **`Materiel/`** + **`Def/`** — 物资目录（**`MaterielCatalogEntryDef`**）+ 特许采办套餐（**`ProcurementBundleDef`** / **`ProcurementBundleSlot`**）

- **`Procurement/`** — 特许采办生成、库存、**`ProcurementMilitaryRecipientUtility`**、结算、**`CompCharteredProcurementPod`**、**`CharteredProcurementPodDelivery`**、**`CharteredProcurementManifestMath`**

- **`Support/`** — 军事/商贸/后勤支援、许可矩阵、公平填点

- **`Commission/`**、`Quest/`、`Harmony/`、`Debug/`

- **`Integration/`** — VEF/CE 桥、**`ColonialOfficeRoyaltyIntegration`**（Royalty 运行时门控）

- 模组设置：`Source/DMSNF/DMSNF_Mod.cs`、`DMSNF_ModSettings.cs`（特许采办规模系数 0.5～3.0；**底栏跑马灯** `colonialOfficeMarqueeEnabled` **默认开**；**动态外交关系检测** `useDynamicDiplomaticRelations` **默认关**；**恢复默认** `ResetToDefaults`）

- 命名空间仍为 **`DMSNF.ColonialOffice`**（Harmony 通讯补丁为 **`.Harmony`**）



## 玩家术语

- **主要定居点** / **附属定居点** / **变更申报**

- 存档：`GameComponent_DMSNFColonialOfficeColonyScope`（`primaryAuditMapUniqueId` + `annexMapUniqueIds`）

- **CPCB** `obtainedMask` = 派系全局；与变更申报无关

- **敌对界面**：与 `DMS_Army` 敌对时主内容区封锁页（§2.5.8）；导航灰显，底链仍可调试



## 底栏跑马灯新闻（§2.1.1，开发中）

- **定位**：DMS_Army **官网门户**底栏滚动公告；口吻以舰队/殖民办公室为中心，**非**中立电讯摘要
- **开关**：**`DMSNF_ModSettings.colonialOfficeMarqueeEnabled`**，**默认 `true`**；模组设置 → **新边疆** →「启用殖民办公室底栏跑马灯新闻（开发中，默认开启）」；**`ResolveColonialOfficeMarqueeEnabled()`**；**`ResetToDefaults`** 重置为开。**动态外交关系检测**：**`useDynamicDiplomaticRelations`**（**默认关**），适配修改 AI 派系好感度的模组。
- **关闭 / 敌对**：仍绘 **24px** 条带（背景 + 顶线），**不绘文字**（与 §2.5.8 敌对一致）
- **句型语料（Def 驱动）**：**NEWS 体系**：`NewsEntryDef`（`Def/NewsEntryDef.cs`，`NewsScene` Fleet/Army × `NewsCategory` Friendly/Neutral/Hostile/PirateOnly/RenegadesOnly）由 **`1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`** 维护（28 条），运行时经 `BuildNewsPool` 聚合为池（FleetFriendly/FleetNeutral/FleetFriendlyMerged（默认预合并）/FleetHostile/FleetPirate/FleetRenegades（RenegadeClan 集成）/ArmyFriendly/ArmyNeutral/ArmyFriendlyMerged（默认预合并）/ArmyHostile）+ 固定开头 **`Marquee_Opener`** + 兜底 **`Marquee_Idle`**；旧 **`Pattern_*`**（1_1 纯文本、2_1～2_3 单派系、3_1～3_14 双派系位形）与旧 **`Marquee_Fallback`** 已由 NEWS 取代，全部**注释保留于 XML 作备份**；中英同步，见 **`ColonialOffice.md` §5**。**校验**：`NewsEntryDefValidator` 加载期校验 key **非空 / 去重 / 语言文件存在性**（`HaveTextForKey`），第三方错 key 立即 `Log.Error`。**第三方扩展**：① 纯 XML 追加 `NewsEntryDef` 节点 + 语言键（推荐，零代码）；② 运行时向 **`ColonialOfficeMarqueeExtension.ExtraNewsKeys`** 追加 Keyed 键（Harmony 预留钩子）
- **组装**：**`ColonialOfficeMarqueeText.BuildMarquee`** → **`PreOpen`** 洗牌拼接 **`"    |    "`**；**8 槽位（单派系 ×4 + 双派系 ×4）**；槽位选派系为**确定性洗牌**（候选 Fisher-Yates 打乱后顺序取，候选充足时槽位内派系唯一）；DMS 显示名优先 **`ContactFaction`**，否则 **`FirstFactionOfDef(DMS_Army)`**；他派系句仅 **`FirstFactionOfDef` 非空** 时入池
- **勿改**：`MarqueeTileCount=3`、滚动速度常量除非 profiling（§8.5 P-12）



## 特许采办（§2.5.9，已实现）

- **`GameComponent_DMSNFColonialOfficeProcurement`**：季度首日草案 → 签署 → 每季度 1 次特许采办货柜调拨 → 封缄清单精确核验 → 结算（可断点续付，详见 `ColonialOffice.md` §2.5.9）

- **套餐驱动清单**：**`ProcurementBundleDef`**（**`1.7/Defs/ColonialOffice/DMSNF_ProcurementBundles.xml`**；CE 弹药见 **`1.7/Mods/Combat Extended/Defs/DMSNF_ProcurementBundles_CE.xml`**）

  - **无证**（`obtainedMask=0`）→ 空清单、`contractSilverValue=0`、UI「合约价值：—」

  - 候选池 = 玩家 **Has(requiredBranch)** 的全部套餐；池内 **`weight`** 加权随机 1 个 → 槽位洗牌填行

  - 槽位 **`catalogEntries`** 引用 **`MaterielCatalogEntryDef.defName`**（非 `thingDef`）；填不满 `minTotalLines` 则换池内另一套餐重试

  - **Ag 锚定**仍用持证 **enum 最高档**（`ResolveHighestObtainedBranch`）；数量由 `AllocateInitialQuantities` + `TuneToTargetAg` 生成

  - v1 **不显示套餐名**；首期仅 `requiredBranch` 主题匹配

- **`CompCharteredProcurementPod`**：复用 DMS 补给货柜的贴图、空投/离场特效与升降底座，但按 **`ThingDef + 数量`** 逐项核验封缄清单；不生成 Quest，不进入 DMS 任务池

- **`CharteredProcurementPodDelivery`**：由玩家通过 `Designator_CharteredProcurementPodDrop` 指定 3×3 投放点；着陆后自动装填清单指定物品

- **`HarmonyPatch_TransporterUtility_CharteredProcurement`**：原版装载对话框只显示封缄清单物品并排除殖民者；特许货柜自身隐藏原版装载 Gizmo，仅使用专属自动装填命令

- **`ProcurementContractGenerator`** + **`ProcurementBundleSelector`** / **`ProcurementBundleValidator`**

- 违约：`defaulted` 本季度暂停服务，UI 立即刷新新草案（无违约页）

- **收益比例**：**`GameComponent_DMSNFColonialOfficeProcurementSplit`** + **`ProcurementSplitMath`**（**`MinPercentPerSlot=0`**，允许 **100/0/0**）；**`CanAdjustProcurementTerms`** = `!违约 && !已履行` → **签署后至开始结算前仍可 ±10%**；须点「确认分配方案」写入存档

- **军事支援接收人**（Royalty）：**`favorRecipientPawn`** 存于 **`ProcurementSplit`**；军事行下 **暖铜链接 + FloatMenu**，点选**立即保存**；候选 = 全图+商队自由殖民者且 **`royalty != null`**；未指定时结算默认链：**联络员 → 领袖 → 首个合格**；失效 → **`Contract_MilitaryRecipient_Invalid`** 并清空指定

- **库存**：**`ProcurementColonyInventory.IsEligibleProcurementStock`** 排除禁运；UI 与装舱一致

- 规模：`DMSNF_ModSettings.procurementContractScale`，下季度首日生效；选项滑条实时显示档位；**恢复默认** 重置为 `1.0`

- **空表 UI**：无证 → `EmptyDraft_NoQual`；有证但生成失败 → `EmptyDraft_Failed`

- **Dev**：**模拟结算** 须已签订 && !已履行 && !违约；否则灰显 + Keyed Tooltip（`CanDevSimulateSettlement`）



## 关系与门禁

- **`ColonialOfficeRelationUtility.IsPortalAccessBlocked()`** = 敌对 → 封锁页

- **`IsServiceSuspended()`** = 敌对或本季度违约 → 业务 API 拒绝（非封锁页）



## CPCB 与军事支援许可（§2.5.7）

- **许可等级 = 已持有 CPCB 数量**（0～5）；0 档 = 0 级（战斗增援全灰显）
- **评定条件**：五证条件含**研究完成** + **制作记录** + **时间/财富/发射**三类；BS 附加经营≥30天+财富>30000；MN/SE/WP/PM 各有制作计数要求（见 `CpcbQualificationEvaluator`）
- **制作记录**：`GameComponent_DMSNFColonialOfficeCraftingHistory`（`craftingRecords` + `transportPodLaunched`），由 `HarmonyPatch_GenRecipe_RecordCraftedItem` / `HarmonyPatch_CompLaunchable_RecordTransportPodLaunch` 自动记录
- Dev 验收：**开发者 → 打开 CPCB 档案调试**（`Dialog_DMSColonialOfficeDevQualifications`）



## 配额点数（CPCB 经济）

- 开局默认 **0**；外部 Scenario 用 **`ScenPart_ColonialOfficeInitialQuota`**

- 首次发证 **+500**；**每季度第 1 天** `持证数 × 500`



## Royalty 门控（§2.5.11）

- **`ColonialOfficeRoyaltyIntegration`**：`IsRoyaltyActive` / `SupportsMilitaryPayoutSplit` / `SupportsWorkerTeam`

- **无 Royalty**：特许采办隐藏军事分成与接收人；后勤隐藏工人队；不执行 `GainFavor`

- **有 Royalty**：honor 经 **§2.5.9 接收人** → `GainFavor`；工人队仍走许可 Def；全无受体 → **`Procurement_Payout_MilitarySkipped`**

- **军事 M / 工人队 / 穿梭机着陆去 Royalty 化**：后续迭代（见 `ColonialOffice.md` §2.5.11 残余风险）



## 定居点 Map 属性

- **`Dialog_DMSColonialOffice.PrimarySettlementMap`**（原 `DemoSelectedHomeMap`）；特许采办/支援/物资/定居点弹窗共用

- **`PreOpen`** 时 **`ProcurementSplit.RecordOfficeNegotiator(Negotiator)`** 供军事 honor 默认链



## UI 壳层（定稿要点）

- 主导航六 Tab：**无**长 Tooltip（`MainNav_Tip_*` 已删）

- 顶栏：`HeaderHeight = 96`；`y3 = y2 + contactH + 4`；资质页无底栏定居点控件



## 关键路径速查

| 职责 | 路径 |

|------|------|

| 主窗体 | `Shell/Dialog_DMSColonialOffice.cs`（含 **`PrimarySettlementMap`**、`DrawFooterMarquee`） |

| 跑马灯语料 | `Shell/ColonialOfficeMarqueeText.cs` + **`Shell/ColonialOfficeMarqueeExtension.cs`**（Harmony 预留钩子） |
| 新闻条目 Def | `Def/NewsEntryDef.cs` + **`1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`** |
| 通用提示卡片 | `Shell/ColonialOfficeTipCard.cs` |
| 制作记录 Harmony | `Harmony/HarmonyPatch_GenRecipe_RecordCraftedItem.cs` |
| 运输仓记录 Harmony | `Harmony/HarmonyPatch_CompLaunchable_RecordTransportPodLaunch.cs` |
| 制作历史 GC | `GameComponents/GameComponent_DMSNFColonialOfficeCraftingHistory.cs` |
| 敌对封锁 UI | `Pages/Page_ColonialOfficeBlocked.cs` |

| 特许采办 UI | `Pages/Page_ProcurementContract.cs` |

| 特许采办逻辑 | `GameComponents/GameComponent_DMSNFColonialOfficeProcurement.cs` |

| 特许采办权益比例/接收人 | `GameComponents/GameComponent_DMSNFColonialOfficeProcurementSplit.cs` |

| 军事接收人解析 | `Procurement/ProcurementMilitaryRecipientUtility.cs` |

| 特许采办结算 | `Procurement/ProcurementSettlement.cs` |

| 特许采办套餐 XML | `1.7/Defs/ColonialOffice/DMSNF_ProcurementBundles.xml` |

| 特许采办货柜 Def | `1.7/Defs/ColonialOffice/DMSNF_CharteredProcurement.xml` |

| 特许采办货柜组件 | `Procurement/CompCharteredProcurementPod.cs` + `CompProperties_CharteredProcurementPod.cs` |

| 物资目录 XML | `1.7/Defs/ColonialOffice/DMSNF_MaterielCatalog.xml` |

| 套餐选择 | `Procurement/ProcurementBundleSelector.cs` |

| Royalty 门控 | `Integration/ColonialOfficeRoyaltyIntegration.cs` |

| 特许采办库存 | `Procurement/ProcurementColonyInventory.cs`（禁运物排除） |

| 支援 UI | `Pages/Page_Cooperation.cs` |

| 开发者 | `Debug/Dialog_DMSColonialOfficeDeveloper.cs` |

| Keyed | `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`（中英均含 Pattern + NEWS 键） |



## 协作原则（八荣八耻）

认真查代码、复用现有 API、勿臆想业务、改完 `dotnet build`。

```



---



## 变更摘要（供快速回忆）



| 主题 | 说明 |

|------|------|

| 目录结构 | `ColonialOffice/` 下按 **Shell / Pages / Procurement / …** 分子文件夹 |

| 特许采办闭环 | 草案/签订/穿梭机装舱/离图结算；`Procurement/` + `GameComponent_DMSNFColonialOfficeProcurement` |

| 敌对界面 | 全宽双栏 + 三信息卡；敌对时跑马灯 **无文字**；联络官/原版通讯/开发者可点 |

| **底栏跑马灯** | **NEWS v4 Def 驱动**：`NewsEntryDef`（`Def/NewsEntryDef.cs`）+ **`1.7/Defs/ColonialOffice/DMSNF_NewsEntries.xml`**（28 条）+ `BuildNewsPool` 池分发 + **`ColonialOfficeMarqueeExtension.ExtraNewsKeys`** Harmony 预留；固定开头 **`Marquee_Opener`** + 兜底 **`Marquee_Idle`**；旧 **Pattern_1_1～3_14** 与 **`Marquee_Fallback`** 注释保留 XML 备份；**Mod 设置默认开**；开启后 DMS 中心官网新闻口吻；**`UseDynamicDiplomaticRelations`** 适配好感度模组（默认关）；**RenegadeClan 集成（RenegadesOnly 池）**；**8 槽位（单派系 ×4 + 双派系 ×4）**；默认模式过滤敌对（Pirate/Renegades 例外） |

| 特许采办左栏 | 状态徽章、DefIcon 列表、进行中不足数量 `SpecAmber`、签订不要求库存；空表/无价文案 |

| 特许采办套餐 | 10 个主题套餐（BS/MN/SE/WP/PM 各 2）；槽位白名单；**勿用 Synthread** |

| 可制造织物 | 特许采办/目录仅 **Polyester、Plasfiber**（DMS）；**Synthread 已从目录移除** |

| 收益比例 | 允许 100/0/0；**签订后至离港结算前**仍可改；确认框写入 `ProcurementSplit` |

| **军事支援接收人** | **`favorRecipientPawn`**；暖铜 **FloatMenu** 立即保存；默认链联络员→领袖→首个合格；失效 **`Contract_MilitaryRecipient_Invalid`** |

| Mod 设置 | `procurementContractScale` 0.5～3.0；**`colonialOfficeMarqueeEnabled` 默认开**；滑条下实时显示「当前档位」；**恢复默认** |

| Dev 模拟结算 | 已签订且未履行且未违约才可点；否则灰显 + Tooltip |

| 配额经济 | 开局 0；发证 +500；每季度首日 持证×500 |

| Royalty | 军事 M / 工人队需 Royalty；无 DLC 功能降级；替代交付待后续 |

| 特许采办库存 | `GetStockCount` 与装舱统一排除禁运堆叠 |

| 遗留清理 | `Page_Placeholder` / `DemoProductionQualTier` 已删；`PrimarySettlementMap` 重命名 |

| 主导航 | **无** Tab 长 Tooltip（`MainNav_Tip_*` 已移除） |

| 军事许可 | **CPCB 持有数量** 驱动 0～5 级 |
| **CPCB 条件重设** | 五证新增制作记录条件（MN 破片手榴弹×5、SE 高级零部件×5+运输仓发射、WP 栓动步枪×5、PM 医药×12）；BS 新增经营≥30天+财富>30000；`GameComponent_DMSNFColonialOfficeCraftingHistory` + 两个 Harmony Patch |

| 定居点 UX | 顶栏 96px、资质页无底栏 |

| **性能优化 P-01～P-13** | 特许采办库存 UI 快照；壳层 Nav/Header/UrlBar/Map 缓存；资质 CPCB 条件+标题缓存；物资目录+购物车 scratch；任务/主页测量缓存；特许采办+物资可见行裁剪；支援页审查无改动；跑马灯 **默认开**（绘制开销受 P-12 约束，可在模组设置关闭）；**`MarqueeTileCount=3` 不改**（§8.5 P-12） |

| 特许采办右栏 UI | 已移除「预期回报」旁 `[?]` 与 `Contract_TotalPreview_Tip` Keyed |
| **初次引导提示** | **`ColonialOfficeTipCard`** 通用组件：右侧滑入叠加式卡片、暖铜左竖条、手动关闭、单项 flag 存档；首发场景为物资配给页 Shift/Ctrl 批量操作提示 |
| **CE 联动（CPCB + 物资配给）** | **CE 激活时**：MN 手榴弹需求 5→**20 个**（CE 下为弹药、无品质，制作记录按堆叠数量计数）；WP 步枪需求 5→**3 把** + 新增 **200 发 .303 British 弹药**（任一弹种合计）；弹药栏**仅常规弹种**：50AE/338Lapua（FMJ/AP，qpu 0.1/0.2、每次补货上限 150）、12Gauge（鹿弹/EMP 弹，上限 18/9）、50BMG（FMJ/AP，qpu 0.5、上限 90/60）、20x102（仅 AP，上限 27）、CE 破片手榴弹（上限 23）；原材料栏 **Prometheum/FSX**（`AnyOf(五证)`、Bulk、初始约 15/11 个）。非 CE 行为不变（`1.7/Mods/Combat Extended/Defs/DMSNF_MaterielCatalog_CE.xml` + `CpcbQualificationEvaluator` + `HarmonyPatch_GenRecipe_RecordCraftedItem`） |
| **配额点数小数化** | **`quotaPerUnit` 支持 <1**（0.1 粒度、校验 >0，**全局非 CE 专属**）：`MaterielCatalogEntryDef`/`MaterielCatalog.Offer`/`quotaBalance`/`pendingQuotaCost` 全链路 int→float；UI 用 `FormatQuotaAmount`（"0.##"）显示；特许采办生成按 qpu 小数重算数量（`TuneToTargetAg` 步长跳进收敛）；旧存档配额 int 值可读入（`Scribe` float 兼容） |



末次已知构建：`dotnet build` 0 错误；**P-01～P-13 性能优化已落地**；**跑马灯 NEWS v4 Def 驱动落地（28 条：NewsEntryDef + DMSNF_NewsEntries.xml + `ColonialOfficeMarqueeExtension` 扩展钩子 + RenegadeClan 集成 + 8 槽位（单派系×4 + 双派系×4）+ 默认模式过滤敌对（Pirate/Renegades 例外），旧 Pattern 备份）+ Mod 开关已落地（默认开）+ 槽位确定性选派系 + 校验器 key 存在性检查**。


