# 首页门面落地记录 · 2026-11-21（骨架 V2）

> 依据：`ui-review-assets/home-portal/Plan_N_Final.png`（布局，不含主视觉）+ `HomeMainVisual_v4.png`（主视觉）+ 基线卡 V1.9
> 结论：**主页按 Plan_N_Final 重排并已在代码里落地**；外壳由「96px 身份条 + 40px 导航 + 24px 底栏」改为「68px 页眉即导航 + 543px 主面板，无底栏」。

---

## 1. 落地了什么

| 文件 | 改动 |
|---|---|
| `Shell/ColonialOfficeSection.cs` | 新增 `Development`（产业概况）。追加在末尾，不打乱既有枚举值 |
| `Shell/ColonialOfficeUIUtility.cs` | **色板迁移 V2.1 → V1.6**（卡与代码此前不同值）；新增 `SpecMarker #3C424C`、`SpecTextBody`、`TryLoadHomeMainVisual()` |
| `Shell/Dialog_DMSColonialOffice.cs` | 骨架 V2；页眉改为导航本体；删身份条 / 旧主导航 / 底栏；新增合作事务二级导航行；面板底色改 `SpecPanelBg` |
| `Pages/Page_Home.cs` | 新增门面 `DrawPortal` / `DrawPortalRail` / `DrawAboutOverlay`；旧滚动门面暂留（下一步删） |
| `Pages/Page_IndustryOverview.cs` | **新增**产业概况骨架页（标题 + 空状态 + 基地范围入口） |
| `Textures/UI/ColonialOffice/HomeMainVisual_v4.png` | 主视觉运行时贴图（1016×543，由 2032×1086 原图 LANCZOS 派生） |
| `Languages/{ChineseSimplified,English}/Keyed/DMSNF_ColonialOffice.xml` | 新增 7 键；URL 栏三键去掉 `◂/⌂/✕` 前缀并把「主页」改为「返回主页」 |
| `Docs/ui-review-assets/home-portal/build_home_portal_final.py` | 落地稿生成器：出 PNG/SVG/report，带 `[check]` 自检 |

### 1.1 几何（生成器打印值 = 代码常量）

```
URL      24–44   (20)      文本基线 39，左 36，右端 1239；只有 y=44 下边线
gap      8
页眉     52–120  (68)      面板底 #191C21；导航 26px，基线 95
                           竖条 4×36 @ y68（中心 86 = 文字行盒中心）
                           文字 x 64 / 168 / 324；文字↔分隔等距 24
                           页眉下缘分割线 y=119，SpecMarker
主面板   120–663 (543)     主视觉 32,120,1016×543；x=1048 竖线 52→662，贯穿页眉
                           主视觉只画左/下两条 SpecMarker 收口（上、右由上述两条线承担）
底栏     无                663–696 为画布留白
右栏     1048–1248 (200)   三入口 26px 右对齐 1206；4×36 刻度 @ x1212
                           顶端 148 / 348 / 548（等距 200）
压字     标题基线 210 / 欢迎基线 235，左 48
```

## 2. 与 Plan 的三处差异（都是有意为之）

| # | 差异 | 原因 |
|---|---|---|
| 1 | 主导航等距 24（Plan：分隔前 32、后 12；文字 64 / 164 / 312 → 现 64 / 168 / 324） | Plan 的间距不对称，且原生成器把第二分隔条画在固定 x、文字按流式推进，实际呈 32 / 49 不均。改为等距后**随语言与字号自适应**，不再依赖字面宽度 |
| 2 | 右栏第二项在 `y=348`（Plan 344） | Plan 的 196 / 204 不等距，按首末项取 200 等距归一 |
| 3 | 主视觉只画左/下收口，上边与右边由结构线承担 | Plan 是不含主视觉的空槽，只能看到 `x=1048` 一条边；主视觉规范要求「必须有边框或蒙版保护」，故补线、**不做羽化**。三处各画一次，避免相邻 1px 叠成 2px |

