# NewFrontier RimWorld 1.7 适配全量评估报告

> 基线：`SpaceProject` 分支工作区快照（含当时未提交的 SpaceProject 改动）  
> 迁移分支：`adapt/rimworld-1.7`  
> 迁移工作副本：`D:\ModDev\NewFrontier-1.7-adapt`  
> 原始开发工作区：`D:\ModDev\NewFrontier-dev`（当前是 RimWorld Mod 的 junction 目标）  
> 参考文档：`C:\Users\12135\.dsh\attachments\v1\files\50\509c7c03565a04c0bac409d7bf79500bc10560e85ad795b8e46be1c5f8067dd0\RimWorld_1.7_vs_1.6.md`
>
> 本报告只做评估，不修改功能代码。下一 Agent 应在 `adapt/rimworld-1.7` 分支继续迁移。

---

## 0. 结论摘要

**代码层兼容性明显高于预期：** 将 `Source/DMSNF/**/*.cs`（排除 `Libs`、`bin`、`obj`）直接用 `net10.0`、RimWorld 1.7 的 `Assembly-CSharp.dll` / `UnityStubs.dll` / `Waylith.dll`、Harmony 3.0.0-rc.2 和 Fortified 1.7 编译，结果为 **0 errors / 18 warnings**；没有出现缺失 Unity API、缺失 RimWorld API 或缺失类型导致的编译错误。

**真正的迁移工作量集中在四类：**

1. **构建体系**：`DMSNF.csproj` 仍为 `net48`，引用 1.6 的 `Assembly-CSharp`、拆分后的 `UnityEngine.*`、Harmony 2 和旧 Fortified。
2. **Release 门禁**：1.7 引用程序集带了更完整的 nullable 元数据，原本 1.6 下 0 warning 的 Release 构建会出现 18 个可空性 warning；项目启用了 `TreatWarningsAsErrors`，会直接变成 error。
3. **版本元数据与加载路径**：`About.xml`、`LoadFolders.xml`、打包脚本和校验脚本仍写死 1.6；当前启动日志明确显示 `DMS.Submod.NewFrontier (incompatible version)`。
4. **外部依赖**：硬依赖 `Aoba.DeadManSwitch.Core` 本地版本只支持 1.6；CE、VFE Power/Production、工业城塞、Cinders、DMS Expedition、USAC 等可选联动也只支持到 1.6。Fortified Framework 是唯一已确认支持 1.7 的关键依赖。

**Harmony 目标核验：** 所有项目里以字符串/反射方式指定的原版与 Fortified 1.7 目标都已用反编译证据核验存在，关键 transpiler 的 1.7 IL 模式仍匹配；但 Harmony 3 的 stricter runtime 行为和 `PatchAll` 单点失败语义仍需游戏内 smoke test。

**资源层：** 项目没有自定义 `.shader`、AssetBundle、`.dds`、`Sounds/` 或 `Assets.zip`；当前 `Textures/**` 只有 PNG，不需要 `ShaderDef` / `MaterialDef` 迁移。XML 中所有 93 个类引用都能在 1.7 类型表中匹配，50 个 DMSNF/Fortified 类引用也能在 1.7 构建产物/Fortified 1.7 中找到。

---

## 1. 扫描范围与验证环境

### 1.1 范围

已扫描：

- 根目录配置：`About/About.xml`、`LoadFolders.xml`、`.github/**`、`tools/**`
- `1.6/` 下全部 XML、Defs、Patches、Languages、Mods 兼容目录：94 个 XML
- `Source/DMSNF/**/*.cs` 与 `Source/DMSNF.Tests/**/*.cs`：230 个 `.cs`（含测试）
- `Textures/**`：136 个 PNG
- `Assemblies/DMSNF.dll`、`Assemblies/DMSNF.pdb`、`Retrofit_Compatibility_Whitelist.txt`
- 根目录/文档中的 1.6、build、Harmony、Unity 相关引用

按指令**没有扫描**：`Source/DMSNF/Libs/**` 第三方/参考 DLL 的内部实现。但迁移时必须替换这些引用文件。

### 1.2 RimWorld 1.7 本机环境

