# TODO - Biotech

## 内容有：

分子生化生产链：超净工作台、生化反应釜、培养皿/菌株/细胞培养、次代培养、产物获取。

> ⬜待办 🔵进行中 🟡待验证 ✅已完成 ⚪已废弃 ｜ 优先级 T0~T3（详见 [总表](../TODO.md)）

## 待验证

- 🟡 `BC-001`（T1）— 生化链消耗/产出数值调整，待玩家实测
  - 验收标准：研究对比消耗和产出，这个的拓展目标是体现现代分子生物学大规模制取产物的特点，前期科研、设备需求 + 中后期产量大消耗少。
  - 关联文件：`1.7/Defs/Things_item/DMSNF_Recipe.xml`

## 待办

- ⬜ `BC-002`（T2）— 联动烟烬等模组生产资源
  - 验收标准：联动烟烬等模组，生产例如无定形聚合物在内的可以通过细胞工程、发酵工程等生物学手段获取的资源。
  - 关联文件：`1.7/Defs/Things_item/DMSNF_Recipe.xml`
  - 备注：这个先放后面，不挡主线推进。

## 关联审查问题

详见 [CodeReview 分表](./archive/TODO_CodeReview.md)，属于 Biological 模块的条目：

- ✅ `CR-S3`（P1）— Biological.cs 类名 DMSBiological/DMSBiological_weaponization 不符合约定（仅历史；2026-08-02 重命名为 CompBiological/CompBiologicalWeaponization，同步 Base.xml:40）
- ✅ `CR-M13`（P2）— Biological.cs PostSpawnSetup Log.Message 未受 DevMode 限制（仅历史；2026-08-02 DevMode 门控）

> **2026-11-20**：`Biological.cs`（`CompBiological` / `CompBiologicalWeaponization`）、`Base.xml` 与整条毕兹毒气链已随 2026-11 清理批次（`NF-2`）删除（见[归档 CodeReview 分表](./archive/TODO_CodeReview.md)）。上两条记录只保留历史，不再对应现存代码。
