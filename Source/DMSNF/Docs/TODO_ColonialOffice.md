# TODO - ColonialOffice

殖民办公室子系统：通讯入口、多页 UI、CPCB 资质评定、特许采办、物资配给、支援服务、配额经济、跑马灯新闻、Royalty 门控。说明、路线图与实现细节见 [ColonialOffice.md](./ColonialOffice.md)。

> **分支 WIP 计划**：殖民办公室 UI 重构的详细计划、暂停状态与 COUI 任务见 [ColonialOffice_UI_Rework_TODO.md](./ColonialOffice_UI_Rework_TODO.md) 与 [ColonialOffice_Pause_2026-11-23.md](./ColonialOffice_Pause_2026-11-23.md)。本文件仅保留主线当前任务状态。

> ⬜待办 🔵进行中 🟡待验证 ✅已完成 ⚪已废弃 ｜ 优先级 T0~T3（详见 [总表](../TODO.md)）

## 待验证

- 🟡 `CO-007`（T2）— 火力支援 UI 恢复 + 后端接通（GAP-01）
  - 代码已接通：`FireSupportBriefUiEnabled = true` 显示第二张简报；迫击炮 / 榴弹炮分段、KV 效果表、条件清单、按弹种扣配额（192～1024）并记录 DMSNF 独立冷却；右键/ESC 取消选点不扣费；已取消原版 LineOfSight 与请求者距离限制；CE 下走原版非 CE 弹头回退路径（§2.5.10）。
  - 待办：游戏内最终验收。
  - 关联文件：`Pages/Page_Cooperation.cs`、`Support/ColonialOfficeSupportPermitBridge.cs`、`Support/ColonialOfficeFireSupportEffectUtility.cs`、`Support/ColonialOfficeFireSupportAmmo.cs`、`GameComponents/GameComponent_DMSNFColonialOfficeSupportDeployments.cs`。

- 🟡 `CO-018`（T3）— 制作/运输仓发射记录按玩家派系过滤
  - 已实现：制作检查 `worker.Faction`，发射检查 `parent.Faction`；2026-10-18 实测未发现非玩家记录。
  - 待办：原版特殊调用路径仍建议做源码级抽查。
  - 关联文件：`Harmony/HarmonyPatch_GenRecipe_RecordCraftedItem.cs`、`Harmony/HarmonyPatch_CompLaunchable_RecordTransportPodLaunch.cs`。

## 待办

- ⬜ `CO-008`（T3）— TipCard 引导扩展（GAP-03）
  - 验收标准：新增 4 张 TipCard 首发场景 + 存档 seen flag，关闭后不再出现。场景：① 首次进资质 Tab 无任何证时「如何申请 CPCB」；② 首次打开特许采办页时「采办季度周期 / 收益分配可调窗口」；③ 首次打开支援页军事频道时「CPCB 数量解锁许可等级」；④ 敌对封锁页首次触发时「如何恢复关系」。
  - 关联文件：`Shell/ColonialOfficeTipCard.cs`，4 个 `Page_*.cs` 调用点 + `GameComponent` seen flags。
  - 备注：TipCard 组件已就绪（物资配给页「批量操作提示」可参考，§2.5.12）。

## 其他未排期（详见主文档 §7 / §9.3）

- 🟡 FAQ 三卡滚动锚点（120 / 260 / 400 / 540）待文案定稿后重测（§2.5.3）。
- ⬜ 后勤 Tab 仍为旧卡；工程劳工许可冷却未在桥接层校验，`DMS_Civilian` 在 Core 仍标 WIP。
- ⬜ 路线图 E：叙事事件 / `TODO_WorldAndNarrative` 未接办公室。
- ⬜ Royalty 架构解耦：军事 M 替代交付、许可桥接反射化、穿梭机着陆与 Worker 解绑（§2.5.11 残余风险）。

## 已完成（历史）

- 2026-10-18 实机验证通过：特许采办、委托板、资格、物资、支援及 UI 修复。
- 2026-08-12 Phase A 验收：`CO-005`（A-1-1～A-1-8 + L11～L14）全部通过。
- 2026-09-16 全量审计的 `CO-010`～`CO-018` 已修复并关闭；`CO-001`～`CO-006`、`CO-009` 与 `EN-001` 等已完成。
- 当前功能状态与性能项见 [ColonialOffice.md](./ColonialOffice.md) §7.1、§8.2、§9.2。

## 关联审查与归档

- 历史审查记录：[archive/TODO_CodeReview.md](./archive/TODO_CodeReview.md)
- 翻译一致性由 `tools/validate_config.py` 守护；历史翻译清单 [archive/EN-001_Translation_Key_Gaps.md](./archive/EN-001_Translation_Key_Gaps.md)（已归档）。