| 项 | 值 |
|---|---|
| 游戏根目录 | `D:\Steam\steamapps\common\RimWorld` |
| `Assembly-CSharp.dll` | `1.7.9781.31297`，15,460,352 bytes |
| `UnityStubs.dll` | 946,176 bytes |
| `Waylith.dll` | 1,484,288 bytes |
| Harmony 1.7 | `D:\Steam\steamapps\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll`，3.0.0.0-rc.2 |
| Fortified 1.7 | `D:\Steam\steamapps\workshop\content\294100\3498575851\1.7\Assemblies\Fortified.dll`，1.0.0 |
| 反编译上下文 `rw16` | 实际指向本机 1.7 `Assembly-CSharp.dll`；type count 16,215 / method count 77,371，与参考文档 1.7 数字一致 |

### 1.3 关键验证结果

| 验证 | 命令/方法 | 结果 |
|---|---|---|
| 1.7 编译探针 Debug | `dotnet build DMSNF17.csproj` | **成功，0 errors / 18 warnings** |
| 1.7 编译探针 Release + WarningsAsErrors | `dotnet build -c Release -p:TreatWarningsAsErrors=true` | **失败，18 errors**，全部为 CS86xx nullable warning 升级 |
| 现有纯逻辑测试 | `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj` | **82 passed / 0 failed** |
| 现有 XML/翻译/DefOf 校验 | `python tools/validate_config.py` | **全部通过**（96 XML、256 defs、9 DefOf、994 Keyed、192 DefInjected） |
| XML 类引用对 1.7 | 解析 1.6 XML + 1.7 类型表比对 | 93 个候选类引用，**vanilla missing = 0** |
| 自定义类引用 | 解析 XML + 1.7 probe DLL/Fortified 1.7 类型表 | 50 个引用全部可解析，唯一“missing”是 assembly-qualified 字符串在比对脚本中的误报 |
| Player.log 版本识别 | 读取 `%LocalLow%\Ludeon Studios\...\Logs\Player.log` | 第 330 行：`- DMS.Submod.NewFrontier (incompatible version)` |

> 编译探针位于 `D:\ModDev\NewFrontier-1.7-probe`，使用绝对路径引用本机 1.7 程序集；不是最终工程文件，只用于证明 API 兼容性。完整实现时应改为仓库内可复现的 `Libs` 或环境变量路径。

---

## 2. P0 阻塞项（必须处理）

### P0-1 目标框架与引用程序集迁移

**文件：** `Source/DMSNF/DMSNF.csproj`

**现状：**

- 第 3 行：`<TargetFramework>net48</TargetFramework>`
- 第 19 行：`Microsoft.NETFramework.ReferenceAssemblies` 1.0.3
- 第 30-33 行：`0Harmony` 指向 `Libs\0Harmony\0Harmony.dll`（当前 2.3.3）
- 第 34-37 行：`Assembly-CSharp` 指向 `Libs\RimWorld\Assembly-CSharp.dll`（1.6.9676.17735）
- 第 38-41 行：`Fortified` 指向 `Libs\Fortified\Fortified.dll`（旧版）
- 第 50-64 行：引用 `UnityEngine.dll`、`UnityEngine.CoreModule.dll`、`UnityEngine.IMGUIModule.dll`、`UnityEngine.TextRenderingModule.dll`，这些拆分模块在 1.7 目录中不存在

**风险等级：** 高（不处理无法得到正式的 1.7 构建）

**建议：**

1. `<TargetFramework>` 改为 `net10.0`，语言版本可继续保持 `12.0` 或提升到 `latest`。
2. 移除 `Microsoft.NETFramework.ReferenceAssemblies` 包。
3. 参考探针已验证可用的引用集合：
   - `Assembly-CSharp.dll`（游戏根目录，1.7）
   - `UnityStubs.dll`（游戏根目录）
   - `Waylith.dll`（游戏根目录）
   - `Waylith.UnityCompat.dll`（游戏根目录）
   - Harmony 1.7 的 `0Harmony.dll`（3.0.0-rc.2）
   - Fortified 1.7 的 `Fortified.dll`
4. 为 CI 可复现，建议把上述引用复制到仓库内 `Source/DMSNF/Libs/1.7/` 或按现有 `Libs/<PackageName>/` 规则放置；不要继续使用 `Libs/Unity/` 下 1.6 的拆分 Unity 模块。
5. `System`、`System.Core`、`System.Xml.Linq` 等框架引用在 net10.0 下可删除；保留也无害，但建议清理。

