# 编译期参考 DLL 目录

本目录下的 DLL **不入库、不再分发**。它们由 `tools/sync-libs.ps1` 从本机合法安装的 RimWorld 1.7 与 Harmony 创意工坊模组复制而来，目录结构与 `DMSNF.csproj` 的 `<HintPath>` 保持一致。期望的版本与 SHA256 以 [`tools/rimworld-baseline.json`](../../../tools/rimworld-baseline.json) 为唯一事实来源；同步脚本只有在全部依赖匹配基线时才会写入本目录，可用 `tools/sync-libs.ps1 -VerifyOnly` 做只读预检。

```powershell
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1
```

**Fortified Features Framework 不在此目录中，也不随仓库分发。** 它是外部 mod 前提：`tools/sync-libs.ps1` 只定位本机已安装的 AOBA.Framework，并把 DLL 路径写入被 `.gitignore` 忽略的 `Source/DMSNF/Fortified.local.props`；`DMSNF.csproj` 从该本机路径外部引用 Fortified.dll，不会复制它，也不会有 `Libs/Fortified` 目录进入 Git 或发布包。

来源与许可证状态（更新于 2026-12-18）：

| 文件 | 来源 | 许可证 / 再分发状态 |
| --- | --- | --- |
| `0Harmony/0Harmony.dll` | Harmony 创意工坊模组 2009463077，`1.7/Assemblies/` | MIT，允许再分发（仍不入库） |
| `RimWorld/Assembly-CSharp.dll` | RimWorld 1.7 游戏根目录 | Ludeon Studios 专有，RimWorld EULA 禁止再分发 |
| `UnityStubs/UnityStubs.dll` | RimWorld 1.7 游戏根目录 | 随游戏发行，受 RimWorld EULA 限制，不可再分发 |
| `Waylith/Waylith.dll`、`Waylith/Waylith.UnityCompat.dll` | RimWorld 1.7 游戏根目录 | 随游戏发行，受 RimWorld EULA 限制，不可再分发 |

详见 [README_build.md](../README_build.md#1-依赖-dll-放置规则) 与 [CONTRIBUTING.md](../../../CONTRIBUTING.md)。
