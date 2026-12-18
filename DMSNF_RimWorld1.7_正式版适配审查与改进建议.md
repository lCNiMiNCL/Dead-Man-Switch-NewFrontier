# DMSNF（The Dead Man's Switch - New Frontier）RimWorld 1.7 正式版适配性审查与改进建议

> **判断依据**：当前工作区 `D:\ModDev\NewFrontier-dev` 即 DMSNF 仓库（`About/About.xml` 的 `packageId` 为 `DMS.Submod.NewFrontier`，`README.md` 标题为 *The Dead Man's Switch - New Frontier*，当前分支 `feat/space-project-research`，HEAD `9fca0f2`）。
>
> **版本口径**：本文将“RimWorld 1.7 正式版本”理解为**本机已安装的 1.7 稳定发行版**——`D:\Steam\steamapps\common\RimWorld\Version.txt` 为 `1.7.5041 rev1065`，`Assembly-CSharp.dll` 的 FileVersion/ProductVersion 为 `1.7.9846.31964`（`+957eb954...`），运行时为 `.NET 10.0.15-waylithclr.dev`；不把 `legacy/1.6` 分支、1.7 预览版或开发版算入本次口径。仓库当前 `Source/DMSNF/Libs` 中的参考程序集是 `1.7.9833.26819`，与上述本机正式版存在一个小版本差。

## 一、审查范围与依据

### 1.1 仓库定位与版本基线

| 项目 | 检查值 | 证据 |
|---|---|---|
| 仓库 / 分支 | DMSNF，`feat/space-project-research`，HEAD `9fca0f2`（2026-12-16 21:26） | `README.md`、`About/About.xml`、`git log` |
| 模组元数据 | `packageId=DMS.Submod.NewFrontier`；`supportedVersions` 仅 `1.7`；`modVersion=0.4.0` | `About/About.xml:5-10`、`About/About.xml:4` |
| 加载目录 | `LoadFolders.xml` 根节点为 `<v1.7>`，所有条目指向 `1.7/...` | `LoadFolders.xml:1-17` |
| 目标框架 | `net10.0`，`LangVersion 12.0`，`Nullable enable`；Release 启用 `TreatWarningsAsErrors` | `Source/DMSNF/DMSNF.csproj:3-5,20` |
| 引用程序集 | `Assembly-CSharp`、`UnityStubs`、`Waylith`、`Waylith.UnityCompat`、`0Harmony`（3.0.0.0-rc.11）、外部 `Fortified` | `Source/DMSNF/DMSNF.csproj:41-64` |
| 参考 DLL 实际版本 | `Assembly-CSharp` = `1.7.9833.26819`；`UnityStubs` = `1.0.0+49a0a97f`；`Waylith` = `1.0.0+00a28929`；`0Harmony` = `3.0.0.0-rc.11` | `Source/DMSNF/Libs/**` 的 AssemblyName / FileVersion |
| 本机正式版 | `Version.txt` = `1.7.5041 rev1065`；`Assembly-CSharp.dll` = `1.7.9846.31964`；`Waylith` = `1.0.0+f624e02c`；`UnityStubs` = `1.0.0+957eb954` | `D:\Steam\steamapps\common\RimWorld\Version.txt` 及 DLL 版本信息 |
| 本机游戏安装时间 | 2026-12-17 06:02（晚于仓库 HEAD 的 2026-12-16 21:26） | 文件时间戳 |

`RimWorld.runtimeconfig.json` 显示 1.7 使用自研 Waylith 运行时，并开启了 `WaylithClr.LaxAssemblyBinding`、`WaylithClr.LaxMemberSignatures`、`WaylithClr.LaxTypeRefResolution` 等宽松绑定开关；这解释了为什么以 `1.7.9833` 编译的旧 DLL 在 `1.7.9846` 上仍可能加载。但“可以加载”不等于“已经按当前正式版验证”，因此本文把参考集漂移列为需要处理的问题（见 A4）。

### 1.2 已执行的核对与结果

| 核对项 | 方法 | 结果 |
|---|---|---|
| 仓库 Release 构建 | `dotnet build Source\DMSNF\DMSNF.csproj -c Release` | **0 warning / 0 error** |
| 已提交 DLL 一致性 | `tools\check-committed-dll.ps1` | 与当前仓库 Libs 的 Release 构建一致；SHA256 前缀 `236F49B50E8878D8` |
| 用当前正式版引用重建 | 将 `Source` 复制到临时目录，按 `1.7.9846` 的 4 个游戏程序集 + 当前 Harmony/Fortified 重建原 `DMSNF.csproj`（Release） | **0 warning / 0 error**；产物 SHA256 前缀 `55404F18F812D44F`，与已提交 DLL 不同（见 A4） |
| 单元测试 | `dotnet test Source\DMSNF.Tests\DMSNF.Tests.csproj -c Debug` | **145 passed / 0 failed** |
| 配置/XML 校验 | `python tools\validate_config.py` | 全部通过（106 XML、265 defs、1104 Keyed、711 Translate 键、248 DefInjected 标签、403 个类引用等） |
| Def 字段与 C# 类型核对 | 解析 `1.7/Defs/**/*.xml`，将 2636 个字段元素与已加载的 1.7 类型（含 DMSNF/Fortified 自定义类型）比对 | **0 个未知字段** |
| Def 交叉引用核对 | 对 `prerequisites`、`researchPrerequisites`、`recipeUsers`、`thingDefs`、`fixedBillGiverDefs` 等引用与 1.7 Def 集比对 | **0 个未解析引用** |
| ParentName 核对 | 将全部 `ParentName` 与 1.7 原版/DLC、DMS Core、Fortified 及 DMSNF 本地 Def 比对 | 全部存在 |
| 可选联动补丁目标 | 逐个核对位于 `1.7/Mods/**` 的 xpath/li 目标与已安装的 Fortress Industrial、Citadel、Cinders、DMSE、MobileDragoon 1.7 内容 | 已安装部分全部存在（VFE/CE 见待验证） |
| 字符串/反射目标核对 | 对源码中的 `AccessTools`、`HarmonyPatch("...")`、私有字段注入、`GetMethod/GetField` 目标在当前 `1.7.9846` 程序集中逐一反射检查 | 关键目标全部存在；示例：`CompDeepDrill.lastUsedTick`、`GenRecipe.PostProcessProduct`、`QuestNode_Root_PollutionDump.FindAsker/TestRunInt/RunInt`、`CompLaunchable.TryLaunch`、`Pawn_NeedsTracker.ShouldHaveNeed/pawn`、`Skyfaller.GetDrawPositionAndRotation(Vector3&, float&)`、`MainTabWindow_Research.selectedProject`、`Fortified.WorkGiver_DoAutonomousBill.JobOnThing/HasJobOnThing`、`Fortified.Building_WorkTableAutonomous.TickInterval/Tick/TickRare/PlayEffecter` |
| Harmony 参数/字段注入 | 对照 `1.7.9846` 与 Fortified 1.7 的方法参数名和私有字段名 | 未发现参数名或字段不匹配；`___lastCheckCanRunTick/Points`、`___lastCanRunResult` 等存在 |
| 已移除/弃用 API 扫描 | Release 构建（WarningsAsErrors）为 0 warning；扫描 `NVorbis`、`RuntimeAudioClipLoader`、`Mono.*`、`System.Runtime.Remoting`、`UnityEngine.Jobs`、`AssetBundle`、`Shader.Find` 等 | 未发现 1.7 已移除的命名空间/程序集引用；未发现 `[Obsolete]` 直接调用 |
| 资源迁移面 | 统计 `Textures/`、`Shaders/`、`Assets.zip`、`.dds`、`.shader`、`.assetbundle` | 仅 120 个 PNG；无自定义 shader、AssetBundle、DDS |
| 外部硬依赖的 1.7 可用性 | 读取已安装 mod 的 `About.xml` 与 `LoadFolders.xml` | DMS Core 1.7、Fortified 1.7、Harmony 1.7、Biotech/Odyssey 均在；CE 仅 1.6；VFE Power/Production、VEF Core 未安装 |