**探针证明：** 使用上述 6 个引用 + `net10.0` 编译全部主源码成功。

---

### P0-2 Release 构建的 18 个 nullable warning-as-error

**文件：** `Source/DMSNF/DMSNF.csproj` 第 17 行：
```xml
<TreatWarningsAsErrors Condition="'$(Configuration)' == 'Release'">true</TreatWarningsAsErrors>
```

**现状：** 当前 1.6/net48 Release 构建 0 warning；切到 1.7/net10.0 后，新增的 nullable 元数据触发 18 个 CS86xx warning，Release CI 会直接失败。

**风险等级：** 高（CI/发布流程阻塞）

**全部报错位置：**

| # | 文件:行 | 代码 | 建议 |
|---|---|---|---|
| 1 | `Retrofit/Core/ThingReferenceComparer.cs:20` | `bool Equals(Thing x, Thing y)` | 改为 `Equals(Thing? x, Thing? y)`；`GetHashCode(Thing? obj)` 一并核对 |
| 2 | 同上 | 同一行 x/y 两个 CS8767 | 同上 |
| 3 | `ColonialOffice/Shell/Dialog_DMSColonialOffice.cs:500` | `override bool Equals(object obj)` | 改为 `Equals(object? obj)` |
| 4 | `SpaceLaunch/LaunchPad/Building_DMSNFLaunchpadS.cs:22` | `FirstOrDefault()` 结果赋给非空局部变量 | 局部变量改为 `MapComponent_DMSNFLaunchBlastFX? fx`，再空判断 |
| 5 | `SpaceLaunch/LaunchPad/Building_DMSNFLaunchpadL.cs:19` | 同上 | 同上 |
| 6 | `SpaceLaunch/LaunchPad/RocketBoosterReturnUtility.cs:74`（已随 `NF-4` 删除，仅存历史） | `out ReturnSpec spec` | 改为 `out ReturnSpec? spec` 并调整空判断 |
| 7 | `ColonialOffice/Integration/CommsTargetsFilter.cs:47` | `string full = t.FullName` | 改为 `string? full` |
| 8 | `ColonialOffice/Integration/CommsTargetsFilter.cs:92` | `object hireable = ...GetValue(...)` | 改为 `object? hireable` |
| 9 | `ColonialOffice/Integration/VefColonialOfficeBridge.cs:65` | `FieldInfo hireablesField = ...` | 字段类型改可空 |
| 10 | `ColonialOffice/Integration/VefColonialOfficeBridge.cs:73` | `object h = list[i]` | 改 `object? h` |
| 11 | `ColonialOffice/Integration/VefColonialOfficeBridge.cs:110` | `object window = Activator.CreateInstance(...)` | 改 `object?` |
| 12 | `ColonialOffice/Integration/VefColonialOfficeBridge.cs:139` | `FieldInfo pawnsField = ...` | 改可空 |
| 13 | `ColonialOffice/Integration/VefColonialOfficeBridge.cs:153` | `object window = ...` | 改可空 |
| 14 | `ColonialOffice/Integration/VefColonialOfficeBridge.cs:182` | `FieldInfo pawnsField = ...` | 改可空 |
| 15 | `ColonialOffice/Pages/Page_QualificationNotice.cs:251` | `out List<CpcbConditionRow> rows` | 改可空 |
| 16 | `ColonialOffice/Support/ColonialOfficeMilitaryAidUtility.cs:36` | `out string defName` | 改 `out string? defName` |
| 17 | `ColonialOffice/Pages/Page_Cooperation.cs:382` | `FirstOrDefault()` 可能返回 null | 用 `!` 或重写空值分支 |
| 18 | `ColonialOffice/Shell/Dialog_DMSColonialOffice.cs:1034` | `out IColonialOfficePage page` | 改 `out IColonialOfficePage? page` |

**建议：** 优先真正修复以上可空性标注。若需要先让 Release 门禁通过，可临时加：
```xml
<WarningsNotAsErrors>CS8600;CS8601;CS8765;CS8767</WarningsNotAsErrors>
```
但这只是临时降级，不应作为最终方案。

---

