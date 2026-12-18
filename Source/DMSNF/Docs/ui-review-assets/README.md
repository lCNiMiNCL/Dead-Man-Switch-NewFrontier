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

## 约束

- 本目录资产不参与 `DMSNF.csproj` 编译、不写入发布包（发布包清单不含 `Source/DMSNF/Docs`）。
- 新增评审资产时请放入对应当前/归档分组，并同步更新本索引；不要把评审图当作运行时贴图引用。
- 面向历史清理时，先确认引用（`git grep <文件名>`）再移动或删除。