### 1.3 通过项摘要

- **版本元数据与加载路径**：`About/About.xml` 的 `supportedVersions` 为 `1.7`，`LoadFolders.xml` 的 `<v1.7>` 节点和全部目录存在，未再出现 1.6 兼容标记或旧目录名。
- **构建体系**：`net10.0`、游戏根目录 4 个程序集、Harmony 3 rc.11、外部 Fortified 引用的组合可正常构建；Release 门禁下无 nullable 警告；`Assemblies/DMSNF.dll` 与当前仓库 Libs 的 Release 构建一致。
- **API/反射**：用当前 `1.7.9846` 重新编译源码 0 错误；关键反射和 Harmony 目标在当前正式版中仍存在；`SkyfallerRocketTangentPatch` 已采用运行时 `TargetMethod()` 规避 metadata token 版本差异。
- **Def/XML**：Def 字段、Def 交叉引用、ParentName、Class 引用与贴图路径校验均通过；以当前正式版的数据对照未发现失效引用。
- **资源**：无需迁移自定义着色器或 AssetBundle；PNG 贴图可在 1.7 继续使用。
- **未发现** `NVorbis`、`RuntimeAudioClipLoader`、拆分 `UnityEngine.*` 模块、旧 `Mono.*` 等 1.7 已不存在的依赖；未发现直接的 `[Obsolete]` 用法。

### 1.4 未执行的验证与环境限制

1. **未启动游戏做 smoke test**：本次是静态核对 + 构建/测试/反射核对；没有在游戏内加载当前工作区版本、没有跑 Harmony 3 的全量 `PatchAll`、没有观察运行时日志和 UI/贴图行为。因此“未发现加载/编译阻断”是静态结论，不能替代实机验收。
2. **现有 `Player.log` 不能作为验收依据**：本机 `Player.log` 最后更新于 2026-12-16 19:11，对应游戏 `1.7.5028 rev893`，早于当前 `1.7.5041`，且日志中没有加载 DMSNF；不能用它证明当前版本 1.7 下的运行状态。
3. **游戏 Mods 目录中的 DMSNF 副本不是当前工作区**：`D:\Steam\steamapps\common\RimWorld\Mods\The-Deadman-s-Switch-New-Frontier` 是另一个较旧的 checkout（`e61c590`，DLL 590,848 bytes），而当前工作区提交的 `Assemblies/DMSNF.dll` 为 644,096 bytes；任何实机测试应使用从当前源码重建的 DLL。
4. **未纳入本次审查的未跟踪文件**：`Source/DMSNF/Docs/Copy/`、`tools/copy_doc.py`、`tools/copy_preview.py` 是工作区中未跟踪的文档/工具附件，不是构建输入，也不属于仓库内容。
5. **外部 1.7 状态待验证**：Combat Extended 1.7、VFE Power/Production 1.7、VEF Core 1.7 当前未安装；其可选补丁目标与反射字符串只能标记为待验证（见 2.3）。

## 二、兼容性问题（按严重程度分组）

> 分类口径：**第一类**指会导致加载失败、编译失败、运行时报错，或在当前正式版下产生**错误结果**的问题；**第二类**指影响体验、维护，或使用已弃用用法的问题。按严重度从高到低排列。
>
> 总判断：**未发现会导致 DMSNF 无法加载或源码无法编译的阻断项**；以下第一类问题不会立即阻止启动，但会在运行时产生错误结果或错误日志，应按优先级处理。

| 编号 | 严重度 | 类别 | 问题摘要 | 触发条件 |
|---|---|---|---|---|
| A1 | 高 | 正确性 / 1.7 运行时行为 | 1.6 时代的 Fortified 工作台 `TickInterval` 补丁在 1.7 造成重复推进，并跳过非 DMSNF 台的 Fortified `Tick` | 启用 DMSNF + Fortified 1.7；自动化改装台或任意其他模组的 `Fortified.Building_WorkTableAutonomous` |
| A2 | 中 | 加载期错误 / 本地化 | 两个 English `DefInjected` 目录名无法解析为 Def 类型，语言加载器跳过并记录错误，英文标签不生效 | 每次启动游戏（加载 English 语言） |
| A3 | 中 | 运行时报错（条件性） | Fortress Industrial 补丁无条件把 Citadel 的 `FT_transformer` 加入原版工作台，未同时启用 Citadel 时产生无效交叉引用 | 启用 Fortress Industrial 但未启用 Citadel |
| A4 | 中 | 构建/发布流程 | 参考程序集与已提交 DLL 仍对应 `1.7.9833.26819`，当前正式版为 `1.7.9846.31964`；同步后重建产物与已提交 DLL hash 不同，CI/发布门禁会失败 | 在已更新的正式版上运行 `tools/sync-libs.ps1` / 自托管 CI |
| B1 | 低 | 体验 / 元数据 | `About.xml` 与 `README.md` 的 DMS Core 创意工坊链接指向旧的 `3121742525`，当前 1.7 版本位于 `3819799478` | 玩家点击依赖链接 |
| B2 | 低 | 维护 / 文档 | 多处源码注释、`Retrofit_Compatibility_Whitelist.txt` 仍写 `1.6/...` 路径；一条注释仍称 Fortified 是“当前捆绑的 Libs”；历史迁移报告与现行构建说明并存 | 维护者按注释/文档操作 |