### 2.1 第二轮修订（按用户标注）

| # | 问题 | 落值 |
|---|---|---|
| 1 | 红线处要分割线（色表灰） | 页眉下缘 `y=119`、主视觉右缘 `x=1048`（52→662 贯穿页眉）统一用 `SpecMarker #3C424C`（对面板 ΔL\* 3.4，肉眼可辨又不抢主视觉） |
| 2 | 导航底部不齐、间距不一 | 竖条 y 64→**68**（中心 82→86，与 26px 文字行盒同中心）；间距改**等距 24**，删掉固定 x 的分隔条坐标 |
| 3 | 侧栏位置 | 沿用用户标注：文本右缘 **1206**、刻度 **1212**（距面板右缘 42 / 36，原来贴着 1248 只有 9px） |
| 4 | 改名 | `Home_RailDuty`：联系值班官 → **联系接线员**（EN：Contact Operator） |

## 3. 主视觉的实际测量（重要）

`HomeMainVisual_v4.png` 按现行判据（ΔL\* 12–16、1px 收口、不做羽化）**合格**：

| 项 | 实测 | 判据 |
|---|---|---|
| 对面板 ΔL\* | **+14.09** | 12–16 ✓ |
| 压字区 ΔL\* / std | **+1.09 / 0.0011** | ≤2 / ≤0.004 ✓ |
| 冷蓝占比 / 暖点 | 99.6% / 215px（全在 x>400） | ≥85% / ≤3% 且不出现在压字区 ✓ |

但 `HomeMainVisual_v4.report.json` 里那张判据表**不是 v4 的**：它写着「峰值 0.9729 pass」「暖点存在 215px pass」「ΔL\* +13.2 pass」——`Brief_v4 §2` 的对应条款是「最亮 ≤0.22」「暖色带 = 0%」「ΔL\* ≤5.5」。**报告用的是 v3 判据**，等于这张图从未按 v4 条款验过。
现行判据改成 ΔL\* 12–16（图承担「意象」而非氛围底）后，矛盾自然消解，图可用；**但那份 report 应重出或作废**，否则下一个人会拿它当 v4 的验收记录。

## 4. 已知尚未做完

1. **`Page_Home` 旧门面代码未删**：`DrawLandingScrollable / DrawShowcase / DrawConsultCards / DrawConsultCardIcon*` 及其常量已无调用点，但仍在文件里（约 400 行）。删除属纯清理，风险低，建议下一轮单独提交。
2. **产业概况只有骨架**：五类生产方面、全派系能力状态、SpaceProject 路线均未实装。本期只保证主入口可点通、基地范围入口不丢。
3. **合作事务二级导航行占 48px**：五个业务页的内容矩形由 543 变为 495。本机无 RimWorld，未做真机溢出验证，**上机后重点看物资配给与支援页**。
4. **跑马灯已停用**：`DrawFooterMarquee` 与 `ColonialOfficeMarqueeText` 保留未删（新闻数据仍在维护），底栏不再绘制。
5. **`Page_Home` 的 About 覆盖层是新写的**（旧的内联展开带蓝图底、十字角标、污渍块，属 F-06/07/08，未沿用）。

## 5. 验收

```powershell
# 1) 生成落地稿（PNG + SVG + report，自检必须「通过」）
cd Source\DMSNF\Docs\ui-review-assets\home-portal
python build_home_portal_final.py

# 2) 编译（须 0 警告 0 错误）
cd D:\ModDev\NewFrontier-dev
dotnet build Source\DMSNF\DMSNF.csproj -v m
```

本轮结果：生成器 `[check] 通过`（字号 [11,14,26]、色值 8 个、冷青 0、主视觉 ΔL\* +14.09、压字区 ΔL\* +1.09）；`dotnet build` 0/0。

真机验收仍未做（本机无 RimWorld 运行环境），游戏内 1280×720 截图仍是最终判据。
