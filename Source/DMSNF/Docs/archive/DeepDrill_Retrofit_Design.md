## DeepDrill Retrofit 设计草案（暂缓实现）

> **历史归档 / 已暂缓设计草案**：非当前实现依据。归档日期：2026-12-17。
> 当前实现 / 主文档见 [`../Implementation_Guide.md`](../Implementation_Guide.md)（Retrofit）与 [`../AutoFacilities_Introduction.md`](../AutoFacilities_Introduction.md)（自动深钻）。

本节记录为原版 DeepDrill 设计「钨钢钻头」改造（Retrofit）的尝试过程、实现思路与遇到的困难，方便将来在具备更完善源码/IL 信息后重新启用。

> **2026-11-20 变更（2026-11 清理批次 `NF-5`）**：本文正文仍有三处把 `CompImprovedDeepDrill` 当作现成参考实现，
> 但改良深钻井（`DMSNF_Improved_Deep_Drill`）与 `CompImprovedDeepDrill` 已随 2026-11 清理批次整体删除
> （见 [`TODO_CodeReview.md`](TODO_CodeReview.md) 的 `NF-5`）。因此这份草案目前**没有任何可参考的实现**，
> 文中「对齐 9 格半径扫描」的做法需重新设计，或直接改用原版 `CompDeepDrill` / 自动深钻 `CompAutoMiner` 的实现作参照。

---

### 1. 设计目标

- **适用对象**：原版 `DeepDrill` 以及将来可能带有 `Drilling` 能力标签的深钻类建筑。
- **改造内容（钨钢钻头）**：
  - **提高深钻效率**：减少完成一份深钻所需的工作量（等价于提升 `DeepDrillingSpeed` 的实际效果）。
  - **扩大可采范围**：将原版仅在邻近 21 格搜索资源的范围扩大（理想值对齐已删除的 `CompImprovedDeepDrill` 的 9 格半径；该实现已随 `NF-5` 删除，仅作历史参考）。
  - （可选）**增加耗电**：安装后额外增加一定基础耗电（例如 +50W）。

在 XML 侧的初版实现中：

- 在 `DMSNF_RetrofitPart_Items.xml` 中新增了 `DMSNF_RetrofitPart_TungstenDrill`（钨钢深钻套件）。
- 在 `DMSNF_RetrofitDefs.xml` 中新增了 `DMSNF_Retro_Drill_TungstenBit`（钨钢钻头）：
  - `requiredPart = DMSNF_RetrofitPart_TungstenDrill`
  - `workSpeedFactor ≈ 0.25`
  - `powerConsumptionOffset = 50`
  - `requiredTagGroups = { Drilling }`
- 在 `1.7/Patches/` 下 Retrofit 工作台补丁（如 `DMSNF_Patches_RetrofitableWorkbenches.Vanilla.xml`）中为原版 `DeepDrill` 添加：
  - `CompProperties_Retrofittable`
  - `RetrofitWorkbenchProfile.Drilling`

Harmony 侧计划通过 Patch 原版 `CompDeepDrill`：

1. 在 `DrillWorkDone(Pawn driller, int delta)` 上做效率增益；
2. 在 `GetNextResource(...)` 上提升搜索半径；
3. 在电力逻辑（`CompPowerTrader` 或 DeepDrill 专用方法）上应用 `powerConsumptionOffset`。

---

### 2. 效率提升的实现思路与难点

#### 2.1 预期实现

原版深钻效率控制大致如下（伪代码）：

```csharp
void DrillWorkDone(Pawn driller, int delta)
{
    float num = driller.GetStatValue(StatDefOf.DeepDrillingSpeed) * (float)delta;
    portionProgress += num;
    portionYieldPct += num * driller.GetStatValue(StatDefOf.MiningYield) / WorkPerPortion;
    ...
}
```

预期的 Retrofit 实现是：

- 为 `CompDeepDrill.DrillWorkDone` 打 Harmony Transpiler，将传入的 `delta` 改为：
  - 若当前建筑安装了 `DMSNF_Retro_Drill_TungstenBit`，则 `delta' = delta * (1 + workSpeedFactor)`；
  - 否则保持 `delta' = delta`。

这在 IL 层面等价于将 `ldarg.2`（即 `delta`）替换为：

```csharp
ldarg.0          // this: CompDeepDrill
ldarg.2          // 原始 delta
call GetEffectiveDrillDelta(this, delta)
```

其中 `GetEffectiveDrillDelta` 逻辑为：

```csharp
int GetEffectiveDrillDelta(CompDeepDrill comp, int delta)
{
    if (delta <= 0) return delta;
    var parent = comp.parent as ThingWithComps;
    var retrofit = parent?.GetComp<CompRetrofittable>();
    if (retrofit == null || !retrofit.HasRetrofit(TungstenBitDef)) return delta;
    float factor = 1f + TungstenBitDef.workSpeedFactor; // 例如 1.25
    return (int)(delta * factor);
}
```

#### 2.2 当前困难

- **CompDeepDrill 源码不可见**：当前环境中无法直接查看原版 `CompDeepDrill` 的 C# 源码与 IL，Transpiler 只能基于“猜测”去匹配 IL 模式（例如「`ldarg.2` 后紧跟 `conv.r4` 的那次」）。  
- **多处使用 delta 的风险**：如果 `DrillWorkDone` 内部有多个使用 `delta` 的地方，仅凭模式匹配很难 100% 确定我们替换的就是用于“计算 num”的那一处。错误替换会导致其他逻辑被意外放大。

