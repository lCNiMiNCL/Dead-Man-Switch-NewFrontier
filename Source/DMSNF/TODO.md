# DMSNF 开发 TODO 总表

这份是总入口，只放规则、阶段目标与当前重点；具体任务写在各模块分表，已完成项见 [CHANGELOG](../../CHANGELOG.md) 与各分表。

## 状态标记

> ⬜ 待办 ｜ 🔵 进行中 ｜ 🟡 待验证 ｜ ✅ 已完成 ｜ ⚪ 已废弃

## 优先级

> **功能型任务**（新增功能 / 数值 / 资源）用 T：
> T0 卡主线/卡发布 ｜ T1 当前阶段高优 ｜ T2 中优排期 ｜ T3 可延后
>
> **代码审查修复**（见 [CodeReview 归档分表](Docs/archive/TODO_CodeReview.md)）用 P：
> P0 影响正确性，优先处理 ｜ P1 架构改进 ｜ P2 清理简化 ｜ P3 命名与文档

## 维护约定

> 完成项更新分表与 CHANGELOG；总表只维护规则、阶段、当前重点。

## 阶段目标

- `阶段一`：生产/生化/改装，数值和兼容性稳定
- `阶段二`：太空项目拓展（终端、载荷入口、基础在轨逻辑、轨道经济）
- `阶段三`：殖民办公室深化、探索内容、新任务、叙事者

## 分表入口

- [SpaceProject](Docs/TODO_SpaceProject.md)
- [Production](Docs/TODO_Production.md)
- [Biotech](Docs/TODO_Biotech.md)
- [Retrofit](Docs/TODO_Retrofit.md)
- [ColonialOffice](Docs/TODO_ColonialOffice.md)
- [WorldAndNarrative](Docs/TODO_WorldAndNarrative.md)
- [RailAutomation](Docs/TODO_RailAutomation.md)
- [CodeReview（归档）](Docs/archive/TODO_CodeReview.md)

## 外部前置接入（占位）

以下仓库将作为 DMSNF 的前置依赖，当前仅记录，暂不接入。

- ⬜ **PioneerFramework**
  - 仓库：<https://github.com/lCNiMiNCL/PioneerFramework>
  - 状态：待接入
  - 角色：为 SpaceProject 提供 UI 窗口、轨道数据、蓝图生成、客制化、地图等框架层；DMSNF 负责填充内容
  - 关联任务：`SL-001`/`SL-003`/`SL-006`（见 [SpaceProject 分表](Docs/TODO_SpaceProject.md)）
- ⬜ **Rimpipe**
  - 仓库：未公开
  - 状态：未公开配套仓库（暂未接入），性质待定
  - 备注：接入时机与角色待确认后补充

## 当前重点

- 🟡 数值与兼容验证：`Production` `PR-001`、`Biotech` `BC-001`、`Retrofit` `RT-001`/`RT-002`（T1）待玩家实测；🔵 `Retrofit` `RT-007`（T2）Patch 模板一致性巡检。详见各分表。
- 🟡 `SpaceProject`：`SP-001`（按 PFL 分类重排源码/Def/贴图，待实机复核）、`SP-002`、`SP-004`、`SP-005` 已完成（后三项已实机验收：试车台 4×4 与贴图重算、11-27 表现与数值复核，注热 120 °C、8 邻格灼伤）；`SP-003`（PFL 飞行事件，T0）被外部阻塞——2026-11-28 只读调研确认 PFL 连物品装载链路都还没有（`F4-7` 未做）；🔵 `SP-007`（配置防回归/英文/文档）进行中；🟡 `SL-002`（载荷 Recipes）已落地 3 条 T1 民用配方、待实机验证；`SP-006`（研究解锁物）、`SL-001`/`SL-006`（终端/空间站）可先准备。详见 [分表](Docs/TODO_SpaceProject.md)。
- `ColonialOffice`：`CO-005`、`CO-010`~`CO-018` 已完成并实机验证；后续仅保留数值调优与新增引导项。详见 [分表](Docs/TODO_ColonialOffice.md)。
- 🔵 `WorldAndNarrative`：`WN-001`（T2）推进事件 / 交互 / 地标最小目标（见 [分表](Docs/TODO_WorldAndNarrative.md)）；未来方向含探索内容、新任务、叙事者。
- 🟡 `RailAutomation`（新系统）— 轨道自动化：河姆渡（无 AI 轨道机械体）、两层指令网格、轨道/站点/道岔/充电节点/收料仓，以及与「自动化改装」的对接。功能已实现；道岔/收料仓/机体编号/基站窗口与地图内选中可视化已完成，玩家可见 gizmo 已用原版 `TexCommand` 图标兜底，检视面板已补站点基础状态与方向轨道朝向；专用图标与正式贴图仍待补（当前为占位贴图）。待实机验证与数值调优；当前状态与设计见 [RailAutomation.md](Docs/RailAutomation.md)。

全量代码审查已结项（62 项已解决、1 项废弃，待处理/待验证 0 条），记录见 [CodeReview 归档分表](Docs/archive/TODO_CodeReview.md)。
