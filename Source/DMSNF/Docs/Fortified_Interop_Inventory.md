# DMSNF × Fortified 互操作清单（升级检查项）

> **适用基线**：RimWorld 1.7 正式版（`tools/rimworld-baseline.json`）与外部前置 **Fortified Features Framework 1.7**（`AOBA.Framework`，`Fortified.dll` ProductVersion `1.0.0+5a9b2b048c110c1fd56467207a9f97a68442f0cb`，SHA256 `369cfa5441bad412b60b026a2256fbb98e833ffb46b83a72ae5dcb113c168cc9`）。
>
> **用途**：Fortified 升级时，按本清单逐项核对。C# 中直接引用的类型/成员改名或改签名会先导致编译失败；反射/Harmony 目标则由运行时自检报告。**新增或删除任何 Fortified 直接引用、反射目标时，必须同步更新本清单与 `Source/DMSNF/Interop/FortifiedInteropCheck.cs`。**

## 1. 运行时反射目标自检

`FortifiedInteropCheck.TryValidate` 在每次启动（`FortifiedInteropStartupCheck`，`[StaticConstructorOnStartup]`）检查下列 12 个目标是否存在，并把缺失项写入 `Player.log`。调试动作 `DMSNF: 轨道反射自检` 还会检查 TickInterval 委托绑定与 `WorkGiver_DoBill.TryFindBestBillIngredientsInSet`。

| 编号 | 反射目标 | 类型 | 使用位置 | 用途 |
|---|---|---|---|---|
| F-01 | `Fortified.WorkGiver_DoAutonomousBill.JobOnThing` | 方法 | `Retrofit/Harmony/HarmonyPatches_Retrofit.cs`（`AccessTools.Method` + Harmony Prefix/Postfix） | 自动化改装工作台的「做清单」拦截与完成技能检查 |
| F-02 | `Fortified.WorkGiver_DoAutonomousBill.HasJobOnThing` | 方法 | 同上 | 同上（`HasJob` 分支） |
| F-03 | `Fortified.Building_WorkTableAutonomous.Tick` | 方法 | `HarmonyPatches_Retrofit.cs`（`PatchFortified_WorkTableAutonomous_RetrofitPower` / `PatchFortified_WorkTableAutonomous_TickInterval`） | 工作台耗电后处理与工作量推进兼容 |
| F-04 | `Fortified.Building_WorkTableAutonomous.TickRare` | 方法 | `HarmonyPatches_Retrofit.cs`（`RetrofitPower`） | 耗电后处理 |
| F-05 | `Fortified.Building_WorkTableAutonomous.Cancel` | 方法 | `HarmonyPatches_Retrofit.cs`（`RetrofitPower`） | 取消工作时恢复空闲耗电 |
| F-06 | `Fortified.Building_WorkTableAutonomous.TickInterval` | 方法 | `HarmonyPatches_Retrofit.cs`（`AccessTools.MethodDelegate` 绑定；`FortifiedBenchUtility` 通过委托调用） | 手动推进工作台工作量/燃料（1.7 待修复项 A1 的既有路径） |
| F-07 | `Fortified.Building_WorkTableAutonomous.PlayEffecter` | 方法 | `Retrofit/Core/FortifiedBenchUtility.cs`（`AccessTools.Method` + 委托缓存） | 河姆渡操作半自动台时播放工作特效 |
| V-01 | `RimWorld.RoyalTitlePermitWorker_Targeted.caller` | 字段（原版基类） | `ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs`（`AccessTools.Field`） | 为 Fortified 空中支援许可设置选点调用者 |
| V-02 | `RimWorld.RoyalTitlePermitWorker_Targeted.map` | 字段（原版基类） | 同上 | 设置目标地图 |
| V-03 | `RimWorld.RoyalTitlePermitWorker_Targeted.free` | 字段（原版基类） | 同上 | 设置免费/付费状态 |
| V-04 | `RimWorld.RoyalTitlePermitWorker_Targeted.targetingParameters` | 字段（原版基类） | 同上 | 写入自定义选点参数 |
| V-05 | `RimWorld.RoyalTitlePermitWorker.AidDisabled_NewTemp` | 方法（原版基类） | 同上 | 许可可用性检查（Aid 禁用原因） |

> V-01～V-05 不是 Fortified 程序集内的类型，而是 Fortified 空中支援许可（`RoyalTitlePermitWorker_CallAirSupport`）所依赖的原版基类成员；它们与 Fortified 选点流程强耦合，因此一并列入升级检查。

**相邻检查（非 Fortified，不计入 12 项）**：`FortifiedBenchUtility.ValidateReflection` 继续调用 `StagedBillIngredientMatcher.TryValidateForDiagnostics` 检查 `RimWorld.WorkGiver_DoBill.TryFindBestBillIngredientsInSet`；该反射用于河姆渡配料匹配，不属于 Fortified 程序集。

## 2. C# 直接引用的 Fortified 类型与成员

