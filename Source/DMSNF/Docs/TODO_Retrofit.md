# TODO - Retrofit

## 内容有：

改装系统整条线：改装定义、组件制造、安装/卸载流程、兼容补丁。

> ⬜待办 🔵进行中 🟡待验证 ✅已完成 ⚪已废弃 ｜ 优先级 T0~T3（详见 [总表](../TODO.md)）

## 待验证

- 🟡 `RT-001`（T1）— 改装数值待游玩验证
  - 验收标准：改装相关数值经过玩家游玩测试验证，确认体验与平衡都达标后定稿。
  - 关联文件：`1.7/Defs/RetrofitDefs/DMSNF_RetrofitDefs.xml`，`1.7/Defs/Things_item/DMSNF_Recipe.xml`
  - 备注：和 Production 一样，最终以实机游玩反馈为准，不只看表格。
- 🟡 `RT-002`（T1）— 第三方兼容扩展待游玩验证
  - 验收标准：覆盖 VE 系列、小面包的古代设施系列、失能机关其它第三方拓展；至少达到基础功能可用、安装/卸载正常、功耗与效率变化正常、无报错。
  - 关联文件：`1.7/Defs/RetrofitDefs/`，`Source/DMSNF/Retrofit/`
  - 当前已兼容的模组：`Aoba.Fortress.Industrial`、`Aoba.Fortress.Industrial.Citadel`、`BreadMo.Cinders`、`VanillaExpanded.VFEProduction`、`VanillaExpanded.VFEPower`

## 进行中

- 🔵 `RT-007`（T2）— Patch 模板一致性巡检
  - 验收标准：建立并执行“Patch 模板一致性巡检”流程；重点检查 `comps` / `modExtensions` 的条件创建是否会在 0 命中时硬失败。
  - 关联文件：`1.7/Mods/Combat Extended/Patches/DMSNF_Patches_RetrofitableWorkbenches.CE.xml`，`1.7/Mods/Combat Extended/Patches/DMSNF_Patches_RetrofitableWorkbenches.CE_AmmoBench.xml`，`Source/DMSNF/Docs/Implementation_Guide.md`

## 已完成

- ✅ `RT-003`（T1）— 维护改装兼容白名单文档
  - 验收标准：建立并维护一份“兼容白名单文档”，清楚记录已确认兼容的模组、版本、验证日期、验证范围和已知限制。
  - 关联文件：`Source/DMSNF/Docs/`
  - 备注：每完成一个兼容项就同步更新白名单，避免“代码兼容了但没人知道”。
- ✅ `RT-004`（T2）— 拆除时返还已安装改造的零件
  - 验收标准：仅 `**DestroyMode.Deconstruct`（解构）** 时，对 `**RetrofitState.Installed`** 的每条改造按 `requiredPart` / `requiredCount` 在交互格附近落地；与小人 `**RemoveRetrofit` 卸载返还**不重复；折叠（`Vanish` 仅 DeSpawn）不掉件。God Mode 直接卸下仍无实物（既有行为）。
  - 关联文件：`Source/DMSNF/Retrofit/Core/CompRetrofittable.cs`（`PostDeSpawn`、`DropInstalledRetrofitPartsOnDeconstruct`），`Source/DMSNF/Docs/Implementation_Guide.md` §1.4
- ✅ `RT-005`（T1）— requiredCount 三路径一致
  - 验收标准：`requiredCount` 在安装派工、安装消耗、卸载返还、拆除返还链路一致；安装/卸载/拆除三条路径均按 `requiredCount` 生效；无效配置（`<=0`）统一按 1 兜底；安装数量不足时任务安全失败。
  - 关联文件：`Source/DMSNF/Retrofit/Work/WorkGiver_RetrofitBuilding.cs`，`Source/DMSNF/Retrofit/Work/JobDriver_RetrofitBuilding.cs`，`Source/DMSNF/Retrofit/Work/JobDriver_RetrofitUninstallBuilding.cs`
- ✅ `RT-006`（T1）— 兼容补丁白名单化
  - 验收标准：第三方兼容与核心建筑统一改为显式 `retrofits` 白名单；CE 补丁统一采用防重模板（comp 防重 + profile 防重 + 按需创建 `modExtensions`）。
  - 后续验收补充：每次修改 CE 相关 Retrofit Patch 后，需检查日志中不出现 `PatchOperationAdd(... and not(modExtensions)) failed`。
  - 关联文件：`1.7/Patches/DMSNF_Patches_RetrofitableWorkbenches.*.xml`，`1.7/Mods/*/Patches/DMSNF_Patches_RetrofitableWorkbenches.*.xml`，`1.7/Defs/Things_buildings/DMSNF_Production.xml`，`1.7/Defs/Things_buildings/DMSNF_Electricity.xml`
- ✅ `RT-008`（T1）— 修复 FuelSpawner 初始化/读档缓存停留初始值
  - 验收标准：`CompRetrofittable.PostSpawnSetup` 在 `RecacheStats()` 之后补发 `BroadcastCompSignal("retrofitted")`；燃料钻井/自动矿井在初始化与读档后均能按当前改造立即刷新缓存，相关场景实测通过。
  - 关联文件：`Source/DMSNF/Retrofit/Core/CompRetrofittable.cs`，`Source/DMSNF/AutoFacilities/CompFuelAndPowerSpawner.cs`，`Source/DMSNF/AutoFacilities/Comp_AutoMiner.cs`，`Source/DMSNF/Docs/Implementation_Guide.md`，`Source/DMSNF/Docs/AutoFacilities_Introduction.md`

## 关联审查问题

