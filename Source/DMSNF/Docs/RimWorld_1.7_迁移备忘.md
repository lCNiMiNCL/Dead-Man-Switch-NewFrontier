# RimWorld 1.7 迁移备忘

> 脱敏摘要；原始评估报告已移出公开仓库。本文只保留长期有效的迁移经验，具体版本与流程以 [README_build.md](../README_build.md) 和 [CONTRIBUTING.md](../../../CONTRIBUTING.md) 为准。

## 目标框架与引用集合

- 项目目标框架为 `net10.0`；1.7 起不再使用拆分后的 `UnityEngine.*.dll`。
- 编译期引用集合：
  - 游戏根目录：`Assembly-CSharp.dll`、`UnityStubs.dll`、`Waylith.dll`、`Waylith.UnityCompat.dll`
  - Harmony 创意工坊模组（1.7）：`0Harmony.dll`
  - Fortified Features Framework（1.7）：`Fortified.dll`，仅作外部引用
- 游戏根目录的 4 个程序集必须来自同一游戏构建，更新时用 `tools/sync-libs.ps1` 一次性同步。
- 支持版本、内容目录（`1.7/`）、`LoadFolders.xml`、打包与校验脚本需一起切到 1.7；残留 1.6 会被游戏识别为不兼容版本。

## 参考 DLL 与外部 Fortified

- 参考 DLL 不随仓库分发，用 `tools/sync-libs.ps1` 从本机合法安装的 RimWorld 1.7 与 Harmony 创意工坊模组同步；目录布局与版本记录见 [README_build.md](../README_build.md) 与 [Libs/README.md](../Libs/README.md)。
- 绝不提交 `Libs/**/*.dll`、任意位置的 `Fortified.dll` 或 `Fortified.local.props`；不要用 `git add -f` 绕过。CI 的 `checks` job 会做对应守卫。
- Fortified 是外部前置、不内置：同步脚本只把本机路径写入被忽略的 `Fortified.local.props`，构建时外部引用；它不进入 `Libs`、Git 或发布包。

## Nullable 元数据与 Release 门禁

- 1.7 引用程序集带有更完整的 nullable 元数据，原本 0 warning 的代码在 `net10.0` 下会新增 CS86xx 可空性警告。
- 项目在 Release 下启用 `TreatWarningsAsErrors`，这些警告会直接变成错误。应修复真实的可空性标注（如 `Thing?`、`out string?`），不要把 `WarningsNotAsErrors` 当作长期方案。

## Harmony 3 与反射/补丁目标

- Harmony 3 中 `PatchAll` 遇到一个失败的 patch 类会抛异常并中止后续 attribute patch；迁移后要确认所有 `[HarmonyPatch]` 类都成功注册，并在 `Player.log` 中检查异常。
- Harmony 3 允许 `__instance` 声明为目标的基类；不相关类型仍会抛 `ArgumentException`。手工 `AccessTools.Method` patch 失败时可能只记录日志后跳过，需要在实机日志确认。
- 字符串/反射目标（字段、方法、transpiler IL 模式）以及 XML `PatchOperation` 的 xpath 目标无法靠编译期完全验证；即使核对过，也要在 1.7 合并 Def 数据后于运行期确认命中。

## 运行时验证

- UnityStubs / Waylith 编译通过不等于运行时行为一致：贴图、`Graphics.DrawMesh`、IMGUI、特效与蓝图 ghost 等需要进游戏验证。
- 建议启动后检查 `Player.log` 是否仍有版本不兼容、`HarmonyException`、`InvalidProgramException` 或 `[DMSNF]` 错误，并对主要系统做 smoke test。
- 静态核对与探针构建不能替代游戏内验证。

## 外部依赖

- 本模组自身完成迁移后，外部依赖仍需逐一确认 1.7 可用性：DMS Core（硬依赖）、Combat Extended、VFE Production/Power、Fortress Industrial/Citadel、Cinders、DMS Expedition 等。
- 外部包未支持 1.7 时，对应可选联动会不可用；不在本仓库内修复外部包，按实际启用情况验收。

## 资源层

- 项目资源只有 PNG（`Textures/**`），没有自定义 `.shader`、AssetBundle、`.dds` 等迁移负担；1.7 下可直接使用 PNG，视觉上做一遍确认即可。

## 相关文档

- 构建与依赖：[README_build.md](../README_build.md)
- 协作流程：[CONTRIBUTING.md](../../../CONTRIBUTING.md)