### P0-3 About / LoadFolders / 打包脚本仍写死 1.6

**风险等级：** 高（版本识别错误；虽然 1.7 会 fallback 加载 1.6 文件夹，但会长期以“不兼容版本”运行）

**证据：**

- `About/About.xml:9`：`<li>1.6</li>`；`Player.log:330` 输出 `DMS.Submod.NewFrontier (incompatible version)`
- `LoadFolders.xml:3-18`：只有 `<v1.6>`，且所有 `<li>` 路径以 `1.6/` 开头
- `.github/workflows/release.yml:54`：`Copy-Item "1.6" $stage -Recurse`
- `tools/validate_config.py:33,88,90,156,158`：硬编码 `ROOT / "1.6"` 和错误信息 `1.6/Languages/...`
- `README.md:8`、`CONTRIBUTING.md:7-8,55`、`Source/DMSNF/README_build.md:20-23` 等文档仍写 1.6

**建议（只支持 1.7 的前提下）：**

1. `About.xml` 的 `supportedVersions` 改为 `<li>1.7</li>`。
2. 将内容目录 `1.6/` 重命名为 `1.7/`；`LoadFolders.xml` 根节点改为 `<v1.7>`，所有 `<li>` 改为 `1.7/...`。
3. 同步更新：
   - `.github/workflows/release.yml:54`
   - `tools/validate_config.py:33,88,90,156,158`
   - `README.md`、`CONTRIBUTING.md`、`Source/DMSNF/README_build.md`
   - 可顺手更新 `Retrofit_Compatibility_Whitelist.txt` 的版本头；它不是游戏加载文件，优先级低。
4. 运行 `python tools/validate_config.py` 确认 9 条 LoadFolders 路径和本地化路径全部存在。

> 如果为了减少文件移动风险，也可以保留目录名 `1.6`，只把 `LoadFolders.xml` 的版本节点改成 `v1.7`、`About` 改成 1.7，并让 `<li>` 继续指向 `1.6/...`；但目录名会长期误导维护者，不推荐作为最终状态。

---

### P0-4 提交版 `Assemblies/DMSNF.dll` 仍是 1.6/net48 产物

**文件：** `Assemblies/DMSNF.dll`（二进制；当前大小 587,264 bytes，PE32 .NET assembly）

**风险等级：** 高（不重建就不是真正的 1.7 交付；当前 DLL 依赖 1.6 的 `Assembly-CSharp`/UnityEngine 程序集身份）

**建议：**

1. 完成 P0-1 后，用 Release 构建生成 `net10.0` 的 `DMSNF.dll`。
2. 推荐通过 `tools/rebuild-dll.ps1` 复制到 `Assemblies/DMSNF.dll`，与现有 CI 保持一致。
3. `Assemblies/DMSNF.pdb` 已被 `.gitignore:8` 忽略，不需要提交；Debug 本地调试保留即可。
4. 同步更新 CI/本地门禁：
   - `.github/workflows/ci.yml:53-62` 的 committed-DLL 一致性检查
   - `tools/check-committed-dll.ps1`
   - `tools/verify-deterministic.ps1`
   - `tools/verify-all.ps1`
   这些脚本本身路径不用改，但必须用新的 net10.0 Release 构建产物更新期望 hash。

---

### P0-5 外部硬依赖 `Aoba.DeadManSwitch.Core` 只有 1.6

**风险等级：** 高（外部依赖阻塞；按指令只标记，不在本仓库修复）

本机已安装依赖的 `About.xml` 支持版本：

| PackageId | 安装版本支持 | 对 NewFrontier 的关系 |
|---|---|---|
| `AOBA.Framework`（Fortified） | 1.5 / 1.6 / **1.7** | 唯一已确认 1.7 可用的关键前置 |
| `Aoba.DeadManSwitch.Core` | 1.6 | **硬依赖**；`About/About.xml:22-24`；代码大量读取其 Def / 金钱 / 派系 / 支援内容 |
| `AOBA.USAC.Core` | 1.6 | `loadAfter` / 联动 |
| `Aoba.DeadManSwitch.Expedition` | 1.6 | `LoadFolders` 条件目录 |
| `Aoba.Fortress.Industrial` | 1.3-1.6 | `LoadFolders` 条件目录 |
| `Aoba.Fortress.Industrial.Citadel` | 1.3-1.6 | `LoadFolders` 条件目录 |
| `BreadMo.Cinders` | 1.5 / 1.6 | `LoadFolders` 条件目录 |
| `CETeam.CombatExtended` | 1.6 | 可选联动；CE 激活分支 |
| `VanillaExpanded.VFEProduction` | 1.4-1.6 | 条件目录 / 兼容补丁 |
| `VanillaExpanded.VFEPower` | 1.4-1.6 | 条件目录 / 兼容补丁 |

