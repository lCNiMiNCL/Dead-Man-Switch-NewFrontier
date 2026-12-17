# TODO - Production

## 内容有：

生产设施和资源建筑这条线：手工冲压机、连续式烧结炉、自动钻井矿机、自动燃料钻井、综合烹调系统等。

> ⬜待办 🔵进行中 🟡待验证 ✅已完成 ⚪已废弃 ｜ 优先级 T0~T3（详见 [总表](../TODO.md)）
>
> 另：RailAutomation（河姆渡）的关联待办已拆到 [TODO_RailAutomation.md](./TODO_RailAutomation.md)。

## 待验证

- 🟡 `PR-001`（T1）— 生产建筑数值考量与修改，待玩家实测
  - 验收标准：把关键生产建筑的产量、功耗、耗材检查一遍；在近期（26年4月）给出一个测试版小规模测试，听取玩家们的意见，汇总一个平衡改动表。
  - 关联文件：`1.7/Defs/Things_buildings/DMSNF_Production.xml`，`1.7/Defs/Things_buildings/DMSNF_Production_NonAuto.xml`
  - 备注：当前重点就是“数值考量 + 数值修改”。

## 待办

（暂无）

## 已废弃

- ⚪ `PR-002`（T2）— 可折叠太阳能帆板
  - 废弃原因：整条功能已随 2026-11 清理批次（`NF-6`，2026-11-20）删除——`CompFoldableSolarArray` / `CompProperties_FoldableSolarArray` 与 `DMSNF_Electricity.xml` 中的注释块全部清除；8 张四向贴图当时暂留，后已在 2026-12 无引用贴图清理中删除。
  - 原关联文件：`1.7/Defs/Things_buildings/DMSNF_Electricity.xml`（原注释块），`Source/DMSNF/FoldableSolarArray/`（已删除）

## 已完成

- ✅ `PR-003`（T2）— CompPowerBuffer 改造联动
  - 验收标准：带 `CompPowerBuffer` 的生产设施（如 `DMSNF_Fueldrillingwell`、`DMSNF_DeepDrill_Auto`）在安装/卸载改造后，电网上的充能瓦数与维持瓦数能反映 `RetrofitDef` 的耗电偏移与乘数（与 `CompRetrofittable` 缓存一致）；改造 UI/检视中耗电描述与实际一致；无与缓冲锁定、耀斑、断网逻辑的回归。
  - 关联文件：`Source/DMSNF/AutoFacilities/CompPowerBuffer.cs`，`Source/DMSNF/Retrofit/Core/CompRetrofittable.cs`，`1.7/Defs/Things_buildings/DMSNF_Production.xml`（`DMSNF_Fueldrillingwell`、`DMSNF_DeepDrill_Auto`）；若需与 Fortified 工作台统一公式，可参考 `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs` 中 `Patch_Fortified_WorkTableAutonomous_RetrofitPower`。
  - 备注：已完成两档功率联动（基础档瓦数 + 基础×乘数 + 固定偏移，并 clamp），并保持 `"retrofitted"` 信号触发重算。缓冲参数已 Def 化（上限、充放速率），新增可选宽松解锁参数 `unlockGraceUpdates`，并完成通用命名重构（旧类名保留兼容别名）。

## 关联审查问题

详见 [CodeReview 分表](./archive/TODO_CodeReview.md)，属于 Production/AutoFacilities 模块的条目：

- ✅ `CR-M8`（P1）— CompPowerBuffer.CompTick 每 tick TryGetComp 未缓存（2026-08-02 字段缓存）
- ✅ `CR-M9`（P1）— Building_AutoFacilityBuffered.DrawAt 每帧 GetComp（2026-08-02 SpawnSetup 缓存）
- ⚪ `CR-S5`（P1）— CompFoldableSolarArray.cs 散落根目录（关联 PR-002；代码已随 `NF-6` 删除，条目仅存档案）
