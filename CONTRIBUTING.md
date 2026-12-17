# Contributing to DMSNF

感谢你愿意为 DMSNF 贡献代码、翻译或文档。请阅读以下协作约定。

## 开发环境

- **RimWorld：** 1.7
- **.NET：** .NET 10（`net10.0`），使用 .NET SDK 10.0.302（由根目录 `global.json` 固定）
- **IDE：** Visual Studio 2022 / Rider / VS Code + C# Dev Kit 均可
- **依赖 DLL：** 统一放在 `Source/DMSNF/Libs/` 下，不依赖本机绝对路径

首次拉取后，请确认 `Source/DMSNF/Libs/` 中的依赖 DLL 完整：

- `Libs/0Harmony/0Harmony.dll`
- `Libs/Fortified/Fortified.dll`
- `Libs/RimWorld/Assembly-CSharp.dll`
- `Libs/UnityStubs/UnityStubs.dll`
- `Libs/Waylith/Waylith.dll`
- `Libs/Waylith/Waylith.UnityCompat.dll`

## 常用命令

```powershell
# 构建 Debug / Release
dotnet build Source/DMSNF/DMSNF.csproj -c Debug
dotnet build Source/DMSNF/DMSNF.csproj -c Release

# 重建并提交 DLL
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1

# 校验仓库 DLL 与本地构建一致
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1

# 或者一条龙（构建 → 部署 → 制品一致 → 单测 → 配置校验 → 格式）：
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1

# 校验确定性构建
powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1

# 校验 XML / DefOf / 翻译键
python tools/validate_config.py

# 运行纯逻辑单元测试
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj

# 校验测试项目格式
dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes
```

详细构建说明见 [Source/DMSNF/README_build.md](Source/DMSNF/README_build.md)。

## 代码风格

- 缩进使用 4 空格，不使用 Tab。
- 类型与成员命名使用 PascalCase，局部变量使用 camelCase。
- 公开 API 尽量添加 XML 文档注释或清晰注释。
- 新增翻译键时，必须同时维护 `1.7/Languages/ChineseSimplified/Keyed/` 与 `1.7/Languages/English/Keyed/`。
- 修改 Def/翻译/兼容 Patch 后，提交前运行 `python tools/validate_config.py`。

## 提交与 PR 流程

1. 从 `dev` 分支创建功能分支，命名建议：
   - `feat/xxx`
   - `fix/xxx`
   - `docs/xxx`
   - `chore/xxx`
2. 完成改动后本地执行：
   - `dotnet build Source/DMSNF/DMSNF.csproj -c Release`
   - `python tools/validate_config.py`
   - 若 DLL 需要更新，执行 `tools/rebuild-dll.ps1` 并提交新的 `Assemblies/DMSNF.dll`
3. 提交信息使用清晰的中文或英文描述，可引用 TODO 编号。
4. 推送后向 `dev` 发起 Pull Request；发布版本再合入 `main`。

## 注意事项

- 不要提交 `Assemblies/*.pdb`。
- 不要提交个人本地脚本（`tools/*.local.ps1` 已被忽略）。
- 不要直接修改 `Assemblies/DMSNF.dll`；应通过源码构建后由脚本生成。

发布前请参考 [Source/DMSNF/Docs/RELEASE.md](Source/DMSNF/Docs/RELEASE.md) 的检查清单。
