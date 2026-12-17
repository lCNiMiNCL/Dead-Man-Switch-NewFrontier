## 概述

<!-- 简要说明此 PR 的目的；一个 PR 只做一个主题。 -->

## 关联 Issue / TODO

- 

## 分支来源

- From branch: `...`
- [ ] 目标分支为 `main`，分支基于最新 `origin/main`，且只包含单一主题

## 验证

- [ ] 涉及源码：已在本机运行 `tools/verify-all.ps1`（含 Release 构建、DLL 一致性、单测、配置校验、确定性构建；格式失败仅提示）或至少 `dotnet build Source/DMSNF/DMSNF.csproj -c Release`、`python tools/validate_config.py`、`dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -c Release` 通过（托管 `checks` 不编译模组源码）
- [ ] 涉及 DLL：已运行 `tools/rebuild-dll.ps1` 与 `tools/check-committed-dll.ps1`，并提交新生成的 `Assemblies/DMSNF.dll`
- [ ] 如涉及合并冲突或文档删除：已按 [CONTRIBUTING.md](../CONTRIBUTING.md) 处理（DLL 冲突、文档删除、自动合并文件复核）
- [ ] 未 force-push；未误提交未跟踪文件；未手动删除未确认的分支或 worktree（PR 合并后 GitHub 自动删除 head 分支）