### 2.1 第一类：会导致加载失败、编译失败、运行时报错或结果错误的问题

#### A1（高）DMSNF 的 Fortified `TickInterval` 补丁与 1.7 的 `DoTick` 调度重复，导致工作量重复推进，并跳过其他模组台的 Fortified `Tick`

**位置**

- `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:45-47`（注释与注册调用）
- 同文件 `:110-146`（`PatchFortified_WorkTableAutonomous_TickInterval`：绑定 `TickInterval` 并在 `Tick` 上注册前缀）
- 同文件 `:209-246`（`Patch_Fortified_WorkTableAutonomous_TickCallBase.Prefix`：`hasAuto` 时手动调用 `TickInterval(1)`；否则 `return false`）
- 关联的主动推进：
  - `Source/DMSNF/RailAutomation/JobDriver_OperateAutonomousBench.cs:242-250` 调用 `FortifiedBenchOperator.TickBench(bench)`
  - `Source/DMSNF/RailAutomation/FortifiedBenchOperator.cs:14-18`
  - `Source/DMSNF/RailAutomation/Comp_RailWorker.cs:275-278`（注释“DMS 原生 Fortified 设施不会自跑”）
  - `Source/DMSNF/Retrofit/Core/FortifiedBenchUtility.cs:72-88`（`TryAdvancePreparedBill` 即手动调用 `TickInterval`）

**源码原文（关键片段）**

```csharp
// HarmonyPatches_Retrofit.cs:45-47
// Fortified.Building_WorkTableAutonomous 重写了 Tick() 但未调用 base.Tick()，导致 TickInterval() 从未执行，curWorkAmount 不减少。
// 不调用 base.Tick()（易触发整条继承链与组件逻辑导致卡死），改为在 Prefix 中仅调用 TickInterval(1)。
PatchFortified_WorkTableAutonomous_TickInterval(harmony);

// HarmonyPatches_Retrofit.cs:222-246
public static bool Prefix(Fortified.Building_WorkTableAutonomous __instance)
{
    bool hasAuto = DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill(__instance);
    if (hasAuto)
    {
        if (TickIntervalAction != null)
        {
            TickIntervalAction(__instance, 1);
        }
        ...
        return true; // 允许执行 Fortified 的高频特效与电力逻辑
    }
    else
    {
        // Prefix false：不执行 Fortified.Tick() 原方法；...
        return false;
    }
}
```

**RimWorld 1.7 的实际调度（反编译 `D:\Steam\steamapps\common\RimWorld\Assembly-CSharp.dll`，FileVersion `1.7.9846.31964`）**

```csharp
// Verse.Thing.DoTick()
if (def.tickerType == TickerType.Normal)
{
    Tick();                       // 调用虚方法 Tick()
    if (Destroyed) return;
    tickDelta++;
    int num = Mathf.Min(Mathf.Max(UpdateRateTicks, MinTickIntervalRate), MaxTickIntervalRate);
    if (tickDelta >= num || GenTicks.IsTickInterval(UpdateRateTickOffset, num))
    {
        TickInterval(tickDelta);  // 引擎另行调用 TickInterval，与 Tick() 是否调用 base 无关
        tickDelta = 0;
    }
}
```

`Fortified.Building_WorkTableAutonomous.TickInterval(int delta)`（Fortified 1.7，文件 `...\3498575851\1.7\Assemblies\Fortified.dll`）在 `prepared && CanRun` 时执行 `curWorkAmount -= delta * ...` 并调用 `ConsumeFuelForWork(delta)`；也就是说，**1.7 引擎本来就会调用 Fortified 的 `TickInterval`**。`GenTicks.GetCameraUpdateRate(Thing)` 返回 15（不在地图/离屏）或 `CurrentZoom + 1`（在镜头内），因此 `num` 被限制在 1–15。`Fortified.Building_WorkTableAutonomous.Tick()` 本身负责每 250 tick 的供电输出、`TryPullAndStart()` 与特效，不再负责工作量推进。

**影响**

1. **重复推进**：对 `AutomatableBenches` 中的台（已安装 DMSNF 自动化改装），`DoTick()` 的引擎调用之外，每 tick 又额外调用一次 `TickInterval(1)`。以 `num=1` 时工作量约翻倍；离屏 `num=15` 时约多 1/15。实际倍率随相机更新率变化。额外调用走 `ConsumeFuelForWork(1)`：其中 `UsedThisTick()` 会经 `CompRefuelable.Notify_UsedThisTick()` 按每 tick 速率扣燃料（`delta > 1` 时再按差值补扣），所以**工作量与燃料消耗都会随额外调用上升**，燃料/工作量比例大体保持但绝对速度与耗油都偏离原设计。
2. **跳过 Fortified 的 `Tick()`**：对不在 `AutomatableBenches` 中的 Fortified 自动台（包括未安装自动化改装的 DMSNF 台，以及其他模组的台），前缀返回 false，原 `Tick()` 被跳过；于是 Fortified 的供电输出（`Power.PowerOutput` 每 250 tick 更新）、`TryPullAndStart()`、特效逻辑全部不执行。`Tick_Postfix` 仍会执行，但只对存在 `CompRetrofittable` 的台做功耗修正，无法补回上述逻辑。
3. **跨模组影响**：DMS Core 的 `DMS_AutofacturerBenchBase`（`DMS_Production_Base.xml`）与 Citadel 的 `FT_ArcFurnace`/`FT_HeavyChem`（`FTC_Production.xml`）都使用 `thingClass=Fortified.Building_WorkTableAutonomous` 且 `tickerType=Normal`；这些台在未装 DMSNF 自动化改装时也会被跳过 `Tick()`。其中 DMS Core 是 DMSNF 的硬依赖。
4. **job/rail 的手动推进也重复**：`JobDriver_OperateAutonomousBench` 与 `FortifiedBenchOperator.TickBench()` 仍假定“DMS 原生 Fortified 设施不会自跑”，在 1.7 下引擎已经会推进它们，手动 `TickInterval(1)` 同样造成额外推进。`Comp_RailWorker.cs:278` 的判定和注释需要随之更新。

**严重度依据**：这不是崩溃或加载失败，但会让工作台的工作量、燃料消耗、特效与供电行为偏离设计，且影响硬依赖的 DMS Core 台；属于会产生错误结果的正确定性问题。

**历史说明**：该 workaround 在 `legacy/1.6` 分支也已存在；`legacy/1.6` 的 `Assembly-CSharp 1.6.9676.17735` 中 `Verse.Thing.DoTick()` 与 1.7 采用同样的“先 `Tick()`、再按 update rate 调用 `TickInterval(tickDelta)`”调度，因此它不是 1.7 新引入的回归，但仍是当前 1.7 分支的实际运行时缺陷。