`oskarpotocki.vanillafactionsexpanded.core`（VEF Core）未在当前安装集中找到，无法验证 1.7 状态；代码对其类型和字段使用字符串反射。

**建议：** NewFrontier 完成自迁移后，必须在提供以下外部 1.7 版本后做运行时验收：
- DMS Core 1.7（硬依赖）
- Fortified 1.7（已有）
- 其余可选联动包按实际启用情况逐一验证；未支持 1.7 的包不应作为本仓库的修复目标。

---

## 3. P1 运行时风险与需 smoke test 的项

### P1-1 Harmony 3：PatchAll 单点失败 + 严格类型检查

**文件：**

- `Source/DMSNF/AutoFacilities/HarmonyPatches/AutoMiner.cs:14-18`：唯一一次 `harmony.PatchAll(Assembly.GetExecutingAssembly())`
- `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:16-60`：多个 manual `harmony.Patch`
- `Source/DMSNF/MechCharger/HarmonyPatches_MechCharger.cs:25-59`：manual `harmony.Patch`

**风险等级：** 中高（代码存在，但只有运行游戏才能确认每个 patch 都在 Harmony 3 下成功注册）

**已验证：**

- Harmony 3 的 `__instance` 允许声明为目标的**基类**；我们用独立探针在 Harmony 3.0.0-rc.2 上验证：
  - 基类 `TargetBase __instance` patch `TargetDerived.Foo()`：**成功**
  - 不相关类型 `Unrelated __instance`：抛 `ArgumentException`
- 因此 `WorkGiver __instance` patch `Fortified.WorkGiver_DoAutonomousBill` 等“基类/接口相关”写法不会因类型不相关而在 Harmony 3 下失败。
- 所有字符串/反射目标已核验存在（见 §5 附录）。
- `HarmonyPatch_QuestNode_Root_PollutionDump_ForceDmsAsker` 的 transpiler 在 1.7 `TestRunInt` / `RunInt` 中匹配到 `ldarg.0` + `call FindAsker`，IL 模式仍成立。

**仍需处理/验证：**

1. Harmony 3 中 `PatchAll` 遇到一个失败 patch class 会抛异常并中止后续所有 attribute patch。`AutoMiner` 之后只检查了 `CompDeepDrill.CanDrillNow`，但没有对 exception 做隔离/汇总。建议在 `AutoMiner` 外再跑一次运行期自检，或在迁移后确认所有 `[HarmonyPatch]` 类都能成功注册。
2. `Fortified` manual patch 使用 `AccessTools.Method` + null 判断，失败时会静默跳过（多数有 Log），但 `Patch_Fortified_DoAutonomousBill_RequireRetrofit.Prefix` 等声明 `WorkGiver __instance` 而目标是 `Fortified.WorkGiver_DoAutonomousBill`（派生类）。基类声明已验证可行，但必须在真实 Fortified 1.7 下加载验证。
3. 建议迁移后启动 `-quicktest`，在 `Player.log` 搜 `HarmonyException`、`InvalidProgramException`、`ArgumentException`、`[DMSNF]`。

---

### P1-2 UnityStubs 运行时实现覆盖

**风险等级：** 中（编译通过不等于行为完全一致）

C# 探针已证明项目引用的 Unity 类型/成员在 `UnityStubs.dll` 中存在，包括：

- `Texture2D`、`Material`、`Mesh`、`MeshPool`、`Graphics.DrawMesh`
- `Color`、`Vector3`、`Quaternion`、`Matrix4x4`、`Mathf`
- `GUI` / IMGUI 相关调用（项目没有直接用 `Graphics.Blit`、AssetBundle、`WWW`）
- 项目源码中**没有发现**：`NVorbis`、`RuntimeAudioClipLoader`、`Mono.*`、`System.Runtime.Remoting`、`UnityEngine.Jobs`、Burst、AssetBundle、自定义 Shader

