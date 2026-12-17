# TODO - ColonialOffice

## 内容有：

殖民办公室子系统：通讯入口、多页 UI、CPCB 资质评定、合约征购、物资配给、支援服务、配额经济、跑马灯新闻、Royalty 门控。

说明与路线图见：[ColonialOffice.md](./ColonialOffice.md)。

> ⬜待办 🔵进行中 🟡待验证 ✅已完成 ⚪已废弃 ｜ 优先级 T0~T3（详见 [总表](../TODO.md)）

## 已验证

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

## 待办

- ⬜ `CO-008`（T3）— TipCard 引导扩展（GAP-03）
  - 验收标准：新增 4 张 TipCard 首发场景 + 存档 seen flag，关闭后不再出现。场景：① 首次进资质 Tab 无任何证时「如何申请 CPCB」；② 征购页首次打开时「合约季度周期 / 收益分配可调窗口」；③ 支援页首次打开军事频道时「CPCB 数量解锁许可等级」；④ 敌对封锁页首次触发时「如何恢复关系」。
  - 关联文件：`Source/DMSNF/ColonialOffice/Shell/ColonialOfficeTipCard.cs`，4 个 Page_*.cs 调用点 + GameComponent seen flags
  - 备注：TipCard 组件已就绪（物资配给页批量操作用法可参考）。

- ✅ `EN-001`（P3/T3）— 英文翻译补全（CR-T1）
  - 验收标准：`1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml` 补齐 16 键后，PowerShell 解析中文 665 键 vs 英文键之差为 0。翻译文案需由人工提供，不自动生成。
  - 关联文件：`1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`，[EN-001 翻译清单](./EN-001_Translation_Key_Gaps.md)
  - 备注：16 键分组：配额发放消息 ×3、开局配额场景 ×2、定居点申报与附属管理 UI ×11。2026-08-17 已补齐。详见 Docs/EN-001_Translation_Key_Gaps.md。


### 2026-09-16 全量审计发现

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

## 已完成

- ✅ `CO-007`（T2）— 火力支援 UI 恢复 + 后端接通（GAP-01）
  - 验收标准：① `FireSupportBriefUiEnabled = true` 打开且 UI 无红字 ✅；② 迫击炮 / 榴弹炮分段切换正常，KV 效果表刷新 ✅；③ 条件列表真实显示并通过/失败 ✅；④ 点击按钮进入真实选点，发起时按弹种扣配额（192～1024）并记录冷却 ✅；⑤ 已取消原版 LineOfSight 与请求者距离限制，远程可越视距/越距离选点 ✅；开始选点时自动关闭办公室 UI ✅；⑥ 作战支援卡原功能无回退 ✅；⑦ CE 环境下可正常生成炮弹（与 DMS 原版一致的非 CE 弹头回退路径）✅。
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
    - B-4 征购 55:40 右栏收益分配卡片化（已含 DrawPanelChrome L 角标 + 描边，无需改动）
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
  - 备注：业务逻辑已落地（CPCB 评定/合约征购/物资配给/支援服务/配额经济均已完成），见 `CO-003`/`CO-004`。
- ✅ `CO-003`（原 `WN-006`，T2）— CPCB 五档评定专页（资质只读）
  - 验收标准：顶栏或专页展示只读资质/配额。
  - 关联文件：`Source/DMSNF/ColonialOffice/Pages/Page_QualificationNotice.cs`
  - 备注：已完成。`Page_QualificationNotice.cs` 实现了 CPCB 五档评定专页（左栏评定记录 + 右栏详情 + 底栏申请评定按钮）。
- ✅ `CO-004`（原 `WN-007`，T2）— 征购/兑换闭环
  - 验收标准：占位页替换为可玩最小闭环（交易或兑换入口 + 结算规则文档化）。
  - 关联文件：`Source/DMSNF/ColonialOffice/Pages/Page_ProcurementContract.cs`，`Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeProcurement.cs`
  - 备注：已完成。`Page_ProcurementContract.cs` 实现双栏征购 UI；`GameComponent_DMSNFColonialOfficeProcurement.cs` 季度首日 `ProcurementContractGenerator.GenerateDraft` → 签订 → `hasCalledShuttleThisQuadrum` 穿梭机 → `ProcurementSettlement.PayBaseContract` 离图结算链路完整。
  - 备注：2026-08-02 修复。小额合约军事分成换算不足 1 点时结算为 0（256 配额点/点声望，整数除法），全选军事且合约 <256 银时三项收益全空；改为军事比例 >0 时保底 1 点声望，见 `ProcurementSettlement.PayBaseContract`。

## 关联审查问题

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