**修复方向**：在 1.7 下不要再手动调用 `TickInterval`：删除 `HarmonyPatches_Retrofit.cs:47` 对 `PatchFortified_WorkTableAutonomous_TickInterval(harmony)` 的注册（或把 `Patch_Fortified_WorkTableAutonomous_TickCallBase.Prefix` 改为始终放行、不调用 `TickInterval`）；保留 `Patch_Fortified_WorkTableAutonomous_RetrofitPower` 的 `Tick/TickRare/Cancel` 后处理。同步删除 job/rail 侧的手动 `TickBench` 推进，改为依赖引擎的 `DoTick → TickInterval`；如果仍需要 `TickIntervalAction` 供其他地方调用，可保留 delegate 绑定，但不应再对 `Tick()` 注册手动推进前缀。实机对比同一条配方在固定镜头下 N tick 的 `curWorkAmount`，确认不再高于 Fortified 原始值。

---

#### A2（中）两个 English `DefInjected` 目录名与 Def 类型全名不一致，语言加载器会跳过整个目录并记录错误，英文标签不生效

**位置**

- `1.7/Languages/English/DefInjected/RetrofitDef/DMSNF_RetrofitDefs.xml`
- `1.7/Languages/English/DefInjected/DMSNF.SpaceResearch.AerospaceActivityDef/DMSNF_AerospaceActivities.xml`
- 类型定义：
  - `Source/DMSNF/Retrofit/Def/RetrofitDef.cs:7,12`：`namespace DMS.NF.Retrofit`，`class RetrofitDef`
  - `Source/DMSNF/SpaceProject/Platform/Defs/AerospaceActivityDef.cs:6,40`：`namespace DMSNF.SpaceProject`，`class AerospaceActivityDef`

**证据**

`Verse.LoadedLanguage.LoadData()`（反编译 `Assembly-CSharp.dll`，`1.7.9846.31964`）在读取 `DefInjected` 时，**直接用子目录名查找类型**：

```csharp
Type typeInAnyAssembly = GenTypes.GetTypeInAnyAssembly(name);
...
if (typeInAnyAssembly == null)
{
    loadErrors.Add("Error loading language from " + ... + ": dir " + directory4.Name
        + " doesn't correspond to any def type. Skipping...");
    continue;
}
```

`GenTypes.GetTypeInAnyAssemblyRaw` 对 mod 程序集使用 `assembly.GetType(typeName)`，要求类型全名（或标准 `Verse`/`RimWorld` 等忽略命名空间中的短名）；`DMS.NF.Retrofit.RetrofitDef` 与 `DMSNF.SpaceProject.AerospaceActivityDef` 在 DMSNF 程序集中的全名如下（以当前已提交 `Assemblies/DMSNF.dll` 反射确认）：

- `Assembly.GetType("RetrofitDef")` → `null`；`Assembly.GetType("DMS.NF.Retrofit.RetrofitDef")` → `DMS.NF.Retrofit.RetrofitDef`
- `DMSNF.SpaceResearch.AerospaceActivityDef` 类型不存在（`SP-001` 重排后已改为 `DMSNF.SpaceProject.AerospaceActivityDef`）

因此两个目录分别被判为“不对应任何 Def 类型”而跳过。对应英文文件中的 11 个 RetrofitDef 与 14 个 AerospaceActivityDef 的英文注入（label 与对应 description）不会生效；Defs 中的源标签是中文（如 `1.7/Defs/RetrofitDefs/DMSNF_RetrofitDefs.xml:6` 的 `<label>自动化改装</label>`、`1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:33` 的 `<label>大气层试飞</label>`），英文玩家会看到中文回退文本。

**触发条件**：每次以 English 语言启动游戏都会发生；不是特定存档或特定 mod 组合。

**当前校验为何未发现**：`tools/validate_config.py` 的 `validate_definjected` 只按 `rglob("*.xml")` 检查标签是否引用已有 DefName，不检查 `DefInjected` 直接子目录名是否能解析到 Def 类型，所以脚本显示 248 个标签全部通过，但游戏实际会跳过这两个目录。

**严重度依据**：不阻止加载，但会在启动时产生语言加载错误，且 25 个 Def（11 个 RetrofitDef + 14 个 AerospaceActivityDef）的英文 label/description 不会生效；属于用户体验与本地化正确性问题。

**历史说明**：`RetrofitDef` 这一目录名在 `legacy/1.6` 分支已经存在（类命名空间同为 `DMS.NF.Retrofit`），属于遗留问题；`DMSNF.SpaceResearch.AerospaceActivityDef` 则是 `SP-001` 把命名空间改为 `DMSNF.SpaceProject` 之后产生的目录名漂移。两者都按当前 1.7 的语言加载规则失效。

**修复方向**：将目录分别重命名为 `DMS.NF.Retrofit.RetrofitDef` 与 `DMSNF.SpaceProject.AerospaceActivityDef`（目录名必须与类型全名一致）；并给 `validate_config.py` 增加“`DefInjected` 直接子目录名必须能解析到现有 Def 类型”的校验（见第三部分）。

---

#### A3（中）Fortress Industrial 补丁无条件添加 Citadel 的 `FT_transformer`，未同时启用 Citadel 时会产生无效 Def 引用

**位置**

- `LoadFolders.xml:12`：只要 `Aoba.Fortress.Industrial` 激活就加载 `1.7/Mods/Fortifications - Industrial`（没有 Citadel 条件）
- `1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressIndustrial.xml:121-137`：

```xml
<!-- 机械加工台与精密装配台：链接 FT_transformer -->
<Operation Class="PatchOperationSequence">
    <operations>
        <li Class="PatchOperationAdd">
            <xpath>Defs/ThingDef[defName="TableMachining"]/comps/li[@Class="CompProperties_AffectedByFacilities"]/linkableFacilities[not(li="FT_transformer")]</xpath>
            <value><li>FT_transformer</li></value>
        </li>
        <li Class="PatchOperationAdd">
            <xpath>Defs/ThingDef[defName="FabricationBench"]/comps/li[@Class="CompProperties_AffectedByFacilities"]/linkableFacilities[not(li="FT_transformer")]</xpath>
            <value><li>FT_transformer</li></value>
        </li>
    </operations>
</Operation>
```

**外部证据**

