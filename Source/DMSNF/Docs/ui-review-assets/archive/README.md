# 归档说明（2026-11-20）

本目录存放**已被定稿取代**的设计资产，只为一件事：追溯"为什么最后是这样"。
**不要**把它们当作当前设计依据。

当前依据只有这四份：

| 文档 | 作用 |
|---|---|
| `ColonialOffice_UI_Baseline_Card_V1.md` V1.3 | 唯一结构基线（`I-xx / D-xx / P-xx / F-xx`） |
| `ColonialOffice_Cooperation_Nav_Draft_V1.md` | 导航骨架定稿：方案 C |
| `ColonialOffice_Cooperation_Support_Draft_V1.md` | 支援页版式、三态、四个频道 |
| `ColonialOffice_Industry_Handoff.md` §8 | 产业页版本谱系（作废原因逐版记录） |

---

## `ui-history-2026-11.zip` — 6.8 MB / 132 个文件

早期版本的 SVG 与 PNG。**不能重新生成**：生成器只输出当前版式（Home V10 / Industry V29），旧版的坐标代码已经不存在，所以这份 zip 是它们唯一的副本。

| 系列 | 文件数 | 版本范围 | 备注 |
|---|---|---|---|
| `Industry` | 66 | V12–V28 | V29 四态已入库，不在包内 |
| `Home` | 52 | V1–V9 + Clean / Default 早期稿 | V10 三态已入库，不在包内 |
| `Home_Layout_Proposal` | 10 | 四个更早的布局方案 | |
| `Development` | 4 | V11 / V11b | 已被产业概况页取代 |

**什么时候值得解压看**：需要知道"某一版到底长什么样"、或某个决定是被哪一版否掉的。`ColonialOffice_Industry_Handoff.md` §8 的版本表逐条引用了这些稿（V22 坐标全线不符、V23 行高未获批……），图在这里能对上号。

---

## `prototypes/` — 7 个文件

| 文件 | 说明 |
|---|---|
| `ColonialOffice_UI_Prototype.html` | 最早的交互原型 |
| `ColonialOffice_UI_Prototype_v2.html` | 第二版原型 |
| `ColonialOffice_UI_Reference_v3.html` ~ `v6.html` | 视觉参考的演进 |
| `ColonialOffice_UI_Reference_v3_Audit.md` | 对 V3 的审计，是"为什么不那么做"的证据 |

单文件 HTML，无外部依赖，浏览器直接打开。它们是**参考稿**，字号、颜色、布局都不符合基线卡，不要照抄。
