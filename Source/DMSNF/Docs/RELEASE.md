# DMSNF 发布检查清单

发布前按顺序执行以下检查。任何一步失败都不要发布。

## 1. 版本号一致性

- [ ] `About/About.xml` 的 `modVersion` 已更新
- [ ] `Source/DMSNF/Properties/AssemblyInfo.cs` 的 `AssemblyVersion` / `AssemblyFileVersion` 与 `About.xml` 一致（格式 `x.y.z.0`）
- [ ] `README.md` 中的当前版本已同步
- [ ] `CHANGELOG.md` 已包含当前版本标题

## 2. 本地构建与校验

```powershell
# 构建 Release（Release 下警告视为错误）
dotnet build Source/DMSNF/DMSNF.csproj -c Release

# 重建并提交 DLL
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1

# 校验仓库 DLL 与本地 Release 构建一致
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1

# 校验确定性构建
powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1

# 校验 XML / DefOf / 翻译键 / LoadFolders
python tools/validate_config.py

# 运行单元测试
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj
```

## 3. 格式化门禁

```powershell
dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes
```

## 4. CI

- [ ] 推送后 GitHub Actions 全部通过
- [ ] Release 构建无警告
- [ ] committed DLL 校验通过
- [ ] 单元测试全部通过
- [ ] XML / 翻译校验通过

## 5. 发布

- [ ] 合并到 `main`
- [ ] 在 GitHub 创建 tag（例如 `v0.4.0`；以 `About.xml` 的 `modVersion` 为准）
- [ ] release workflow 自动构建并上传 mod 压缩包