- `FT_transformer` 的定义位于 Citadel 模组内容：`D:\Steam\steamapps\workshop\content\294100\2887532326\1.6\Defs\Things\FTC_Production.xml:229`（`<defName>FT_transformer</defName>`；该路径是 Citadel 的 1.7 加载内容，Citadel 的 `LoadFolders.xml` 的 `<v1.7>` 复用 `1.6`）。
- Fortress Industrial 自己对同一引用的做法是加 `MayRequire="Aoba.Fortress.Industrial.Citadel"`：`D:\Steam\steamapps\workshop\content\294100\2561619583\1.6\Defs\FT_Production.xml:29`。

**影响**：当玩家启用 Fortress Industrial 但未启用 Citadel 时，补丁的 xpath 均能命中（`TableMachining`/`FabricationBench` 是原版 Def），于是 `linkableFacilities` 被写入不存在的 `FT_transformer`。RimWorld 的 `DirectXmlCrossRefLoader.WantedRefForObject.TryResolve` 会记录 `Log.Error("Could not resolve cross-reference: No Verse.ThingDef named FT_transformer found ...")`，字段解析失败。它不会阻止加载，但启动日志会出现红色交叉引用错误，且该设施链接不可用。若同时启用 Citadel 则正常。

**验证方式**：仅启用 DMSNF、Fortress Industrial 与硬依赖（不启用 Citadel），启动游戏后在 `Player.log` 搜索 `FT_transformer`/`Could not resolve cross-reference`；并在游戏内检查机械加工台/精密装配台的设施链接列表。该结论基于 1.7 已安装版本的 Def 内容与 XML 补丁语义，未做游戏内实测。

**修复方向**：把这两段 `FT_transformer` 链接操作移入 `1.7/Mods/Fortification Industrial - Citadel/Patches/`（该目录已由 `LoadFolders.xml:13` 在 Citadel 激活时加载），或在补丁值上加 `MayRequire="Aoba.Fortress.Industrial.Citadel"` / 用 `PatchOperationConditional` 检测 `Defs/ThingDef[defName="FT_transformer"]` 存在后再添加。

---

#### A4（中）参考程序集与已提交 DLL 停留在 `1.7.9833.26819`，当前正式版为 `1.7.9846.31964`；按文档同步后 CI/发布门禁会失败

**位置**

- `Source/DMSNF/README_build.md:19,20,21,22,39,44` 写死“当前”版本为 `1.7.9833.26819`、`UnityStubs 1.0.0+49a0a97f`、`Waylith 1.0.0+00a28929`
- `CHANGELOG.md:11` 记录参考集从 `1.7.9810.32479` 更新到 `1.7.9833.26819`
- 当前 `Source/DMSNF/Libs/RimWorld/Assembly-CSharp.dll` 的 AssemblyName/FileVersion 仍为 `1.7.9833.26819`
- 已提交 `Assemblies/DMSNF.dll` 与当前仓库 Libs 的 Release 构建一致（SHA256 `236F49B50E8878D8...`）
- CI 门禁：`.github/workflows/ci.yml:89-121` 先 `sync-libs.ps1` 再从本机同步的引用构建，并把新产物与 `Assemblies/DMSNF.dll` 比对；发布工作流 `.github/workflows/release.yml` 有同样的同步/构建/比对；本地对应 `tools/check-committed-dll.ps1:26-28`、`tools/verify-all.ps1` 的步骤 2–3

**已复现的事实**

- 本机 `D:\Steam\steamapps\common\RimWorld` 的 `Version.txt` 为 `1.7.5041 rev1065`，`Assembly-CSharp.dll` 的 FileVersion 为 `1.7.9846.31964`（2026-12-17 06:02 更新）。
- 把仓库的 `Source` 复制到临时目录、用该当前正式版的 4 个游戏程序集（并保持 Harmony/Fortified 一致）构建原 `DMSNF.csproj` 的 Release 配置：**0 warning / 0 error**，产物 SHA256 为 `55404F18F812D44F...`，与已提交 DLL 的 `236F49B5...` 不同。
- 也就是说：**源码本身对 `1.7.9846` 没有编译级 API 破坏**，但仓库的参考集、说明、变更日志与已提交二进制都仍停留在 `1.7.9833`。如果自托管 runner 的游戏已像本机一样自动更新到 `1.7.9846`，`Verify committed DLL consistency` 会失败；即使 runner 暂时还是 `1.7.9833`，当前提交也没有针对“当前正式版”的构建证据。
- `tools/sync-libs.ps1:103-107` 只检查文件存在并复制，不记录/校验目标游戏 build；因此 runner 的游戏一更新，是否通过门禁完全取决于是否有人手动重建并提交 DLL。

**严重度依据**：不是游戏运行时错误，但它是当前正式版的构建可复现性/发布门禁问题；如果官方 1.7 小版本继续更新，需要明确的重建流程和基线锁定。本次核查已确认 `1.7.9846` 下源码与反射目标仍兼容（所以没有把它列为编译阻断），但不能把旧 DLL 的“能加载”当成“已验证”。

**修复方向**：用当前正式版重新执行 `tools/sync-libs.ps1`，再执行 `tools/rebuild-dll.ps1` 生成并提交新的 `Assemblies/DMSNF.dll`；同步更新 `README_build.md`、`CHANGELOG.md` 和 `Source/DMSNF/Libs/README.md` 的版本记录；在 `tools/sync-libs.ps1` 或 CI 中增加“期望的 `Assembly-CSharp`/`Version.txt` build”校验并给出清晰失败信息，避免参考集静默漂移。重建后重新核对 `Assemblies/DMSNF.dll` 的 hash 与 `DMSNF.csproj` 的 Release 构建一致。

> 说明：如果“1.7 正式版”的口径被锁定为 `1.7.9833.26819`（例如发布包只针对该 build），则 A4 应按“记录基线并拒绝未记录的参考集变更”处理；但就本机当前可用的正式版 `1.7.9846.31964` 而言，上述漂移成立。

### 2.2 第二类：影响体验、维护或使用已弃用用法的问题

#### B1（低）`About.xml` / `README.md` 的 The Dead Man's Switch 创意工坊链接指向旧的 `3121742525`

**位置**

- `About/About.xml:29`：

```xml
<steamWorkshopUrl>https://steamcommunity.com/sharedfiles/filedetails/?id=3121742525</steamWorkshopUrl>
```

- `README.md:31`：`[The Dead Man's Switch](https://steamcommunity.com/sharedfiles/filedetails/?id=3121742525)`

**证据**：本机创意工坊目录 `D:\Steam\steamapps\workshop\content\294100\3121742525` 为空；当前安装的 1.7 版 `Aoba.DeadManSwitch.Core` 位于 `...\294100\3819799478`，其 `About/About.xml` 中 `packageId=Aoba.DeadManSwitch.Core`、`supportedVersions` 含 `1.7`、`modVersion=2.0.5`。玩家从 mod 依赖页点击旧链接时可能看到旧内容/空条目；如果已经安装 1.7 版则不影响加载。这不是硬依赖缺失，而是依赖入口的元数据过期。