| 类型 | 直接使用的成员 | 主要使用位置 |
|---|---|---|
| `Fortified.Building_WorkTableAutonomous` | 字段 `activeBill`、`prepared`、`totalWorkAmount`、`curWorkAmount`、`Power`；方法 `StartBill(Bill_Production, Thing, Pawn)`、`Notify_HauledTo(Pawn, Thing, Int32)`、`Finish(Pawn)` | `RailAutomation/JobDriver_OperateAutonomousBench.cs`、`RailAutomation/Comp_RailWorker.cs`、`RailAutomation/Dialog_RailDiagnostics.cs`、`RailAutomation/FortifiedBenchOperator.cs`、`Retrofit/Harmony/HarmonyPatches_Retrofit.cs`、`Retrofit/Core/FortifiedBenchUtility.cs`、调试命令 |
| `Fortified.Building_WorkTableAutonomous` 的 `Power` 字段链 | `Power.PowerOutput`、`Power.Props.PowerConsumption`、`Power.Props.idlePowerDraw` | `Retrofit/Harmony/HarmonyPatches_Retrofit.cs`；后三项属于原版 `CompPowerTrader` 成员，通过 Fortified 的 `Power` 字段访问 |
| `Fortified.WorkGiver_DoAutonomousBill` | 类型判断；反射方法见 F-01/F-02 | `Retrofit/Harmony/HarmonyPatches_Retrofit.cs` |
| `Fortified.AirSupportDef` | 字段 `comps` | `ColonialOffice/Support/ColonialOfficeFireSupportEffectUtility.cs`、`ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs` |
| `Fortified.AirSupportComp` | 作为 `AirSupportDef.comps` 的元素类型/列表类型 | 同上 |
| `Fortified.AirSupportComp_Bombard` | 字段 `ProjectileDef`、`spreadRadius`、`delayRange`、`delayRangeSound`、`burstCount`、`burstInterval`、`soundDef` | 同上（克隆派发配置、读取效果参数） |
| `Fortified.AirSupportExtension` | 字段 `airSupportDef` | `ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs` |
| `Fortified.RoyalTitlePermitWorker_CallAirSupport` | 类型转换；方法 `OrderForceTarget(LocalTargetInfo)`；继承成员 `CasterPawn`、`def` | `ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs` |

> 以上为编译期引用：成员被重命名/改签名时，`dotnet build` 会直接失败。反射目标（第 1 节）不会在编译期暴露，必须依赖启动自检与升级后的 smoke。

## 3. XML / Def 中的 Fortified 引用

| Fortified 类型或 Def 类型 | 使用方式 | 位置 |
|---|---|---|
| `Fortified.Building_WorkTableAutonomous` | `thingClass` 替换/自动工作台补丁 | `1.7/Patches/DMSNF_Patches_RetrofitableWorkbenches.AutomatableVanilla.xml`；`1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressIndustrial.xml`；`1.7/Mods/VanillaFurnitureExpanded-Production/Patches/DMSNF_Patches_RetrofitableWorkbenches.VFEProduction.xml` |
| `Fortified.ModExtension_AutoWorkTable` | `modExtensions` 自动任务队列 | `1.7/Defs/Things_buildings/DMSNF_Production.xml`、`DMSNF_Production_NonAuto.xml` 及上述补丁 XML |
| `Fortified.ModExtension_RecipeInheritance` | 配方继承扩展 | `1.7/Defs/Things_buildings/DMSNF_Production.xml`、`DMSNF_Production_NonAuto.xml` |
| `Fortified.ModExt_EnvironmentalBill` | 配方洁净环境门禁 | `1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml` |
| `Fortified.WorkGiver_DoAutonomousBill` | `giverClass` | `1.7/Defs/WorkGiverDefs/DMSNF_WorkGivers.xml` |
| `Fortified.Structures.ScenPart_AddStartingStructure` | 剧本起始结构 | `1.7/Defs/Scenario/DMSNF_Scenarios.xml` |
| `Fortified.Structures.StructureLayoutDef` | 结构布局 Def | `1.7/Defs/Structure/DMSNF_SentryPost_Start.xml` |

> XML 引用在 Def 加载阶段解析；Fortified 改名/移除时会在 `Player.log` 出现类解析失败或交叉引用错误。`validate_config.py` 的 `validate_external_class_references` 仅白名单校验 `Fortified.*` 的部分类，不能替代实机加载检查。

## 4. Fortified 升级检查步骤

1. 更新 `tools/rimworld-baseline.json` 的 Fortified ProductVersion/SHA256（同时按需更新游戏/Harmony 基线）。
2. 运行 `tools/sync-libs.ps1` 同步引用；`dotnet build Source/DMSNF/DMSNF.csproj -c Release` 检查第 2 节编译期成员。
3. 启动游戏，确认 `Player.log` 出现 `[DMSNF] Fortified 互操作反射自检通过（12 个目标）`；若出现失败行，按第 1 节补齐/调整代码。
4. 按第 1、2 节逐一回归：自动化工作台（F-01～F-07、第 2 节 `Building_WorkTableAutonomous` 成员）、空中支援/许可（V-01～V-05 与第 2 节 AirSupport 类型）、XML 自动工作台/配方环境/结构 Def（第 3 节）。
5. 特别回归 A1（1.7 `Thing.DoTick()` 独立调用 `TickInterval` 的重复推进问题）：Fortified 的 `Tick`/`TickInterval` 语义改变会直接影响该修复与工作台产出/耗电。
