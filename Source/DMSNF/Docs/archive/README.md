# 历史归档与外部参考

本目录保存**历史归档**或**外部参考**文档，仅用于追溯设计决策与历史记录，**不是当前实现依据**，不再随代码同步维护。当前实现与待办请以主文档为准：

| 文件 | 原用途 | 归档原因 | 当前替代 / 说明 |
| --- | --- | --- | --- |
| [RailAutomation_Introduction.md](RailAutomation_Introduction.md) | Rail 轨道自动化设计介绍 | 内容已并入主文档 | [RailAutomation.md](../RailAutomation.md) |
| [RailAutomation_CodeReview.md](RailAutomation_CodeReview.md) | Rail 接手时的全量代码审查 | 审查已闭环，基线/路径过期 | [RailAutomation.md](../RailAutomation.md) |
| [TODO_CodeReview.md](TODO_CodeReview.md) | 2026 年全量代码审查（63 条已全部闭环） | 历史审查档案，0 待办 | 当前待办见 [TODO.md](../../TODO.md) |
| [DeepDrill_Retrofit_Design.md](DeepDrill_Retrofit_Design.md) | 改良型深钻井 Retrofit 方案 | 方案已撤销、参考实现已删除 | [TODO_Retrofit.md](../TODO_Retrofit.md) |
| [DMSNF_Rocket_Archived_Designs.md](DMSNF_Rocket_Archived_Designs.md) | 旧火箭视觉/参数备份 | 非当前实现 | [TransportPod,Shuttle,DMSNF_Rockets机制与实现.md](../TransportPod,Shuttle,DMSNF_Rockets机制与实现.md) |
| [DMSE巡航导弹Missile机制参考.md](DMSE巡航导弹Missile机制参考.md) | 外部模组机制参考 | 外部参考、当前无实现 | — |
| [Odyssey地标与DMSAC世界站点机制.md](Odyssey地标与DMSAC世界站点机制.md) | 世界地标/站点机制研究 | 外部参考、当前无实现 | — |
| [EN-001_Translation_Key_Gaps.md](EN-001_Translation_Key_Gaps.md) | 英文翻译键补全清单（已完成） | 任务已关闭 | 翻译一致性由 `tools/validate_config.py` 校验 |

约定：

- 归档/外部参考文档只保留历史事实，不再更新；如需援引当前设计，请改读主文档或链接到主文档对应章节。
- 归档文档中的旧分支名、旧提交哈希、旧路径均属于当时的历史背景；本仓库的干净历史不包含这些对象。
- 外部参考文档的参考源（第三方模组/DLC 源码或文档）不在本仓库内，内容可能随外部版本过期。