**修复方向**：将 `About/About.xml:29` 与 `README.md:31` 更新为 1.7 版工坊条目（本机为 `3819799478`），或按你的发布页统一维护一个链接。

#### B2（低）多处 1.6 路径与过时的 Fortified “捆绑”描述

**位置与原文**

- `Source/DMSNF/ColonialOffice/Def/MaterielAllowanceTuningDef.cs:6`：`由 <c>1.6/Defs/ColonialOffice/DMSNF_MaterielAllowanceTuning.xml</c> 维护`
- `Source/DMSNF/ColonialOffice/Def/NewsEntryDef.cs:28`：`由 XML 维护（1.6/Defs/ColonialOffice/DMSNF_NewsEntries.xml）`
- `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeMarqueeText.cs:27`：`（1.6/Defs/ColonialOffice/DMSNF_NewsEntries.xml）`
- `Source/DMSNF/MaterielAllowanceTuning.cs:8`：`（<c>1.6/Defs/ColonialOffice/DMSNF_MaterielAllowanceTuning.xml</c>）`
- `1.7/Languages/English/DefInjected/ScenarioDef/DMSNF_Scenarios.xml:3`：`keep in sync with 1.6/Defs/Scenario/DMSNF_Scenarios.xml`
- `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:217`：`当前捆绑的 Libs/Fortified/Fortified.dll 满足该不变量`（Fortified 已改为外部前置，不再捆绑）
- `Retrofit_Compatibility_Whitelist.txt:21,67,108,124,145,156,210,270,316,357,373,394,405,459` 的“参考来源/source”仍全部指向 `1.6/...`（该文件随发布包分发但不被游戏加载）
- `Source/DMSNF/Docs/RIMWORLD_1.7_MIGRATION_ASSESSMENT.md` 是历史快照：文件头第 3 行已标注“2026-11-28 前”，但正文仍保留当时的状态与建议（例如第 17 行“0 errors / 18 warnings”、第 21 行“仍为 net48”、第 23 行“About.xml 仍为 1.6”），容易被误读为当前结论

**影响**：不影响游戏加载或运行，但会误导维护者/用户按已不存在的 `1.6/` 路径修改文件，或误以为 Fortified 仍在 `Libs` 中。历史评估报告已明确标注历史；建议保留但在开头补上“以上结论已被 `README_build.md`/`CHANGELOG.md` 的现行状态取代”的指针。

**修复方向**：统一把上述当前性注释改为 `1.7/...`；将 `HarmonyPatches_Retrofit.cs:217` 改为“外部 Fortified 1.7 当前满足该不变量，升级 Fortified 后需回归验证”；更新 `Retrofit_Compatibility_Whitelist.txt` 的 source 路径；为历史评估报告加“历史/已取代”链接。该改动的风险低，可随下次提交顺手完成。

#### B3 已弃用用法检查结论

- 以 `1.7.9846` 引用集编译（Release、`TreatWarningsAsErrors=true`）为 **0 warning**；没有 CS0618（`[Obsolete]`）使用。
- 未发现 1.7 已移除的 `NVorbis`、`RuntimeAudioClipLoader`、`Mono.*`、`System.Runtime.Remoting`、`UnityEngine.Jobs`、Burst 等命名空间/类型引用。
- 未发现自定义 shader、AssetBundle、`.dds` 或 `Assets.zip` 迁移负担；未发现 `CellRect.GetIterator()` 等已知旧 API。
- 唯一需要注意的“字符串方法” `RoyalTitlePermitWorker.AidDisabled_NewTemp` 在当前 `1.7.9846` 中存在且签名匹配（`Boolean (Map, Pawn, Faction, String&, Boolean)`）；`AidDisabled_NewTemp` 的 `_NewTemp` 命名本身不等于 `[Obsolete]`，本次未发现它被标记为弃用。

### 2.3 待验证项（不计入已确认问题）

| 待验证项 | 原因 | 验证方式 |
|---|---|---|
| 当前工作区 DLL/源码在真实游戏 1.7.5041 中的加载与 Harmony 3 注册 | 本次未启动游戏；现有日志过旧且未加载 DMSNF | 用隔离存档/`-quicktest` 启动，启用 DMSNF 及硬依赖，检查 `Player.log`：不得出现 `incompatible version`、`HarmonyException`、`InvalidProgramException`、`Patch operation ... failed`、`doesn't correspond to any def type`、`Could not resolve cross-reference`；重点测试自动化工作台、rail 操作、ColonialOffice、SpaceProject、Retrofit |
| A1 修复后的工作量倍率、燃料消耗与 Fortified `Tick` 行为 | 需实际运行才能量化相机更新率/台子状态 | 固定镜头，在安装 DMSNF 自动化改装的 TableMachining 与直接使用 Fortified 的 DMS Core/Citadel 台上比较 N tick 的 `curWorkAmount`、供电输出、`TryPullAndStart` 与特效；确认无重复推进且其他模组的 Tick 不再被跳过 |
| A2 修复后的语言加载 | 需以 English 语言启动 | 启动后检查 `Player.log` 无 `doesn't correspond to any def type`；游戏内查看 11 个 retrofit 标签与 14 个航天活动标签是否显示英文 |
| A3 修复后的条件性交叉引用 | 需仅启用 Fortress Industrial、不启用 Citadel | 启动后检查 `Player.log` 无 `Could not resolve cross-reference ... FT_transformer`；启用 Citadel 后检查链接功能正常 |
| CE 1.7 可选补丁 | 本机仅安装 CE 1.6；`1.7/Mods/Combat Extended` 只在 CE 激活时加载 | 安装 CE 1.7，启用 DMSNF 与 CE，检查 `AmmoBench`、`DMS_TableAmmoPrinter` 补丁与日志 |
| VFE Power/Production 1.7 可选补丁 | 本机未安装 VFE Power/Production；`1.7/Mods/VanillaFurnitureExpanded-*` 只在对应包激活时加载 | 安装 1.7 版 VFE Power/Production，启用后检查 `VFE_TableMachiningLarge` 等 xpath 与 `fixedBillGiverDefs` 目标；该部分本次仅静态列出目标名 |
| VEF Core 反射（`VEF.Planet.HireableSystemStaticInitialization.Hireables`、`HiringContractTracker.*`、`Dialog_Hire` 等） | 本机未安装 VEF Core 1.7 | 安装后打开通讯/雇佣对话框，检查 `[DMSNF] ColonialOffice: failed to ... via reflection` 日志与过滤行为；当前代码已有 `IsVefCoreActive` 与软失败路径 |
| `1.7.9833` 编译的已提交 DLL 在 `1.7.9846` 运行时的精确绑定 | 本次只做了源码对 9846 的编译与反射核对，未实机加载旧 DLL | 先实机启动当前提交 DLL 记录日志，再按 A4 重建 DLL 复测；正常应因 `LaxAssemblyBinding` 可加载，但仍需确认无 `MissingMethodException`/反射失败 |
| UnityStubs/Waylith 图形与 IMGUI 行为（贴图、DrawMesh、发射台 ghost、UI 图标） | 编译通过不等于渲染一致 | 实机打开 ColonialOffice 对话框、SpaceProject 发射台/试车台窗口，检查贴图、字体、布局、粒子/特效 |
| DMS Core 1.7 / Fortified 1.7 / Citadel / DMSE 与 DMSNF 的完整运行联动 | 这些外部包本机已安装并支持 1.7，但未在本次运行测试中组合加载 | 使用实际 mod 组合启动，逐一验证 DMS 生产台、Fortified 工作台、Citadel 熔炉/发电机、DMSE 配方；重点覆盖 A1 和 A3 |