**建议：** 迁移后用实际游戏画面验证发射台 ghost、尾焰、UI 图标、贴图加载。特别是 `Graphics.DrawMesh` 与 `SolidColorMaterials` 相关绘制路径的运行时行为。

---

### P1-3 XML / PatchOperations 运行时目标

**风险等级：** 中

已完成静态校验：

- `1.6/` 下 94 个 XML 都可被 `ElementTree` 解析。
- XML 中出现的 93 个类名引用都能在 1.7 `Assembly-CSharp` / `UnityStubs` 类型表中找到（`PatchOperationAdd`、`PatchOperationConditional`、`PatchOperationReplace`、`PatchOperationSequence`、`CompProperties_*`、`ThingClass` 等均存在）。
- 50 个 `DMSNF.*` / `DMS.NF.*` / `Fortified.*` 类引用都能在 1.7 探针 DLL / Fortified 1.7 中找到。
- 当前 `python tools/validate_config.py` 全部通过。

仍需运行期验证：

- 18 个 Patches 文件中的 `xpath` 目标 Def / 字段在 1.7 + DMS Core 1.7 合并 Def 数据后是否仍命中。尤其 `1.6/Mods/**/Patches/**` 依赖 CE、VFE、工业城塞、Cinders、DMS Expedition 的 Def；这些外部包目前只支持 1.6。
- 1.7 日志已出现过 Fortified 的 `Could not resolve cross-reference: No Verse.SoundDef named Recipe_Cooking`（`Player.log:253`），说明外部 Def 合并仍可能有跨模组引用噪声；NewFrontier 自身目前未看到 XML 加载错误。

---

### P1-4 VEF 反射兼容

**文件：**

- `Source/DMSNF/ColonialOffice/Integration/CommsTargetsFilter.cs:13-19`
- `Source/DMSNF/ColonialOffice/Integration/VefColonialOfficeBridge.cs:11-16,65,139,182`

**风险等级：** 中（外部依赖；未安装 VEF 1.7，无法核验）

代码通过字符串反射 `VEF.Planet.HireableSystemStaticInitialization.Hireables`、`HiringContractTracker.factionDef`、`HiringContractTracker.hireable`、`HiringContractTracker.pawns`。这些字段名和类型在 VEF 1.7 中可能变化。现有代码已有软失败路径（失败时不过滤/不打开对话框），不会直接崩，但功能会静默退化。

**建议：** 在 VEF 1.7 可用时用 `mcp__decompiler__*` 或 DecompilerServer 核验上述类型/字段；在此之前标记为外部风险。

---

## 4. P2 低风险 / 清理项

### P2-1 文档与工具中的 1.6 引用

- `README.md:8`：RimWorld 版本 1.6
- `CONTRIBUTING.md:7-8,55`：1.6 / net48 / `1.6/Languages`
- `Source/DMSNF/README_build.md:7-13,20-23,31-32,41-43`：旧 Libs 布局、1.6、`RimWorldWin64_Data/Managed/`、Unity 拆分模块说明
- `Source/DMSNF/Docs/**`、`Retrofit_Compatibility_Whitelist.txt` 中大量 1.6 路径/版本引用
- `CHANGELOG.md:42`：历史记录，不建议改；新增一条 1.7 迁移记录即可

这些不影响运行，但迁移完成后应统一更新，避免下一位维护者按 1.6 操作。

### P2-2 资源迁移：无需额外代码

- 未发现 `.shader`、`.assetbundle`、`.dds`、`Shaders/` 目录、`Assets.zip`
- `Textures/**` 都是 PNG；1.7 的贴图图集/BC 压缩/TextureCache 是引擎侧行为，PNG 可以继续使用
- 未发现 `Sounds/` 音频文件或已移除的 `NVorbis` / `RuntimeAudioClipLoader` 代码路径
- 因此不需要为 shader / AssetBundle 做迁移；只需在 1.7 下视觉验证

### P2-3 `Retrofit_Compatibility_Whitelist.txt`

