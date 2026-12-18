# ColonialOffice UI 评审资产索引与审计记录

> 审计日期：2026-12-18（迁移后分支）。本目录只存放设计评审资产，不参与运行时加载或构建。

## 分类

| 分类 | 路径 | 数量 / 大小（工作树） | 用途与处理 |
|---|---|---|---|
| 当前设计评审资产 | `cooperation-nav/`、`home-layout/`、`swiss-design/` | 19 + 20 + 3 个文件 | 对应定稿的导航、主页/产业与瑞士风格评审图；保留作当前设计对照 |
| 已作废历史资产 | `archive/prototypes/`（7 个文件）与 `archive/ui-history-2026-11.zip` | 7 + 1 个文件 | 作废原型与历史版本图；**不是当前设计依据**，仅为追溯版本演进保留，详见 `archive/README.md` |

## `archive/ui-history-2026-11.zip` 审计结果

- 132 个条目，全部为 `png`（66）与 `svg`（66），无其他扩展名、无可执行文件；解压总大小约 8.36 MB。
- 与 `archive/README.md` 的描述一致：旧版 V1–V28 / V1–V9 版式的唯一副本，生成器无法重新产出。
- 引用位置：`ColonialOffice_Cooperation_Handoff_Next.md` 的“历史稿归档”行、`ColonialOffice_Industry_Handoff.md` §8 的版本表与 `archive/README.md`。
- 结论：**保留在 `archive/`**（当前分支文档将其明确标为历史归档，不当作当前设计依据）；若后续迁移到外部归档，必须同步更新上述引用，否则版本追溯链会断。

## 原型 HTML 审计结果

- `archive/prototypes/` 下的 6 个 HTML 与 1 个 Audit 文档为单文件参考稿，未发现外部链接依赖；仅作历史参考，不得照抄其字号/颜色/布局。

## 评审图生成器字体依赖（2026-12-19 结论）

- `cooperation-nav/build_cooperation_nav_draft.py` 与 `home-layout/build_industry_draft.py` 使用 Pillow 生成离线评审 PNG/SVG，当前硬编码字体路径 `C:\Windows\Fonts\msyh.ttc`；这些脚本与评审资产不参与 `DMSNF.csproj` 编译、CI 构建或游戏运行时。
- 游戏内文本使用 RimWorld 的 `GameFont`（`Verse.Text` 加载游戏字体资源）；DMSNF 不加载 `msyh.ttc`，也不内嵌字体文件。
- 迁移改进项 I-10 中的字体路径项按**可选的工具健壮性改进**处理：不纳入 RimWorld 1.7 适配必做项，也不纳入验收/回归项。
- **方案 A（2026-12-19）**：保留两个脚本现有的硬编码路径，不做防御性改进，不新增环境变量或字体文件支持；如未来需要在其他机器/环境重新生成评审图，再单独评估。

## 约束

- 本目录资产不参与 `DMSNF.csproj` 编译、不写入发布包（发布包清单不含 `Source/DMSNF/Docs`）。
- 新增评审资产时请放入对应当前/归档分组，并同步更新本索引；不要把评审图当作运行时贴图引用。
- 面向历史清理时，先确认引用（`git grep <文件名>`）再移动或删除。