## 三、改进建议（含优先级与改动位置）

> 优先级定义：**P0** = 与 1.7 运行时正确性直接相关、应尽快修复；**P1** = 会产生启动错误/条件性错误或发布门禁失败，应随下一轮提交修复；**P2** = 元数据/文档维护，可顺手处理。

### P0-1：去掉 1.7 下已过时的 Fortified `TickInterval` 手动推进（对应 A1）

**改动位置**

- `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:45-47`：删除 `PatchFortified_WorkTableAutonomous_TickInterval(harmony);` 的注册（或将该方法的注册移除）。
- `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:209-246`：删除/停用 `Patch_Fortified_WorkTableAutonomous_TickCallBase.Prefix` 对 `Tick()` 的前缀；不要在这里调用 `TickIntervalAction(__instance, 1)`。若仍需保持 `TickIntervalAction` 供 `FortifiedBenchUtility` 使用，只保留 `TickInterval` 的 `AccessTools.MethodDelegate` 绑定，注释说明“1.7 由 `Thing.DoTick()` 调度 TickInterval，这里仅保留 delegate 供其他诊断/调用”。
- `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:45-46,204-220` 的注释：把“Fortified 的 Tick 不调用 base 导致 TickInterval 不执行”替换为 1.7 的事实——`Verse.Thing.DoTick()` 在 `Tick()` 之后独立调用 `TickInterval(tickDelta)`，且 `Fortified.Building_WorkTableAutonomous.Tick()` 负责供电/拉料/特效。
- `Source/DMSNF/RailAutomation/JobDriver_OperateAutonomousBench.cs:242-250`、`Source/DMSNF/RailAutomation/FortifiedBenchOperator.cs:14-18`、`Source/DMSNF/RailAutomation/Comp_RailWorker.cs:275-278`：删除手动 `TickBench`/`TickInterval` 推进和对“DMS 原生 Fortified 设施不会自跑”的判定/注释，改为依赖引擎调度；河姆渡只在需要 `StartBill`/`Finish` 等状态转换时介入。
- `Source/DMSNF/Retrofit/Core/FortifiedBenchUtility.cs:47-55,72-88`：若移除 `TickInterval` 调用，调整 `ValidateReflection` 不再要求 `TickIntervalAction` 非空（或将其降级为诊断信息），避免自检误报。
- 保留 `PatchFortified_WorkTableAutonomous_RetrofitPower` 的 `Tick_Postfix`/`TickRare_Postfix`/`Cancel_Postfix`（它们负责 DMSNF 改装功耗，不是工作量推进）。
- `Source/DMSNF/RailAutomation/Comp_RailWorker.cs:278` 及 `JobDriver_OperateAutonomousBench.cs:12-16` 的说明改为 1.7 行为。

**为什么**：1.7 的 `Thing.DoTick()` 会在 `Tick()` 后调用 `TickInterval(tickDelta)`；继续手动调用会把工作量推进两次，且返回 false 会跳过其他模组 Fortified 台的供电/拉料/特效。修复后工作量推进只由引擎一次完成，并恢复 Fortified `Tick()` 的完整语义。

**验收**：固定镜头、同一条配方/同一台 TableMachining，关闭/开启自动化改装比较 N tick 内 `curWorkAmount` 与产出耗时；同时用 DMS Core/Citadel 的 Fortified 台确认供电与特效仍然执行；`Player.log` 无新增异常。

### P1-1：重命名两个 `DefInjected` 目录并补校验（对应 A2）

**改动位置**

- 将 `1.7/Languages/English/DefInjected/RetrofitDef/` 重命名为 `1.7/Languages/English/DefInjected/DMS.NF.Retrofit.RetrofitDef/`。
- 将 `1.7/Languages/English/DefInjected/DMSNF.SpaceResearch.AerospaceActivityDef/` 重命名为 `1.7/Languages/English/DefInjected/DMSNF.SpaceProject.AerospaceActivityDef/`。
- 文件本身不改内容（`DMSNF_RetrofitDefs.xml`、`DMSNF_AerospaceActivities.xml` 的标签格式本身符合当前扁平 `LanguageData` 写法）。
- `tools/validate_config.py` 的 `validate_definjected`：在解析每个 XML 前，读取 `xml_path` 在 `DefInjected/` 下的第一层目录名，按游戏规则解析为 Def 类型（标准类型可用 `Verse`/`RimWorld` 等常见命名空间，mod 自定义类型要求类型全名），解析失败即 `fail(...)`；校验目录名与实际包含的 DefName 的类型也一致（例如 `RetrofitDef` 条目必须落在 `DMS.NF.Retrofit.RetrofitDef` 目录）。
- 可增加一个反例测试：故意把目录改错时 `validate_config.py` 必须失败，避免 `SP-001` 这类命名空间重排再次漏检。

**为什么**：游戏语言加载器按目录名解析类型，解析失败会跳过整个目录；仅检查 DefName 存在无法发现该类问题（当前 validate_config 显示“248 DefInjected tags all reference existing DefNames”，但实际有两个目录被游戏跳过）。

**验收**：`python tools/validate_config.py` 通过；English 启动日志不再出现 `doesn't correspond to any def type`；游戏内 11 个 retrofit 与 14 个航天活动的标签显示英文。

### P1-2：为 `FT_transformer` 设施链接加 Citadel 条件（对应 A3）

**改动位置**