该文件是离线兼容性白名单/资料，不是 `Defs`，当前不在 `LoadFolders.xml` 中作为加载目录显式列出，游戏不会把它当运行配置加载。它头部的 `RimWorld 版本：1.6` 与路径说明可更新为 1.7，但优先级低。

---

## 5. 附录：反射/字符串目标核验清单

以下目标均已用本机 1.7 `Assembly-CSharp`（DecompilerServer 上下文 `rw16`）或 Fortified 1.7 上下文 `fortlib` 核验存在，并确认签名/字段类型与代码一致。标注“外部”的项无法在本次环境完全验证。

| 代码位置 | 目标 | 1.7 核验结果 |
|---|---|---|
| `AutoFacilities/Comp_AutoMiner.cs:38,49` | `CompDeepDrill.lastUsedTick : int` | 存在，private int |
| `MechCharger/HarmonyPatches_MechCharger.cs:28,40,52` | `Building_MechCharger.Tick()` / `CanPawnChargeCurrently(Pawn)` / `wasteProduced : float` | 存在，签名匹配 |
| `RailAutomation/HarmonyPatches_RailDesignator.cs:19,51` | `DesignationDragger.startDragCell : IntVec3` / `Designator_Place.placingRot : Rot4` | 存在，private/protected |
| `RailAutomation/HarmonyPatches_RailCompatibility.cs:127,174` | `Bill.mechsOnly : bool` / `Pawn_NeedsTracker.pawn : Pawn` | 存在，private |
| `RailAutomation/HarmonyPatches_RailCompatibility.cs:159,257,289` | `Pawn_NeedsTracker.ShouldHaveNeed` / `SkillRequirement.PawnSatisfies` / `MechWorkUtility.AnyWorkMechCouldDo` | 存在，签名匹配 |
| `RailAutomation/JobDriver_DoStagedBill.cs:274,313` | `WorkGiver_DoBill.TryFindBestBillIngredientsInSet` | 存在，private static，参数列表和 Invoke 一致 |
| `SpaceLaunch/LaunchPad/CenteredFuelingPortUtil.cs:95` | `PlaceWorker_FuelingPort.FuelingPortCellMaterial : Material` | 存在，private static |
| `SpaceLaunch/LaunchPad/Patches/SkyfallerRocketTangentPatch.cs:19-22` | `Skyfaller.GetDrawPositionAndRotation(ref Vector3, ref float)` | 存在，protected virtual；IL/签名匹配 |
| `ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs:18-22` | `RoyalTitlePermitWorker_Targeted.caller/map/free/targetingParameters`；`RoyalTitlePermitWorker.AidDisabled_NewTemp` | 全部存在，签名匹配 |
| `ColonialOffice/Quest/HarmonyPatch_QuestNode_Root_PollutionDump_ForceDmsAsker.cs:19,85,101` | `QuestNode_Root_PollutionDump.FindAsker/TestRunInt/RunInt` | 存在；transpiler IL 中 `ldarg.0 + call FindAsker` 仍匹配 |
| `Retrofit/Harmony/HarmonyPatches_Retrofit.cs:28,34` | `Fortified.WorkGiver_DoAutonomousBill.JobOnThing/HasJobOnThing` | 存在，签名匹配 |
| `Retrofit/Harmony/HarmonyPatches_Retrofit.cs:65-66,76-77` | `CompAffectedByFacilities.CanLinkTo/IsValidFacilityForMe` | 存在，签名匹配 |
| `Retrofit/Harmony/HarmonyPatches_Retrofit.cs:99-101,120` | `Fortified.Building_WorkTableAutonomous.Tick/TickRare/Cancel/TickInterval` | 存在，签名匹配 |
| `Retrofit/Harmony/HarmonyPatches_Retrofit.cs:154,157` | `WorkGiver_Scanner.JobOnThing/HasJobOnThing` | 存在，签名匹配 |
| `Retrofit/Core/FortifiedBenchUtility.cs:57,119` | `Fortified.Building_WorkTableAutonomous.PlayEffecter()` | 存在，protected |
| `ColonialOffice/Integration/CommsTargetsFilter.cs:13-19` | VEF `HiringContractTracker.factionDef/hireable` | 外部，未验证 |
| `ColonialOffice/Integration/VefColonialOfficeBridge.cs:65,139,182` | VEF `Hireables` / `pawns` | 外部，未验证 |

---

