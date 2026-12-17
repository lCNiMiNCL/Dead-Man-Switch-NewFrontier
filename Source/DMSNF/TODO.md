# DMSNF 开发 TODO 总表

这份是总入口。具体任务写在各模块分表里，这里只放规则、里程碑和当前重点。

## 状态标记

> ⬜ 待办 ｜ 🔵 进行中 ｜ 🟡 待验证 ｜ ✅ 已完成 ｜ ⚪ 已废弃

## 优先级

> **功能型任务**（新增功能 / 数值 / 资源）用 T：
> T0 卡主线/卡发布 ｜ T1 当前阶段高优 ｜ T2 中优排期 ｜ T3 可延后
>
> **代码审查修复**（见 [CodeReview 分表](Docs/TODO_CodeReview.md)）用 P：
> P0 影响正确性，优先处理 ｜ P1 架构改进 ｜ P2 清理简化 ｜ P3 命名与文档

## 维护约定

> 每完成一项任务，同步更新本文件的状态和对应的设计文档。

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
- [CodeReview](Docs/TODO_CodeReview.md)

## 外部前置接入（占位）

以下两个仓库将作为 DMSNF 的前置依赖，当前仅记录，暂不接入。

- ⬜ **PioneerFramework**
  - 仓库：<https://github.com/lCNiMiNCL/PioneerFramework>
  - 状态：待接入
  - 角色：为 SpaceProject 提供 UI 窗口、轨道数据、蓝图生成、客制化、地图等框架层；DMSNF 负责填充内容
  - 关联任务：`SL-001`/`SL-009`/`SL-003`/`SL-006`（见 [SpaceProject 分表](Docs/TODO_SpaceProject.md)）
- ⬜ **Rimpipe**
  - 仓库：<https://github.com/lCNiMiNCL/Rimpipe>
  - 状态：待接入，性质待定（私有仓库，待提供说明）
  - 备注：接入时机与角色待确认后补充

## 现在在做什么

- 🟡 `Production`：`PR-001`（T1）— 生产建筑数值考量与修改，待玩家实测。
- `SpaceProject`：⬜ `SL-001`/`SL-009`/`SL-003`/`SL-006`（T0\~T2）— 框架层依赖 PioneerFramework 接入；⬜ `SL-002`（T0）— 载荷 Recipes 与 ⬜ `SP-001`（T2）— 目录改名为 DMSNF 独立任务。详见 [分表](Docs/TODO_SpaceProject.md)。
- 🟡 `Biotech`：`BC-001`（T1）— 生化链消耗/产出数值调整，待玩家实测。
- 🟡 `Retrofit`：`RT-001`、`RT-002`（T1）— 改装数值与第三方兼容扩展待游玩验证；🔵 `RT-007`（T2）— Patch 模板一致性巡检。
- ✅ `ColonialOffice`：`CO-005`（T1）— 业务线已完成并实机验证；`CO-010`\~`CO-018`（T1\~T3）— 2026-09-16 审计问题已修复，并于 2026-10-18 通过 `xyzf2023` 分支实机验证；后续仅保留数值调优与新增引导项。详见 [分表](Docs/TODO_ColonialOffice.md)。
- 🔵 `WorldAndNarrative`：`WN-001`（T2）— 推进事件 / 交互 / 地标最小目标（见 [分表](Docs/TODO_WorldAndNarrative.md)）；未来方向含探索内容、新任务、叙事者。
- 🟡 `RailAutomation`（新系统）— 轨道自动化：河姆渡（无 AI 轨道机械体）、两层指令网格、轨道/站点/道岔/充电节点/收料仓，以及与「自动化改装」的对接。功能完整；**界面已改造道岔配置与收料仓过滤两扇窗口**（改用 `ColonialOfficeUIUtility` 规范色板；判据输出号 0/1/2 不再上界面），**机体编号窗口、gizmo 图标、地图内选中可视化、检视面板四项仍未做**。待玩家实测与数值调优；**贴图仍是占位**。**设计与实现说明见** **[RailAutomation\_Introduction](Docs/RailAutomation_Introduction.md)**（该系统的所有决策、坑与未做项都记在那里，界面部分的规矩在 §11）。

## 最近完成

- ✅ `SpaceProject`：`NF-1`\~`NF-8`（T0）— 纯净边疆清理：删除毕兹化武、带宽许可、重建/回收链、改进深钻井、可折叠太阳帆、三条搁置材料线、Hediffs 与重型火箭/火箭建造入口；详见 `TODO_CodeReview.md`。
- ✅ `ColonialOffice`：`CO-010`\~`CO-018`（T1~T3）— 合约征购、委托板、资格、物资、支援及界面修复于 2026-10-18 通过 `xyzf2023` 分支实机验证。
- ✅ `ColonialOffice`：`CO-007`（T2）— 火力支援 UI/后端/CE 兼容已完成，含多弹种、独立冷却、取消视线距离限制、code-review 加固。
- ✅ `ColonialOffice`：`CO-009`（T3）— 工人队配额消耗调整为 1024 配额点数。
- ✅ `ColonialOffice`：`CO-003`（原 `WN-006`，T2）— CPCB 五档评定专页（`Page_QualificationNotice.cs`）。
- ✅ `ColonialOffice`：`CO-004`（原 `WN-007`，T2）— 征购/兑换闭环（`Page_ProcurementContract.cs` + `GameComponent_DMSNFColonialOfficeProcurement.cs`）。
- ✅ `SpaceProject`：`SL-007`（T0）— 大型火箭发射特效（导流槽柱状烟）已完成。
- ✅ `SpaceProject`：`SL-008`（T0）— 四型号火箭（SS/CZ/NG/ZQ）主体/返回舱/推进器贴图已到位。
- ✅ `Retrofit`：`RT-005`（T1）— `requiredCount` 在安装/卸载/拆除三条路径一致。
- ✅ `Retrofit`：`RT-006`（T1）— 兼容补丁白名单化（显式 `retrofits` 白名单 + CE 防重模板）。
- ✅ `WorldAndNarrative`：`CO-001`（原 `WN-003`，T2）— 殖民办公室：`DMS_Army` 通讯入口、多页 UI 壳层、VEF 反射雇佣/合同、通讯台重复项过滤、Keyed 中英文；业务逻辑已落地。
- ✅ `Retrofit`：`RT-004`（T2）— 拆除（`DestroyMode.Deconstruct`）时返还已安装改造的零件。
- ✅ `Retrofit`：`RT-003`（T1）— 维护改装兼容白名单类文档。
- ✅ `Retrofit`：`RT-008`（T1）— 修复 FuelSpawner 在初始化/读档后可能停留初始缓存的问题。

## CodeReview 整改进度

上一轮全量代码审查发现 3 Critical / 42 Major / 18 Minor 共 63 条问题，全部记录在 [CodeReview 分表](Docs/TODO_CodeReview.md)。2026-08-02 起分 6 批次推进，**当前 ⬜ 待处理 0 条、🟡 待验证 0 条**：

- ✅ 已解决 62 条（含 P0 全部 18 条 + 性能/兼容/结构/清理/拼写批次 + `CR-C2`/`CR-T1` 实测关闭）
- ⚪ 已废弃 1 条（`CR-M18` 孤儿 HediffComp，全库零装配）
- 🟡 待验证 0 条、⬜ 待处理 0 条