详见 [CodeReview 分表](./archive/TODO_CodeReview.md)，属于 Retrofit 模块的条目：

- ✅ `CR-X2`（P1）— TickCallBase.Prefix 与 Fortified 脆弱耦合
- ✅ `CR-P5`（P1）— Patch_CompRefuelable_FuelEfficiency 全局拦截 ConsumeFuel（2026-08-02 惰性 HashSet\<ThingDef\> 短路）
- ✅ `CR-L15`（P0）— CompRetrofittable.PostDeSpawn 对 map null 检查不一致
- ✅ `CR-L16`（P0）— OpenRetrofitMenu 闭包捕获 state 快照
- ✅ `CR-S7`（P1）— ModExtension_FuelEfficiency.cs 混放 DefModExtension 与 Harmony Patch

## 经验教训

### `LL-1` — PatchOperation 空匹配语义与 modExtensions 守卫误用

- **来源**：`CR-L14`（见 [TODO_CodeReview.md](./archive/TODO_CodeReview.md)），Retrofit 模块 XML 兼容补丁
- **关联**：`RT-006`（兼容补丁白名单化）
- **核心知识点**（对照原版源码核验；历史核验为 RimWorld 1.6，当前仓库为 1.7）：
  1. **`PatchOperationAdd.ApplyWorker` 空匹配返回 `false`，非静默跳过**（`Assembly-CSharp/Verse/PatchOperationAdd.cs:11-41`）：遍历 `xml.SelectNodes(this.xpath)`，无命中时 `flag` 保持 `false`，最终 `return flag`。
  2. **`PatchOperation.Complete` 在从未成功时报红字日志**（`Assembly-CSharp/Verse/PatchOperation.cs:50-61`）：`neverSucceeded==true` 时执行 `Log.Error("[modIdentifier] Patch operation {this} failed")`。`Apply`（同文件:12-40）仅当 `flag==true` 时把 `neverSucceeded` 置 `false`；`success` 字段默认 `Normal`，不翻转 `flag`。
  3. **`PatchOperationSequence.ApplyWorker` 任一步失败立即中断**（`Assembly-CSharp/Verse/PatchOperationSequence.cs:8-51`）：`foreach` 中任一 `patchOperation.Apply(xml)` 返回 `false` 立即 `return false`，**后续 operation 不再执行**。
  4. **`PatchOperationConditional` 是「按需创建节点」的正确工具**：`match`/`nomatch` 分支在条件不匹配时安全跳过，不会触发 `PatchOperationAdd` 的空匹配报错。
- **踩坑场景**：`FT_ArcFurnace` / `FT_HeavyChem`（Citadel 模组）原生**自带 `modExtensions` 节点**。照抄 `FT_CitadelGenerator` 的 `and not(modExtensions)` 守卫 `PatchOperationAdd`（用于创建空 `modExtensions`），因目标建筑已有该节点 → 谓词空匹配 → `ApplyWorker` 返回 `false` → Sequence 立即中断 → 后续 profile 注入步骤不执行 → 日志报 `PatchOperationAdd(...) failed`。**反向破坏了原本可用的功能**（旧 xpath 直接指向 `/modExtensions` 恰好命中，能正常注入 profile）。
- **正确模式**（已落地于 `1.7/Mods/Fortification Industrial - Citadel/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressCitadel.xml`、`1.7/Mods/Cinders of the Embergarden/Patches/DMSNF_Patches_RetrofitableWorkbenches.Cinder.xml`）：

```xml
<Operation Class="PatchOperationSequence">
  <operations>
    <!-- 1) comp 注入：带 li 防重守卫，与 modExtensions 无关 -->
    <li Class="PatchOperationAdd">
      <xpath>Defs/ThingDef[defName="FT_ArcFurnace" and comps
              and not(comps/li[@Class="DMS.NF.Retrofit.CompProperties_Retrofittable"])]/comps</xpath>
      <value><!-- CompProperties_Retrofittable --></value>
    </li>
    <!-- 2) 用 Conditional 确保 modExtensions 节点存在（已存在则跳过，安全） -->
    <li Class="PatchOperationConditional">
      <xpath>Defs/ThingDef[defName="FT_ArcFurnace" and not(modExtensions)]</xpath>
      <match Class="PatchOperationAdd">
        <xpath>Defs/ThingDef[defName="FT_ArcFurnace"]</xpath>
        <value><modExtensions /></value>
      </match>
    </li>
    <!-- 3) profile 注入：带「modExtensions 存在性 + li 防重」双守卫 -->
    <li Class="PatchOperationAdd">
      <xpath>Defs/ThingDef[defName="FT_ArcFurnace" and modExtensions
              and not(modExtensions/li[@Class="DMS.NF.Retrofit.RetrofitWorkbenchProfile, DMSNF"])]/modExtensions</xpath>
      <value><!-- RetrofitWorkbenchProfile --></value>
    </li>
  </operations>
</Operation>
```

- **适用范围**：所有 DMSNF 兼容补丁中需要向 `modExtensions` / `comps` 等 0..N 节点写入的 Sequence。
- **编写补丁检查清单**：
  1. 目标节点是否可能由其他模组预置？若是，禁止用 `and not(节点本身)` 作为创建该节点的守卫 Add。
  2. 创建可选节点一律用 `PatchOperationConditional`，不用 `PatchOperationAdd + and not(节点)`。
  3. 写入 li 一律带 `and not(li[@Class="..."])` 防重守卫，避免重复加载时报错。
  4. 多步操作包入 `PatchOperationSequence` 时，前置步骤失败会中断后续 —— 任意一步的空匹配都要视为致命错误，不能假设「不匹配就跳过」。
