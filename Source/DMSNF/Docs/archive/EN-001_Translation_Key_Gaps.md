# EN-001 英文翻译补全清单（CR-T1）

> **归档说明**：本文为历史归档，非当前依据（2026-12-17 归档）。当前翻译一致性由 `tools/validate_config.py` 守护；当前维护文档见 [ColonialOffice.md](../ColonialOffice.md)。原 `1.6/` 路径已统一改为 `1.7/`。

> ✅ 已于 2026-08-17 补齐 16 键并写入 `1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml`。

历史跟踪项：TODO_ColonialOffice.md `EN-001`（P3/T3，已关闭）
源文件：1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml（665 键）
目标文件：1.7/Languages/English/Keyed/DMSNF_ColonialOffice.xml（665 键，已补齐）

> 规则：不自动生成翻译。人工填写右列「英文译文」后，将 `<li Key="...">...</li>` 追加到目标文件末尾，保持组注释风格一致。

## 分组一：配额发放消息（3 键）

| # | Key | 中文原文 | 英文译文（人工填写） |
|---|---|---|---|
| 1 | `DMSNF_ColonialOffice_Quota_Msg_CpcbFirstGrant` | 殖民舰队后勤部已授予 {0} 首次评定奖励：{1} 配额点数。 | The Colonial Fleet Logistics Department has awarded {0} a first-assessment bonus: {1} quota points. |
| 2 | `DMSNF_ColonialOffice_Quota_Msg_SeasonalPayout` | 殖民舰队后勤部已发放本季度配额点数：{0}（持证 {1} 档 × {2}）。 | The Colonial Fleet Logistics Department has distributed this quadrum's quota points: {0} (license tier {1} × {2}). |
| 3 | `DMSNF_ColonialOffice_Quota_Msg_SeasonalPayout_Dev` | 【开发者】已强制发放季度配额点数：{0}（持证 {1} 档 × {2}）。 | [DEV] Forced seasonal quota payout: {0} (license tier {1} × {2}). |

## 分组二：开局配额场景（2 键）

| # | Key | 中文原文 | 英文译文（人工填写） |
|---|---|---|---|
| 4 | `DMSNF_ColonialOffice_ScenPart_InitialQuota_Summary` | 殖民办公室初始配额点数 | Initial colonial office quota points |
| 5 | `DMSNF_ColonialOffice_ScenPart_InitialQuota_ListEntry` | 初始配额点数：{0} | Initial quota points: {0} |

## 分组三：定居点申报与附属管理 UI（11 键）

| # | Key | 中文原文 | 英文译文（人工填写） |
|---|---|---|---|
| 6 | `DMSNF_ColonialOffice_AuditBase_PrimaryLabel` | 主要定居点 | Primary settlement |
| 7 | `DMSNF_ColonialOffice_AuditBase_AnnexLabel` | 附属定居点 | Annex settlement |
| 8 | `DMSNF_ColonialOffice_AuditBase_PrimaryLine` | 主要定居点：{0} | Primary settlement: {0} |
| 9 | `DMSNF_ColonialOffice_AuditBase_SwitchPrimary` | 变更申报 ▼ | Change declaration ▼ |
| 10 | `DMSNF_ColonialOffice_AuditBase_SwitchPrimaryLink` | [ 变更申报 ] | [ Change declaration ] |
| 11 | `DMSNF_ColonialOffice_AuditBase_SwitchPrimary_Tip` | › 向舰队申报主要定居点变更。&#10;已获CPCB证照为派系全局资格，不受变更影响。 | › Declare a new primary settlement to the fleet.&#10;Existing CPCB credentials are faction-wide and unaffected by this change. |
| 12 | `DMSNF_ColonialOffice_AuditBase_AnnexSummary` | 附属定居点：{0} 张 | Annex settlements: {0} |
| 13 | `DMSNF_ColonialOffice_AuditBase_AnnexSummaryNone` | 附属定居点：未纳入 | Annex settlements: none |
| 14 | `DMSNF_ColonialOffice_AuditBase_ManageAnnex` | [ 管理 ] | [ Manage ] |
| 15 | `DMSNF_ColonialOffice_AuditBase_ManageAnnexHeader` | 管理附属定居点 | Manage annex settlements |
| 16 | `DMSNF_ColonialOffice_AuditBase_ManageAnnex_Tip` | › 勾选需合并纳入评定条件的附属定居点（如口袋图、地下室）。&#10;主要定居点在顶栏「变更申报」处进行变更申报。 | › Check settlements to include in qualification evaluation (for example pocket maps and basements).&#10;Change the primary settlement via "Change declaration" in the top bar. |

## 验收

完成全部 16 键英文填写并写入目标文件后，执行以下 PowerShell 命令，差值应为 0：

```powershell
$zh = [xml](Get-Content -Raw -Encoding UTF8 '1.7\Languages\ChineseSimplified\Keyed\DMSNF_ColonialOffice.xml');
$en = [xml](Get-Content -Raw -Encoding UTF8 '1.7\Languages\English\Keyed\DMSNF_ColonialOffice.xml');
$zhKeys = @($zh.LanguageData.ChildNodes | Where-Object { $_.NodeType -eq 'Element' } | ForEach-Object { $_.Name }).Count;
$enKeys = @($en.LanguageData.ChildNodes | Where-Object { $_.NodeType -eq 'Element' } | ForEach-Object { $_.Name }).Count;
Write-Host "差值: $($zhKeys - $enKeys)";  # 目标：0
```