- `1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressIndustrial.xml:121-137`：将添加 `FT_transformer` 的两个操作移入 `1.7/Mods/Fortification Industrial - Citadel/Patches/`（该目录已由 `LoadFolders.xml:13` 在 Citadel 激活时加载）；或在两个 `<value>` 内写成 `<li MayRequire="Aoba.Fortress.Industrial.Citadel">FT_transformer</li>`。
- 可同时在补丁外层使用 `PatchOperationConditional` 检测 `Defs/ThingDef[defName="FT_transformer"]` 存在，避免其他版本改名时再次产生错误。
- 保持 `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:543-555` 对 `FT_transformer` 的运行时 `GetNamedSilentFail` 逻辑不变（本身是软失败）。

**为什么**：`FT_transformer` 由 Citadel 提供；当前补丁只在 Fortress Industrial 激活时加载，未同时启用 Citadel 时会产生无效交叉引用错误，且原版工作台的设施链接列表会被写入不存在项。Fortress Industrial 自己对同一引用使用 `MayRequire="Aoba.Fortress.Industrial.Citadel"`，本次补丁应与其保持一致。

**验收**：仅启用 Fortress Industrial（不启用 Citadel）启动，`Player.log` 无 `FT_transformer` 交叉引用错误；同时启用两者时机械加工台/精密装配台的变压器链接功能正常。

### P1-3：同步当前正式版参考集并重建已提交 DLL（对应 A4）

**改动位置**

- 在本机已安装 `1.7.5041 rev1065 / Assembly-CSharp 1.7.9846.31964` 的环境执行：

```powershell
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1
```

- 更新 `Source/DMSNF/README_build.md:18-22,39-44` 与 `CHANGELOG.md:11` 中的版本号（`Assembly-CSharp`/`UnityStubs`/`Waylith`）。
- `tools/sync-libs.ps1`：增加对游戏 `Version.txt` 或 `Assembly-CSharp` 版本号的期望校验/记录。例如在同步前读取 `Assembly-CSharp` 的 `FileVersion`，与脚本中约定的 `1.7.9846.31964` 比较；或生成 `Libs/Versions.txt`（不入库的 gitignore 范围）供构建日志输出。CI 应显式打印并将期望的 build 作为门禁，一旦官方 1.7 更新给出明确提示“需要同步并重建 DLL”，而不是让 hash 比对以难以理解的方式失败。
- `.github/workflows/ci.yml:89-121` 与 `.github/workflows/release.yml`：保持“先同步再构建再比对”的顺序，但应在 `sync-libs` 之后打印/校验游戏 build 与 `README_build.md` 记录的基线是否一致；如不一致应失败并提示需要更新文档/DLL。
- 更新 `Source/DMSNF/Libs/README.md` 的来源日期/版本描述（如列出当前 build）。

**为什么**：当前正式版已经更新，而仓库的参考集/文档/已提交 DLL 还是旧 build。源码对 `1.7.9846` 编译 0 warning、关键反射目标全部存在，因此无需改 C#；但需要让构建基线、提交产物和文档重新对齐，否则按 README 执行会得到与已提交 DLL 不一致的 hash，CI/发布门禁会失败，也没有针对当前正式版的真实构建证据。

**验收**：`tools/sync-libs.ps1`、`tools/rebuild-dll.ps1`、`tools/check-committed-dll.ps1`、`dotnet test`、`python tools/validate_config.py` 全通过；新提交的 `Assemblies/DMSNF.dll` 与当前正式版参考集的 Release 构建 hash 一致；在 `1.7.5041 rev1065` 下完成一次游戏内 smoke test。

### P2-1：修正 DMS Core 的只读旧链接（对应 B1）

**改动位置**

- `About/About.xml:29` 与 `README.md:31`：将 `3121742525` 替换为当前 1.7 版工坊条目（本机为 `3819799478`），或统一指向同一页面。

**为什么**：旧条目在本机工坊目录为空，当前 1.7 `Aoba.DeadManSwitch.Core` 位于 `3819799478`；修正后玩家从依赖页可直接找到正确版本。此项不影响已安装依赖的加载。

### P2-2：清理当前性注释与过时的“捆绑 Fortified”描述（对应 B2）

**改动位置**

- `Source/DMSNF/ColonialOffice/Def/MaterielAllowanceTuningDef.cs:6`
- `Source/DMSNF/ColonialOffice/Def/NewsEntryDef.cs:28`
- `Source/DMSNF/ColonialOffice/Shell/ColonialOfficeMarqueeText.cs:27`
- `Source/DMSNF/MaterielAllowanceTuning.cs:8`
- `1.7/Languages/English/DefInjected/ScenarioDef/DMSNF_Scenarios.xml:3`
- `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:217`
- `Retrofit_Compatibility_Whitelist.txt` 中 `1.6/...` 的 source 行（`21,67,108,124,145,156,210,270,316,357,373,394,405,459`）
- `Source/DMSNF/Docs/RIMWORLD_1.7_MIGRATION_ASSESSMENT.md:3` 附近补一个“已被 `README_build.md`/`CHANGELOG.md` 取代”的链接（正文无需重写，保持历史快照属性）

**改什么**：把 `1.6/...` 改为 `1.7/...`；把“当前捆绑的 Libs/Fortified/Fortified.dll”改为“外部 Fortified 1.7 当前满足该不变量，升级后需回归验证”；白名单的 source 路径同步；历史报告加替代链接。

**为什么**：当前性注释会误导维护者按已不存在的路径查找文件；Fortified 的“捆绑”描述已与当前外部引用架构不符，而该注释描述的不变量是行为正确性所需的前提。

### P2-3：把本次静态核对转为可复跑的校验/回归清单（建议）

- 在 `tools/validate_config.py` 增加 A2 的目录类型校验；在 `tools/verify-all.ps1` 中运行一次，保证每次构建/发布前检查。
- 维护一份最小 smoke test 清单（放入发布前 checklist 或 `README_build.md` 的验收段落）：启动后检查 `Player.log` 关键词（`incompatible version`、`HarmonyException`、`InvalidProgramException`、`Patch operation ... failed`、`doesn't correspond to any def type`、`Could not resolve cross-reference`）；实测自动化工作台、Rail 操作、ColonialOffice、SpaceProject 发射台/试车台、Retrofit 菜单；外部联动至少覆盖 DMS Core、Fortified、Citadel、Cinders、DMSE。
- 保留“`Libs/**/*.dll` 与 `Fortified.dll` 不入库”的现有守卫；同步参考集后仍按该规则操作。

### 附：本次审查未修改仓库中的其他文件

本次只新增本报告一份文档；没有修改源码、配置、`Assemblies/DMSNF.dll` 或其它已跟踪文件，也没有执行 commit、push、新建分支或提交 PR。构建/测试产生的 `bin/`、`obj/` 为既有 `.gitignore` 范围，不属于交付修改。