## 6. 给下一个 Agent 的推荐执行顺序

1. **建立可复现的 1.7 引用**：更新 `DMSNF.csproj` 到 `net10.0`，放入/指向 1.7 `Assembly-CSharp.dll`、`UnityStubs.dll`、`Waylith.dll`、`Waylith.UnityCompat.dll`、Harmony 3.0.0-rc.2、Fortified 1.7；移除 net48 引用包。
2. **先让 Debug 和 Release 都通过**：修复 §2 P0-2 的 18 个 nullable warning；确认 Release 不再被 `TreatWarningsAsErrors` 拦下。
3. **切换版本/加载目录**：`About.xml` 1.7；`LoadFolders.xml` 的 `v1.6` -> `v1.7`；决定是否重命名 `1.6/` -> `1.7/`，并同步 `release.yml`、`validate_config.py`、README/CONTRIBUTING。
4. **重建并提交 `Assemblies/DMSNF.dll`**：运行 `tools/rebuild-dll.ps1`，然后跑 `tools/check-committed-dll.ps1`、`tools/verify-deterministic.ps1`。
5. **跑现有门禁**：`dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj`、`python tools/validate_config.py`，必要时跑 `tools/verify-all.ps1`。
6. **游戏内 smoke test**：确保已有 DMS Core 1.7（当前外部缺失）和 Fortified 1.7；启动时用 `-quicktest` 或隔离档案，检查：
   - `Player.log` 不再出现 `DMS.Submod.NewFrontier (incompatible version)`
   - 无 `HarmonyException` / `InvalidProgramException` / `ArgumentException`
   - `[DMSNF]` 日志无 patch 失败
   - 重点测试：AutoMiner、MechCharger、Retrofit/Fortified 工作台、RailAutomation、SpaceLaunch 发射台/重建、ColonialOffice 通讯与制作记录
7. **外部依赖验收**：在 DMS Core 1.7、CE/VFE/Fortress/Cinders/DMS Expedition 等 1.7 版本可用后，逐项验证可选联动；不要在本仓库修外部包。

---

## 7. 未决/未验证项汇总

- 原始参考文档指出 1.7 的 `LoadFolders` 没有 `v1.7` 时会回退到最高不高于当前版本的目录；因此当前 1.6 目录**理论上可被加载**，但这不能替代显式 `v1.7` 声明。
- 本次没有做完整游戏内运行测试；Harmony 3 的真实 patch 注册、UnityStubs 的真实渲染行为、XML xpath 的真实命中、外部 Mod 的运行时交互仍需 smoke test。
- `Source/DMSNF/Libs/**` 按指令未做内部扫描；但它们必须在迁移中被替换为 1.7 版本，否则 CI/本地无法构建。
- VEF 1.7、DMS Core 1.7、CE 1.7、VFE 1.7 等外部程序集当前机器上没有，无法核验其内部符号。

---

## 8. 关键复现命令

```powershell
# 1) 1.7 编译探针（参考路径）
cd D:\ModDev\NewFrontier-1.7-probe
dotnet build DMSNF17.csproj -v:minimal

# 2) Release warning-as-error 复现
dotnet build DMSNF17.csproj -c Release -p:TreatWarningsAsErrors=true -v:minimal
```

```powershell
# 3) 现有测试 / XML 校验（迁移副本中）
cd D:\ModDev\NewFrontier-1.7-adapt
dotnet test Source\DMSNF.Tests\DMSNF.Tests.csproj -c Debug -v:minimal
python tools\validate_config.py
```

```bash
# 4) 查看 1.7 启动日志中的版本识别
grep -n "DMS.Submod.NewFrontier" "/c/Users/12135/AppData/LocalLow/Ludeon Studios/RimWorld by Ludeon Studios/Logs/Player.log"
# 预期当前输出：- DMS.Submod.NewFrontier (incompatible version)
```

---

**报告结论：** NewFrontier 的 C# 逻辑和 XML 结构对 RimWorld 1.7 的 API/Def 兼容性较好，主要迁移成本在构建体系、Release nullable 门禁、版本/加载目录、提交 DLL 以及外部 DMS Core 等依赖的 1.7 可用性；没有发现必须重写的大型逻辑，也没有自定义 shader / AssetBundle 迁移负担。
