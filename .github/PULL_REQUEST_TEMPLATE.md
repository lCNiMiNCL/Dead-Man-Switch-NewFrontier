## 概述

请简要描述此 PR 的目的。

## 分支来源

- From branch: `...`
- Target branch: `main`（默认目标分支）
- [ ] 分支基于最新的 `origin/main` 创建或已同步
- [ ] 本 PR 只包含一个主题，没有混入无关功能、依赖更新或文档删除

## 变更内容

- 

## 关联 Issue / TODO

- 

## 合并同步与冲突处理

- [ ] 已执行 `git fetch origin`
- [ ] 已执行 `git merge origin/main`（如无需同步，请说明原因）
- [ ] 冲突已解决；如涉及 DLL、文档删除或自动合并文件，已按 `Source/DMSNF/Docs/Repository_Workflow.md` 处理
- [ ] 自动合并文件已人工检查：`CHANGELOG.md` 无重复/丢失段落，`DMSNF.Tests.csproj` 同时保留双方需要的 `PackageReference` / `Compile Include`
- [ ] 如涉及文档删除，PR 描述已记录 `git show origin/main:<path>` 检查结果，以及是否归档和最终删除决定

## 验证

- [ ] `dotnet build Source/DMSNF/DMSNF.csproj -c Release` 通过
- [ ] `python tools/validate_config.py` 通过
- [ ] `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -c Release` 通过；本机 testhost 父进程权限异常时可加 `-p:_MSTestEnableParentProcessQuery=false`
- [ ] 如修改 DLL，已运行 `tools/rebuild-dll.ps1` 并提交基于当前源码生成的新的 `Assemblies/DMSNF.dll`
- [ ] `powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1` 通过
- [ ] `git diff --check` 通过
- [ ] 未跟踪文件未误提交
- [ ] 自动合并文件已人工检查

## 备注

- 不执行 force-push；不合并未确认的分支，不删除分支或 worktree。