结论：在没有可靠的 IL 视图和源码的前提下，对 `DrillWorkDone` 做 Transpiler 属于高风险操作，难以保证稳定性，因此当前版本已撤回该补丁，仅保留设计文档。

---

### 3. 开采范围扩大的实现思路与难点

#### 3.1 预期实现

原版 DeepDrill 使用固定的 21 格邻域（对应 `specialDisplayRadius=2.6` 和 `GenRadial.RadialPattern` 的前 21 项）扫描深层资源：

```csharp
for (int i = 0; i < 21; i++)
{
    IntVec3 c = parent.Position + GenRadial.RadialPattern[i];
    // 检查 deepResourceGrid
}
```

而已删除的 `CompImprovedDeepDrill`（`NF-5`）曾实现过一版“9 格半径扫描”的逻辑，以下仅作历史参考：

```csharp
foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, 9f, true))
{
    if (!cell.InBounds(parent.Map)) continue;
    var thingDef = parent.Map.deepResourceGrid.ThingDefAt(cell);
    ...
}
```

理想方案是将原版 `CompDeepDrill.GetNextResource` 中的半径/循环替换为：

```csharp
float radius = HasTungstenRetrofit ? 9f : 2.6f;
foreach (var cell in GenRadial.RadialCellsAround(parent.Position, radius, true)) ...
```

#### 3.2 当前困难

- **内部实现可能不是「显式半径」**：从 AutoMiner 的实现可以看到，原作者倾向于使用「固定数量的 `RadialPattern`」而非半径浮点值来驱动循环（例如 `for (int i = 0; i < 21; i++)`）。  
  若 `CompDeepDrill` 同样如此，那么 IL 中根本不会出现常数 `2.6f`，而是直接使用 `21` 之类的整数上限。
- **无法安全定位循环**：在不知道 `CompDeepDrill` 的具体实现前，很难编写一个针对「特定 for 循环」的 Transpiler，而不会影响其它逻辑（例如 Infestation 检测与 Forbid 逻辑）。

因此，当前版本中对 `GetNextResource` 的半径替换 Transpiler 也已撤回，避免出现隐性 Bug。

---

### 4. 电力消耗增加的实现思路与难点

对于 Fortified 自动工作台，电力增减由专门补丁：

- `Patch_Fortified_WorkTableAutonomous_RetrofitPower`

负责在 Tick/Postfix 中按改造状态重新计算 `PowerOutput`。  

原版 DeepDrill 使用的是 `CompPowerTrader`，其耗电逻辑大致为：

- 在 `CompPowerTrader` 初始化或状态变更时，根据 Def 中的 `basePowerConsumption` 等字段设置 `PowerOutput`；
- 没有任何地方会主动去读取 `CompRetrofittable` 中的 `powerConsumptionOffset`。

要为 DeepDrill 实现「改造后 +50W 耗电」有两种方式：

1. 为 `CompPowerTrader` 或 DeepDrill 的某个专用方法（例如 `SetUpPowerVars`/`UpdatePowerOutput`）写 Harmony Patch，在其中按是否安装钨钢钻头改造动态调整 `PowerOutput`。
2. 在 DeepDrill 上增加一个自定义 `Comp`，在 Tick 中根据改造状态直接覆盖 `CompPowerTrader.PowerOutput`。

当前困难在于：

- **缺乏 CompPowerTrader 与 DeepDrill 电力逻辑的源码/IL**，无法可靠找到合适、且仅影响 DeepDrill 的 Hook 点；
- 粗暴地对 `CompPowerTrader` 做全局 Patch 有很大风险，会影响所有用电建筑。

因此，虽然 RetrofitDef 中曾写入 `powerConsumptionOffset=50`，在缺乏安全电力 Hook 的情况下，这部分设计暂不在运行时代码中启用。

---

### 5. 结论与改进方向

当前版本中，所有对原版 DeepDrill 的 Retrofit 实际代码（XML + Harmony）已经**全部移除，仅保留本设计文档**，原因如下：

1. **效率提升（DrillWorkDone Transpiler）**：在无法查看 `CompDeepDrill` 源/IL 的前提下，Transpiler 只能基于猜测修改 IL，难以保证长期兼容和稳定。
2. **范围扩大（GetNextResource Transpiler）**：原实现方式可能并未真正使用半径常数，导致我们的替换逻辑无法精确生效；继续猜测性修改有较大 Bug 风险。
3. **电力调整**：原版 DeepDrill 电力由 `CompPowerTrader` 统一管理，目前缺乏安全的、仅作用于 DeepDrill 的 Patch 入口。

推荐的未来改进方向：

- 在具备可靠的 RimWorld 解包源码与 IL 视图后：
  - 精确定位 `CompDeepDrill` 与 `CompPowerTrader` 中的关键方法（`DrillWorkDone`、资源扫描循环、电力刷新函数）。
  - 只对 DeepDrill 相关的 IL 片段进行最小化修改，并通过充足测试验证。
- 或者，以保留的自动深钻 `CompAutoMiner` / `DMSNF_DeepDrill_Auto` 为参照，将「高效率 + 大范围」作为**独立建筑线**重新设计，而不强行为原版 DeepDrill 加装 Retrofit。

目前，关于 DeepDrill Retrofit 的所有实现细节与设计权衡都记录在此文档中，供后续版本或其他开发者参考。
