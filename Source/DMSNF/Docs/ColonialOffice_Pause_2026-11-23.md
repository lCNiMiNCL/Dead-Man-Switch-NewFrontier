# 暂停记录：Colonial Office UI 重构

> **状态：⏸ 暂停（2026-11-23 起）**
> 分支：`feat/colonial-office-ui-rework`（**未合并 `origin/main`**，暂停期间不要合并）
> 暂停时 HEAD：`ba25a50`（迁移后对应 `3051bf4`）；原暂停基线：`origin/main` @ `df6efc7`（2026-11-16）；2026-12-18 迁移后基线：`origin/main` @ `e61c590`
> 恢复入口：本文 §5「恢复条件」→ §6「恢复步骤」

---

## 1. 为什么停

首页主视觉（hero 图）卡在「三艘航天器」的工程合理性上：连续多轮生成都能过构图与明度，但**四片正十字散热器、三舰不同型号、右上角无标志**这三条反复不过。视觉基调未定会让页面反复返工，因此 UI 整体暂停，转做 DMSNF 其他模块；其余 UI 工作已落到分支上，可随时接回。

## 2. 暂停时已落地（在分支上，未合并）

| 提交 | 内容 |
|---|---|
| `d696576`（原 `b3c8253`） | 主页 `Page_Home`、壳层 `Dialog/Section/UIUtility`、新增 `Page_IndustryOverview.cs`；`Assemblies/DMSNF.dll` 已用 `tools/rebuild-dll.ps1` 重建并与 Build 校验一致 |
| `8e84478`（原 `c0311be`） | 规格文档 8 份更新、11 份新增设计文档、评审资产同步 |
| `3051bf4`（原 `ba25a50`） | 补入 `Textures/UI/ColonialOffice/HomeMainVisual_v4.png`——`ColonialOfficeUIUtility.TryLoadHomeMainVisual()` 硬引用该路径，此前**从未入库**，全新克隆会缺图 |

验证状态：`dotnet build -c Release` 0 错 0 警；`check-committed-dll.ps1` 通过（hash `7832E275…`）；`git diff --check` 干净。

## 3. 未完成：首页主视觉（下次开工第一件事）

**目标**：Seedream 5.5，整幅图生图，中文提示词，2:1 出 4 张挑 1。

只修三点：
1. **散热器**：每舰四片，正十字「+」——正上、正下、正左、正右，共四片。不要六片、八片、星形、环形；**不是斜的「X」**。
2. **三舰不同型号**：主舰短粗（长宽比约 2.5:1、尾部六喷口）；后舰细长（约 6:1、两喷口、带外露桁架）；远舰更小更淡。此前三艘是同一型号等比复制，不过验收。
3. **右上角无任何标志**（含徽记，不只是字标）。

**能直接用的素材与参数**（都在仓库外归档里，见 §4）：
- 参考图：`ref_clean_2to1_2048x1024.png`——已抹掉 New Frontier 徽记与字标，严格 2048×1024；徽记必须**先抹再喂**，0.6 强度下 i2i 会原样继承 logo。
- 强度 **0.72**：低于 0.68 时船体会退回参考图那种「贴体板条」语汇，十字散热器就出不来。
- **画幅必须在平台参数里锁 2:1**。提示词写「2:1」无效：实测输入 2.005:1，输出仍是 2.334:1。
- 提示词要把散热器写成「从短支柱向外伸出、与船体表面留出可见空隙、不贴船身、不沿船身纵向铺」，否则模型照抄参考图的板条。
- 落位：2:1 原图裁到 **1916×1024（右裁 132px）**，再压到 **1016×543**。左侧 45% 叠 44px 标题与 16px 正文，右侧 200px 导航栏在图外。

**上一轮判废依据**：`qa_annotated.png`（红框＝残留徽记，蓝框＝三舰同构），量测记录显示 3128×1340＝2.334:1、左 45% 亮度 58.4 vs 右 55% 45.7。

## 4. 断点资产（仓库外，勿删）

归档目录：`D:\PJ\新边疆\_pause_2026-11-23\`

| 内容 | 说明 |
|---|---|
| `_scratch\hero_qa\ref_clean_2to1_2048x1024.png` | 干净参考图，主视觉重出时唯一应喂进去的图 |
| `_scratch\hero_qa\qa_annotated.png` | 上一轮判废标注 |
| `_scratch\hero_qa\ship_*_2x.png`、`logo_2x.png` | 三舰与徽记的放大裁切 |
| `_scratch\hero_qa\qa.py`、`qa2.py` | 画幅/亮度/裁切量测脚本，可复用 |
| `Hero_Tone_*.png`、`Hero_Reference_Test.png`、`Line_Probe.png`、`Badge_Check.png`、`Cut_Compare.png`、`Header_Zoom.png` | 早期调色与探针图 |
| `_probe_blend.py`、`_waibibabo_uncompressed.blend` | 临时脚本与 Blender 工程 |
| `HomeMainVisual_v6.png` / `HomeMainVisual_v7.png` | 未入库的主视觉候选，代码未引用，仅存档 |

## 5. 恢复条件（缺一不可）

- [ ] 主视觉终稿过 5 条验收（散热器 4 片正十字 / 三舰舰艏全朝左下 / 主舰短粗后舰细长 / 左 45% 平坦且更亮且右上角干净 / 2:1 冷灰无字）
- [ ] 终稿落位 1016×543 并在实机首页确认不被标题、正文、导航压住
- [ ] `tools/check-committed-dll.ps1` 通过
- [ ] `ColonialOffice_UI_Rework_TODO.md` 中 ⏸ 项逐条重新确认优先级
- [ ] 分支已 `git merge origin/main` 且 CI 绿

## 6. 恢复步骤

```powershell
git switch feat/colonial-office-ui-rework
git fetch origin
git merge origin/main
git status --short          # 确认只剩未跟踪的评审资产
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1   # 游戏必须关闭
```

确认 §5 全部满足后，再开 PR 到 `main`；PR 描述里写明外部归档位置 `D:\PJ\新边疆\_pause_2026-11-23\`（仓库手册 §4.2 要求）。

## 7. 已知债务与风险

1. **约 180 张 `Docs/ui-review-assets/` 下的评审资产仍未跟踪**（旧稿与中间稿）。暂停期间未删除、未忽略、未提交——下次处理时按仓库手册 §6 三类分治，不要 `git add -A`。
2. **本机 `git fetch` 凭据失效**（`schannel: SEC_E_NO_CREDENTIALS`）。本次暂停的快照提交因此**可能未推送成功**，恢复前先在 Git Credential Manager 里重新登录并 `git push`。
3. **三个 worktree 共享同一份 Git 元数据**（`D:/ModDev/NewFrontier-rel/.git`）；`NewFrontier-rel` 当前停在 detached HEAD `ebc5d81`。暂停期间不要在其中做 `rebase`、`force-push`、`prune`。
4. **Git 元数据在工作区之外**，在本机沙箱下 `git add`/`commit` 需要超出 workspace 的写权限，否则报 `index.lock: Permission denied`（不是 NTFS 权限问题，ACL 本身允许写）。
5. 新增的 `Page_IndustryOverview.cs` 在暂停前才首次入库；它已参与编译，但尚未实机验收。
