# DMSNF 空天计划中文文案更新规划（2026-12-20）

> **历史版本：本文件为初版问题排查/规划，已被 `DMSNF_SpaceProject_Copy_Update_Plan_v2_2026-12-21.md` 取代。执行请以 v2 的最终文案清单为准。**

**状态：仅规划，尚未改动任何现有文案。**

## 0. 依据、目标与结论

- 依据工作簿：`C:/Users/12135/Downloads/DMSNF_SpaceProject_Copy_v1_2026-11-29.xlsx`（SHA-256 `771A1BC4B86A99E33CC40616E1B1762BC650C7E3730A3633FEB54F19DEE68B73`，812,048 字节，主表有 81 条新文案）。
- 目标仓库：`D:/ModDev/NewFrontier-public`，分支 `feat/space-project-research`，基线提交 `ca1671c37de5e9c70492b9b15650c2b2d4e68664`。
- 实机加载位置：`D:/Steam/steamapps/common/RimWorld/Mods/The-Deadman-s-Switch-New-Frontier`，它是 `D:/ModDev/NewFrontier-public` 的 junction（目录联接）；因此改当前工作区等于改实机已交付文案，需重启游戏才重新读取语言/Def XML。
- **基线校验结果：144/144 原中文与当前仓库逐字一致（含 14 条 AerospaceActivityDef）。** 不存在无法对应到现有文案的主表条目。
- **变更性质：0 新增、0 删除、75 修改、6 无变更、2 待补文案、60 可润色未填、1 勿动。** 41 条“暂不处理”不入本轮。
- **关键结论：** 75 条修改中，59 条可按表执行（其中 13 条建议确认）；16 条存在内容/格式阻塞；另有 2 条需重写但为空、2 条无变化但违反直引号红线，需先答复。
- **版本风险：** 仓库内同名 xlsx 是空表版（0 条新文案），Downloads 版是已填写版（81 条）；两者 SHA-256 不同。本规划以 Downloads 版为准，需你确认。

## 一、总览

### 1.1 工作簿结构（7 个工作表，无隐藏表、无合并单元格）

| 工作表 | 规模 | 作用 | 与本次更新的关系 |
|---|---|---|---|
| README | 44 行（数据区） | 填写说明、红线、文字风格、工作表说明、预览图说明 | 不是文案记录；导出日期 2026-11-29 |
| 主表 | 144 条（第 2–145 行） | 16 列，一行一个 key/字段 | 本轮更新的全部 144 条 |
| 预览图 | 308 行（图片/说明区） | S1–S10 界面示意图；图里是「现在的样子」 | 仅用于判断溢出，不是更新目标 |
| 术语表 | 14 条术语 | 中文固定词、英文对照、说明 | 固定词表，红线优先级高 |
| 待确认 | 0 条（仅表头） | 作者提问与答复 | 没有历史问答 |
| 变更记录 | 1 条 | 2026-11-29 / DMSNF / 导出版 v1 / 影响 144 行 | 说基线 commit 见 README，但 README 无具体 commit |
| 暂不处理 | 41 条 | 当前用不到：无引用 Keyed、纯格式、活动描述 | 本轮不改、不删 |

### 1.2 主表 16 个字段的含义

| 字段 | 含义 | 本轮观察 |
|---|---|---|
| ID | 行标识：TAB/RES/KEY/ACT/BLD/RCP + 字段后缀 | 例子：RES-01.label、KEY-064 |
| 处理方式 | 需重写 / 可润色 / 勿动 | 需重写 79；可润色 64；勿动 1 |
| 预览图 | S1–S10 界面示意图编号 | 仅参考，不是文案数据 |
| 字数上限 | 该位置允许的字数上限 | 本轮 6 条新文案超限 |
| key | Keyed 键，或 Def 字段的 defName.field 形式 | Keyed 直接对应标签；Def 行不是中文 DefInjected 键 |
| 原文（当前中文） | 表格作为基线的现行中文 | 已核对：144/144 与当前仓库一致 |
| 新文案 | 目标中文；为空=未提供 | 81 条有值；63 条为空 |
| 语境 | 该文案出现的位置/约束/红线提示 | KEY-028、KEY-064、KEY-065、KEY-072 有明确约束 |
| 疑问 | 作者疑问，当前全空 | 无历史答复 |
| 状态 | 填写状态；当前 144 行全为「待写」 | 尚未标记已写/合入 |
| 显示位置 | 界面/窗口/工作台/信件位置 | 共 10 类显示位置 |
| 现有英文 | 当前英文；表内说明本批不填 | 本轮不动英文 |
| 类型 | Keyed / ResearchTabDef / ResearchProjectDef / AerospaceActivityDef / ThingDef / RecipeDef | 决定中文存储位置 |
| defName | Def 标识；Keyed 行为空 |  |
| 字段 | label / description / generalTitle / generalDescription；Keyed 行为空 |  |
| 已合入 | 合入状态；当前全空 | 没有已合入记录 |

### 1.3 覆盖范围、类型与对应关系

- 主表 144 条，按类型：Keyed 77、ResearchProjectDef 26、AerospaceActivityDef 14、ResearchTabDef 3、ThingDef 18、RecipeDef 6。
- 行 ID 前缀与类型对应：`TAB`→页签；`RES`→研究项目；`KEY`→Keyed；`ACT`→活动；`BLD`→建筑；`RCP`→配方。
- **中文现状位置：** Keyed 在 `1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml`；Def 类型的中文内联在各 Def XML 的 `label`/`description`/`generalTitle`/`generalDescription`。英文在 `1.7/Languages/English/DefInjected/...` 与 `English/Keyed/...`，本轮不改英文。
- **映射提醒：** 表中 Def 行的 `key` 是 `defName.field` 形式，用来定位，不要把它当成中文 DefInjected 键；中文现状直接在各 Def XML 的内联字段里改。Research/Activity/Tab 的英文在 `English/DefInjected`；ThingDef/RecipeDef 中部分行有对应英文、部分行的「现有英文」为空（如 BLD-03~09、RCP-*），但都不影响本轮只改中文。
- **ID 复用警告：** 主表与「暂不处理」工作表复用同一套 KEY 编号但指向不同 key（例如 KEY-007 在主表是 `DMSNF_EngineTestStand_Meta`，在暂不处理是 `DMSNF_AerospaceProgram_Hint`）。执行与回滚必须以 `key` / `defName+字段` 定位，禁止用 ID 唯一定位；跨表比较时先查 key。

| 类型 | 行数 | 中文现状文件 | 目标文件数 |
|---|---|---|---|
| Keyed | 77 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 1 |
| ResearchProjectDef | 26 | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 1 |
| AerospaceActivityDef | 14 | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 1 |
| ResearchTabDef | 3 | 1.7/Defs/Research/SpaceProject/DMSNF_ResearchTabs.xml | 1 |
| ThingDef | 18 | 1.7/Defs/Things_buildings/SpaceProject/（EngineTesting 3 个 + LaunchComplex 4 个 XML） | 7 |
| RecipeDef | 6 | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml | 1 |
| 合计 | 144 | 12 个文件 | 12 |

本轮将触碰的 12 个文件：
1. `1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml`
2. `1.7/Defs/Research/SpaceProject/DMSNF_ResearchTabs.xml`
3. `1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml`
4. `1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml`
5. `1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml`
6. `1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_TestStandConsole.xml`
7. `1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineWreck.xml`
8. `1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml`
9. `1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml`
10. `1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml`
11. `1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_MassDriver.xml`
12. `1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml`


### 1.4 界面预览覆盖（S1–S10）

| 预览编号 | 显示位置 | 行数 |
|---|---|---|
| S1 | 研究页 · 空天计划页签（未选中项目） | 3 |
| S2 | 研究页 · 项目详情 | 26 |
| S3 | 研究页 · 航天门槛未满足 | 5 |
| S4 | 火箭试车台 · 选择试车类型 | 6 |
| S5 | 火箭试车台 · 设定工质/加注 | 14 |
| S6 | 火箭试车台 · 试车中与操纵台 | 18 |
| S7 | 空天计划窗口 · 发射台 | 31 |
| S8 | 建造菜单/详情卡片 | 18 |
| S9 | 工作台 · 载荷配方 | 6 |
| S10 | 信件与顶部提示 | 17 |

### 1.5 基线核对与变更总览

- 处理方式分布：需重写 79、可润色 64、勿动 1。
- 新文案有值 81 条；为空 63 条。新文案有值中：与原中文不同 75 条，相同 6 条。
- 当前计划写入 59 条（46 条直接执行 + 13 条建议确认）；其余 85 条暂不写入（16 条修改阻塞、2 条缺文案、6 条无变更、60 条可润色未填、1 条勿动）。
- 执行状态分布：可执行 46、可执行（建议确认）13、阻塞：内容/格式待改 16、阻塞：缺文案 2、无变更 4、无变更（红线待确认）2、不修改 60、保护 1。

| 变更判定 | 数量 | 含义 | 本轮是否写入 |
|---|---|---|---|
| 新增 | 0 | 表中没有新 key / 新 Def 字段 | 否 |
| 修改 | 75 | 新文案有值且与原文不同 | 是，其中 16 条先阻塞确认 |
| 无变更 | 6 | 新文案有值但与原文相同 | 否（需确认其中 2 条红线行） |
| 待补文案 | 2 | 处理方式=需重写但新文案为空 | 否，需补写 |
| 不修改 | 60 | 处理方式=可润色但新文案为空 | 否，保持现状 |
| 勿动 | 1 | 含全角空格 U+3000，保护不动 | 否 |
| 删除 | 0 | 表中没有删除指令；暂不处理 41 条不删 | 否 |

### 1.6 技术路线对比（落盘方式）

| 维度 | 路线 A：直接改现有内联中文 + Keyed | 路线 B：新建中文 DefInjected 覆盖 |
|---|---|---|
| 改动形态 | 直接改现有中文：Keyed 改 DMSNF_General.xml；Def 改各 Def XML 的 label/description/generalTitle/generalDescription | 新建 ChineseSimplified/DefInjected 覆盖文件，把中文从 Def XML 移到语言层 |
| 涉及文件 | 12 个（11 个 Def XML + 1 个 Keyed XML） | 12 个现有文件 + 至少 5 个新 DefInjected 文件（5 种 Def 类型） |
| 复杂度 | 低：按 key/defName 定位，现有结构不变 | 中：新增文件、类型目录、覆盖键与加载顺序 |
| 可维护性 | 中：中文分散在内联 Def 与 Keyed；但这是当前既定结构 | 高：中英文同构，翻译集中；但内联文本仍在，形成双源 |
| 性能 | 无影响 | 无影响 |
| 迁移成本 | 低：本轮可直接执行 | 中高：需要先决定内联文本与 DefInjected 的主从关系，并补全中文语言层 |
| 团队门槛 | 低：会改 XML 即可 | 中：需理解 DefInjected 命名空间、文件布局与覆盖规则 |
| 主要风险 | 误改同名字段/全局替换；XML 转义与换行/空格破坏 | 覆盖顺序、重复键、语言层与内联文本不一致 |
| 结论 | 推荐本轮采用 | 不作为本轮方案；可作为后续本地化重构单独立项 |

> 推荐 A。理由：当前项目已采用“Def XML 内联中文为默认、English DefInjected 覆盖”的既定结构；本轮是文案更新，不是本地化架构迁移。B 会引入双源与加载顺序风险，收益只在长期集中管理，应另开重构单。

### 1.7 执行批次、范围与优先级

| 批次 | 优先级 | 范围 | 覆盖行数 | 实际改动 | 涉及文件 | 前置条件 |
|---|---|---|---|---|---|---|
| B0 | P0 | 确认问题 + 基线冻结 | 144 | 0 | 12 个文件备份/分支/标签 | Q1–Q15 中涉及阻塞项答复；确认目标目录 |
| B1 | P1 | Keyed 界面消息、提示与信件（DMSNF_General.xml） | 77 | 13 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 先处理 Q2、Q4–Q9、Q11、Q15 中 Keyed 项 |
| B2 | P1 | 页签/研究项目/活动标签（ResearchTabDef、ResearchProjectDef、AerospaceActivityDef 的 label/generalTitle） | 29 | 27 | DMSNF_ResearchTabs.xml / DMSNF_SpaceResearchProjects.xml / DMSNF_AerospaceActivities.xml | 先处理 Q2、Q3、Q10、Q12 中标签项 |
| B3 | P2 | 建筑与配方标签（ThingDef、RecipeDef 的 label） | 12 | 9 | 7 个 ThingDef XML + DMSNF_SpacePayloadRecipes.xml | 先处理 Q3、Q4、Q9、Q12 中建筑/配方项 |
| B4 | P3 | 说明文（generalDescription 与 description） | 26 | 26 | 同上（说明文字段） | 先处理 Q3、Q15 中说明文项 |
| B5 | P0 | 全量一致性校验 + 实机验证 | 144 | 0 | 全部 12 个文件 | B1–B4 完成 |

批次说明：B1–B4 按字段类别切分，四批合计恰好覆盖 144 行且互不重叠（B1 77 + B2 29 + B3 12 + B4 26）。每个批次只写“变更判定=修改且可执行”的行；阻塞行在获得答复前保持原样；“可执行（建议确认）”行按表执行，但若你对建议有异议请先回复，未回复则视为按表执行。建议每个批次一个 commit，便于逐批回滚。


### 1.8 执行步骤（确认后）

1. **B0 门禁**：回答第 3 节阻塞问题；确认以 Downloads 版工作簿为准；确认目标工作区；记录 `git rev-parse HEAD`；备份 12 个目标文件；建新分支（建议 `feat/space-copy-2026-12-20`，是否直接在当前分支提交由你决定）。
2. **生成执行清单**：以本规划附带的 CSV 为唯一输入，逐行带 `ID/key/目标文件/是否写入/执行文案（当前计划）`；阻塞项获得答复后先更新该列再执行；对每条做定位唯一性检查，禁止全局替换。
3. **B1 Keyed**：只改 `DMSNF_General.xml` 的 13 个变更键，先跑 XML 解析 + Keyed 键集合 + 占位符检查；提交。
4. **B2 标签**：改 `DMSNF_ResearchTabs.xml`、`DMSNF_SpaceResearchProjects.xml`、`DMSNF_AerospaceActivities.xml` 中的 label/generalTitle；检查只有目标 defName 的行变化；提交。
5. **B3 建筑/配方标签**：改 7 个 ThingDef XML 与 `DMSNF_SpacePayloadRecipes.xml` 的 label；提交。
6. **B4 说明文**：改 generalDescription/description；核对 `\n\n` 与空格；提交。
7. **B5 验证与交付**：按 1.9 全量校验；实机重启后看 S1–S10；记录前后哈希；确认后再推送。


### 1.9 校验一致性的检查方法

- **清单往返回读（主校验）**：重新解析 12 个 XML；对 144 行逐条解析出最终中文，与 CSV 的“执行文案（当前计划）”逐字比较（阻塞项答复后先更新该列；未写入行应保持原文）。要求：144/144 一致；无缺失、无重复、无多余改动。
- **XML 结构校验**：`python tools/validate_config.py` 必须通过（XML 合法、Keyed 键集合一致、DefInjected 引用存在、Translate 键存在）。
- **占位符校验**：对比每条修改前后的 `{0}`/`{1}`/`{2}` 数量与顺序；重点验证 KEY-064+KEY-065 的拼接结果、KEY-072 的 `{0}`/`{1}` 拼接结果。
- **红线校验**：禁止 `& < >`；不得出现英文直引号；`\n` 只作为两个字符保留（TAB-01.generalDescription 保留 `\n\n`）；KEY-007 全角空格 U+3000 不变；新文案字数不得超过对应行的字数上限（以作者确认的最终文本为准）。
- **英文回归**：比较更新前后 `1.7/Languages/English/` 下相关文件的哈希，确认 0 改动；`1.7/Defs` 中只有目标 `<label>`/`<description>`/`<generalTitle>`/`<generalDescription>` 文本变化，不新增/删除 defName。
- **差异审阅**：`git diff --stat` 应只显示 12 个文件；逐 hunk 检查没有同类文本被误替换、换行符保持 CRLF、无 BOM 变化。
- **实机验收**：重启游戏后检查 S1–S10 对应界面，重点看 6 条超限文本、KEY-028 tooltip、KEY-064/065 信件、KEY-066/067/068 失败信件、KEY-072 事故信件、BLD-08/09 名称。
- **构建/测试**：本轮仅改 XML，不需要重新编译 DLL；若走发布流程，游戏关闭状态下再跑 `tools/verify-all.ps1`。


### 1.10 回滚方式与风险

- **回滚粒度**：批次 commit；单行回滚用 CSV 的“原中文”反向写回。B0 备份目录保留 12 个原文件，紧急情况直接覆盖回滚。
- **实机回滚**：XML 在游戏启动时读取；回滚文件后必须重启游戏。文案更新不影响存档结构、defName 或机制数据，不需要读档迁移。
- **主要风险**：①误用空表或错误版本（Downloads vs 仓库版）；②同名字符串全局替换（如“空天计划”“火灾”）会误伤其他键；③XML 特殊字符/引号/换行/空格破坏；④超限文案导致 UI 溢出；⑤在实机 junction 上直接改文件，其他正在运行的游戏实例不会热重载，必须重启；⑥本轮不更新英文，中文新语义与英文旧文本会短期不一致。
- **禁止**：在阻塞项未确认前用“合理猜测”补写空白文案；不要执行“暂不处理”或“勿动”行；不要动英文文件。


## 二、逐条变更对照

判定口径：主表全部 144 条均有现存文案对应，0 新增、0 删除。下面按“修改 / 无变更 / 待补 / 不修改 / 勿动”给出全部 144 条；逐条包含原文、新文案、字数与执行状态。

### 2.1 修改（75 条）

| ID | key / defName.字段 | 目标文件 | 原文（当前中文） | 新文案 | 上限/字数 | 执行状态 | 备注/疑点 |
|---|---|---|---|---|---|---|---|
| TAB-01.generalTitle | DMSNF_AerospaceProgramTab.generalTitle | 1.7/Defs/Research/SpaceProject/DMSNF_ResearchTabs.xml | 新边疆 · 空天计划 | 空天计划 | 20/4 | 可执行 |  |
| TAB-01.generalDescription | DMSNF_AerospaceProgramTab.generalDescription | 1.7/Defs/Research/SpaceProject/DMSNF_ResearchTabs.xml | 从大气层试验飞行器到轨道基础设施，再到深空作业。\n\n发动机试车在火箭试车台进行，由研究员执行；飞行任务由 PFL/原版飞行事件记录。 | 亚轨道载人航天器与轨道居住设施，深空探测器作业。\n\n发动机试车在火箭试车台由研究员执行测试；飞行任务由 PFL/原版飞行事件记录。 | 80/67 | 可执行 |  |
| RES-01.label | DMSNF_ASP_AtmosphericTestFlight.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 大气层试验飞行器 | 试验有翼航天器 | 12/7 | 可执行 |  |
| RES-01.desc | DMSNF_ASP_AtmosphericTestFlight.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 第一代可回收试验飞行器：把发动机、结构和控制律放进同一台机器里跑一遍，确认它能起飞、能回来。 | 可重复使用的有翼航天器:相较于大部可回收火箭来说拥有着更大的运力和便携性。 | 70/37 | 可执行（建议确认） | 英文冒号；「大部可回收火箭」「便携性」用词建议确认。 |
| RES-02.label | DMSNF_ASP_RocketPropulsion.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 火箭推进 | 发射工位与发射复合系统 | 12/11 | 阻塞：内容/格式待改 | 语义冲突：研究项由「火箭推进」改名「发射工位与发射复合系统」，但描述仍是化学推进、语境是该研究解锁火箭试车台。 |
| RES-02.desc | DMSNF_ASP_RocketPropulsion.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 化学火箭的燃烧室、喷管与推进剂体系。是所有后续运载方案的基础。 | 由推进剂，燃烧室与喷管构成的化学推进系统。是运载火箭的动力部分。 | 70/32 | 可执行 |  |
| RES-03.label | DMSNF_ASP_SuborbitalSounding.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 亚轨道探空技术 | 亚轨道飞行系统 | 12/7 | 可执行 |  |
| RES-03.desc | DMSNF_ASP_SuborbitalSounding.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 把载荷送到大气层外再落回，验证弹道、分离与回收流程。 | 亚轨道技术验证与回收试验，将载荷送入卡门线，用于测试各项子系统。 | 70/32 | 可执行 |  |
| RES-04.desc | DMSNF_ASP_OrbitalLaunch.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 真正入轨：级间分离、入轨精度与整流罩抛离。 | 有效载荷精确入轨控制，将载荷送入卡门线在外空间执行各项科学实验。 | 70/32 | 可执行（建议确认） | 「送入卡门线在外空间执行…」语法与轨道语义建议确认。 |
| RES-05.label | DMSNF_ASP_ReentryThermalProtection.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 大气再入与热防护 | 再入气动控制系统与热防护系统 | 12/14 | 阻塞：内容/格式待改 | 14 字 > 上限 12。 |
| RES-05.desc | DMSNF_ASP_ReentryThermalProtection.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 再入走廊、烧蚀层与热结构。没有它，入轨只是一张单程票。 | 大气再入是航天器返航必要的一环。热防护系统由热隔离层和热保护层组成。 | 70/34 | 可执行 |  |
| RES-06.label | DMSNF_ASP_SatellitePlatform.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 卫星平台 | 通用卫星平台 | 12/6 | 可执行 |  |
| RES-06.desc | DMSNF_ASP_SatellitePlatform.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 标准化星体平台：姿控、供电、热控与载荷接口。 | 卫星平台通常根据任务安装子系统，定制化的平台架构支撑起了海量的数据流传。 | 70/36 | 可执行（建议确认） | 「数据流传」疑为「数据流转」。 |
| RES-07.label | DMSNF_ASP_OrbitalCommsNavigation.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 通信导航 | 通导一体化星座 | 12/7 | 可执行 |  |
| RES-07.desc | DMSNF_ASP_OrbitalCommsNavigation.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 星间链路与导航星座，让地面知道自己在哪、卫星知道自己在哪。 | 该卫星不仅为全球提供全天候的天基宽带通信，更通过低轨导航增强定位。 | 70/33 | 可执行（建议确认） | 研究对象是星座，文案用「该卫星」；建议确认。 |
| RES-08.label | DMSNF_ASP_OrbitalSensingScience.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 感知科学 | 遥感卫星星座 | 12/6 | 可执行 |  |
| RES-08.desc | DMSNF_ASP_OrbitalSensingScience.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 在轨观测平台与遥感数据处理。 | 由多颗不同轨道，不同配置的遥感卫星与地面接收中心组成的庞大网络体系。 | 70/34 | 可执行 |  |
| RES-09.label | DMSNF_ASP_OrbitalLogisticsHabitation.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 物流居住 | 近地轨道人居基础设施 | 12/10 | 可执行 |  |
| RES-09.desc | DMSNF_ASP_OrbitalLogisticsHabitation.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 长期在轨的人与货：补给、居住舱与轮换。 | 由在轨居住舱和环境控制与生命保障系统组成，同时包含各项任务的子系统。 | 70/34 | 可执行 |  |
| RES-10.label | DMSNF_ASP_ElectricPropulsion.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 电推进技术 | 离子电推进系统 | 12/7 | 可执行 |  |
| RES-10.desc | DMSNF_ASP_ElectricPropulsion.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 高比冲电推进，慢但省，深空任务的必需品。 | 离子推进系统是与化学推进完全不同的技术路线，主要面向深空作业和轨道基础设施建设。 | 70/40 | 可执行 |  |
| RES-11.label | DMSNF_ASP_HeavyLiftOrbitalAssembly.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 重型运载与轨道组装 | 超重型运载与空间在轨组装 | 12/12 | 可执行 |  |
| RES-11.desc | DMSNF_ASP_HeavyLiftOrbitalAssembly.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 把上百吨的东西送上轨道，并在轨道上把它拼起来。 | 超重型火箭负责将百吨级巨型模块突破大气层送进预定轨道，而在轨组装系统则将不同模块拼接为庞大且复杂的作业节点。 | 70/54 | 可执行 |  |
| RES-12.label | DMSNF_ASP_NuclearThermalPropulsion.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 热核推进 | 热核推进技术 | 12/6 | 可执行 |  |
| RES-12.desc | DMSNF_ASP_NuclearThermalPropulsion.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 把反应堆塞进发动机。效率极高，代价写在另一份文件里。 | 一种用核裂变热能替换化学能的推进方式，提供了化学推进无法企及的高比冲和电推进无法企及的大推力。 | 70/47 | 可执行 |  |
| RES-13.label | DMSNF_ASP_DeepSpaceOperations.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 深空作业 | 深空作业体系 | 12/6 | 可执行 |  |
| RES-13.desc | DMSNF_ASP_DeepSpaceOperations.description | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 离开行星圈之后的长期任务：导航、维生、通信延迟与返航窗口。 | 由不同的技术体系所构建起在地外空间执行不同类别任务，是正式迈向深空的第一步。 | 70/38 | 可执行（建议确认） | 长句语法不完整（「由不同的技术体系所构建起在…」）。 |
| ACT-02.label | DMSNF_Activity_ChemicalEngineTest.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 化学发动机试车 | 全系统热试车 | 14/6 | 可执行（建议确认） | 新标签省略「化学」，与 ACT-08/ACT-11 的三种试车命名不平行；建议确认。 |
| ACT-08.label | DMSNF_Activity_ElectricPropulsionTest.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 电推进试车 | 电推进系统地面试车 | 14/9 | 可执行 |  |
| ACT-11.label | DMSNF_Activity_NuclearThermalEngineTest.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 热核发动机试车 | 热核全系统地面热试车 | 14/10 | 可执行 |  |
| KEY-028 | DMSNF_AerospaceConsole_UnlinkGizmoDesc | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 断开与当前试车台的连接。若正在试车，本次试车判定失败、燃料不退。 | 试车进入主级工况，发动机正在运行时请勿断开连接，在热试车中断开连接可能会导致发动机失控。 | 40/44 | 阻塞：内容/格式待改 | 44 字 > 上限 40；未表达语境要求的「正在试车时断开=本次失败、燃料不退」。 |
| KEY-040 | DMSNF_AerospaceConsole_StartTestDesc | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 在已加注的试车台上点火。 | 在已准备的试车台进行热试车。 | 24/14 | 可执行 |  |
| ACT-01.label | DMSNF_Activity_AtmosphericFlightTest.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 大气层试飞 | 大气层内飞行试验技术 | 14/10 | 可执行 |  |
| ACT-03.label | DMSNF_Activity_SoundingRocketLaunch.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 探空火箭试射 | 探空火箭飞行试验技术 | 14/10 | 可执行 |  |
| ACT-04.label | DMSNF_Activity_OrbitalInsertionDeployment.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 入轨与部署试验 | 轨道注入与部署试验技术 | 14/11 | 可执行 |  |
| ACT-05.label | DMSNF_Activity_OrbitalPayloadCalibration.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 在轨载荷标定试验 | 在轨定标与真实性检验技术 | 14/12 | 可执行 |  |
| ACT-06.label | DMSNF_Activity_ReentryThermalProtectionTest.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 大气再入与热防护试验 | 再入气动热力学与热防护系统验证技术 | 14/17 | 阻塞：内容/格式待改 | 17 字 > 上限 14。 |
| ACT-07.label | DMSNF_Activity_RendezvousDocking.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 交会对接试验 | 空间交会与对接技术 | 14/9 | 可执行 |  |
| ACT-09.label | DMSNF_Activity_HeavyLift.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 重型发射 | 大载荷轨道注入发射技术 | 14/11 | 可执行 |  |
| ACT-10.label | DMSNF_Activity_OrbitalAssembly.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 轨道组装试验 | 空间模块在轨组装验证技术 | 14/12 | 可执行 |  |
| ACT-12.label | DMSNF_Activity_DeepSpaceMission.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 深空任务试验 | 深空探测器综合系统验证技术 | 14/13 | 可执行 |  |
| ACT-13.label | DMSNF_Activity_RoutineSpaceOperation.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 常规航天任务 | 航天业务化运行 | 14/7 | 可执行 |  |
| ACT-14.label | DMSNF_Activity_ShuttleFlight.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 穿梭机飞行 | 航天器大气层飞行段与在轨运行段  | 14/16 | 阻塞：内容/格式待改 | 16 字 > 上限 14；新文案末尾有空格。 |
| KEY-046 | DMSNF_AerospaceProgram_WaitingPfl | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 等待 PFL 发射事件 | 等待 PFL 发射事件中 | 20/12 | 可执行（建议确认） | 「等待…中」是否保留「中」建议确认。 |
| KEY-056 | DMSNF_AerospaceProgram_Roofed | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 台体上方有屋顶，无法点火 | 受限空间无法点火试车 | 20/10 | 可执行 |  |
| BLD-01.label | DMSNF_EngineTestStand.label | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml | 火箭试车台 | 露天式发动机试车台 | 12/9 | 阻塞：内容/格式待改 | 术语冲突：术语表锁定「火箭试车台」；表内 KEY-006 等仍用旧名。 |
| BLD-01.desc | DMSNF_EngineTestStand.description | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml | 一座用于发动机静态点火的试车台：混凝土基座、钢制承力架与中央试车工位。研究员可在此完成化学、电推进与热核发动机试车。 | 用于发动机热试车的试车台：研究员在这可以完成化学推进，离子电推进与热核发动机热试车不同的发动机工作。 | 90/50 | 可执行（建议确认） | 语句成分不顺（「完成…不同的发动机工作」）。 |
| BLD-02.label | DMSNF_TestStandConsole.label | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_TestStandConsole.xml | 试车控制台 | 试车测控控制台 | 12/7 | 阻塞：内容/格式待改 | 术语冲突：术语表锁定「试车控制台」；表内 KEY-053 等仍用旧名。 |
| BLD-02.desc | DMSNF_TestStandConsole.description | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_TestStandConsole.xml | 火箭试车台的远程操作台。研究员在这里监控试车数据、推进试验进度；点火后的高温与浓烟全在试车台那边，人不必靠近。 | 由多项子系统组成，负责监控发动机的各项详细数据；研究员在这便可执行点火与关机。 | 90/39 | 可执行 |  |
| BLD-03.label | DMSNF_EngineWreck.label | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineWreck.xml | 发动机残骸 | 热毁伤部件残骸 | 12/7 | 可执行 |  |
| BLD-03.desc | DMSNF_EngineWreck.description | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineWreck.xml | 脱落的发动机摔在地面上留下的残骸，拆开能捡回一点钢渣，顺便清出地面。 | 脱落的发动机从试车台上飞出摔在地面，回收也许能从中获得点钢渣？ | 90/31 | 可执行 |  |
| BLD-04.label | DMSNF_LaunchpadS.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml | 小型发射台 | 轻型运载发射工位 | 12/8 | 可执行（建议确认） | 改名为「轻型运载发射工位」，defName 与语境仍称「小型发射台」；建议确认。 |
| BLD-04.desc | DMSNF_LaunchpadS.description | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml | 一个基础的火箭发射台，配备简易燃料储罐与小型导流槽，可容纳1000单位化合燃料。仅能发射运输仓或常规运载火箭。 | 轻型发射工位没有高耸的固定勤务塔，多采用简易桁架结构或牵制释放装置，可发射运输舱或常规运载火箭。 | 90/48 | 可执行 |  |
| BLD-05.label | DMSNF_LaunchpadL.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml | 大型发射台 | 超重型运载发射工位 | 12/9 | 可执行（建议确认） | 改名为「超重型运载发射工位」，defName 与语境仍称「大型发射台」；建议确认。 |
| BLD-05.desc | DMSNF_LaunchpadL.description | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml | 一座航天发射综合体，包含一座综合辅助塔、大型导流槽与地下燃料库，可容纳3000单位化合燃料。 | 超重型发射工位是复杂且庞大的发射复合，拥有更丰富的加注系统与地下双面导流槽，同时还有大型综合辅助塔。 | 90/50 | 可执行 |  |
| BLD-06.label | DMSNF_Control_Terminal.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml | 轨道设施控制终端 | 在轨综合指挥控制终端 | 12/10 | 可执行 |  |
| BLD-06.desc | DMSNF_Control_Terminal.description | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml | 轨道设施控制终端。 | 依托综合电子系统与指令与数据处理系统 ，监控着多项子系统数据以及与来访飞船进行交会对接的授权。 | 90/47 | 可执行（建议确认） | 逗号前有多余空格（「系统 ，」）。 |
| BLD-07.desc | DMSNF_MassDriver.description | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_MassDriver.xml | 一座巨大的质量加速器。 | 质量加速器是一座固定在地面的电磁轨道，利用外部电能将载荷直接弹射至轨道或深空。 | 90/39 | 可执行 |  |
| BLD-08.desc | DMSNF_Building_CV3R.description | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml | 由奈良重工研制的运载火箭。它主要负责殖民地与高轨道设施之间的人员轮换、常规补给以及小型卫星的部署，是殖民办公室推广标准化物流体系的关键一环。 | 奈良重工面向殖民地办公室推广的标准所专门开发的轻型运载火箭，主要任务是殖民地与在轨空间站之间的人员轮换，同时负责空间站补给和小型卫星的部署。 | 120/70 | 可执行（建议确认） | 「面向…标准所专门开发」语句不顺。 |
| BLD-09.desc | DMSNF_Building_CV1R.description | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml | 作为殖民舰队装备历史最悠久、技术最成熟的运载火箭，其原型是于地球时期设计的洲际弹道导弹。尽管运力有限且不可回收，但其极高的可靠性和对简陋发射场地的适应性，使其在无数个初生的殖民世界上空划出了第一道航迹。 | 该型火箭是太空竞赛中的早期运载火箭，同时是殖民舰队的联盟号原型火箭，虽然设计落后也早已被殖民舰队淘汰，但凭借部分设计简单所带来的高可靠性，使得成为大部分文明世界跃过卡门线的第一枚箭。 | 120/91 | 可执行（建议确认） | 「使得成为…」缺主语，语句不顺。 |
| RCP-01.label | DMSNF_Make_SpaceSurveillancePayload.label | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml | 制造空间目标监视载荷 | 高精度天基空间目标监视系统载荷 | 14/15 | 阻塞：内容/格式待改 | 15 字 > 上限 14。 |
| RCP-01.desc | DMSNF_Make_SpaceSurveillancePayload.description | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml | 在洁净车间里装配轨道监视载荷：传感器组件、承力结构与接口支架。金属陶瓷需烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 | 在无菌车间内装配轨道监视载荷：传感器组件、承力结构与接口支架。金属陶瓷需经烧结炉炼制；装配间需无菌且无污渍，环境不满足时工序自动暂停，清扫后在加工台手动继续。 | 120/79 | 可执行 |  |
| RCP-02.label | DMSNF_Make_DataRelayPayload.label | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml | 制造数据中继载荷 | 中继卫星系统载荷 | 14/8 | 可执行 |  |
| RCP-02.desc | DMSNF_Make_DataRelayPayload.description | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml | 在洁净车间里装配数据中继载荷：收发信机、天线阵面与电源模块。金属陶瓷需烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 | 在无菌车间里装配数据中继载荷：收发信机、天线阵面与电源模块。核心微波组件的金属陶瓷需经烧结炉炼制；装配间须无菌且无污渍，环境参数超标时工序将自动暂停，清扫后需在加工台手动恢复。 | 120/88 | 可执行 |  |
| RCP-03.label | DMSNF_Make_SpaceStationModulePayload.label | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml | 制造太空站模块载荷 | 太空实验室舱段模块载荷 | 14/11 | 可执行 |  |
| RCP-03.desc | DMSNF_Make_SpaceStationModulePayload.description | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml | 在洁净车间里总装太空站模块：加压舱段、对接环与内部支架，体积和重量都按整段在轨总装设计。金属陶瓷需烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 | 在无菌车间里总装空间站模块：加压舱段、对接环与内部支架，其体积与重量均按整段入轨发射与在轨对接要求设计。内部精密组件的金属陶瓷需经高温烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 | 120/121 | 阻塞：内容/格式待改 | 121 字 > 上限 120。 |
| KEY-064 | DMSNF_AerospaceProgram_CompletedLetterText | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 「{0}」完成，获得 {1} 航天数据{2}。 | 「{0}」完成，获得 {1} 航天信息数据{2}。 | 60/25 | 阻塞：内容/格式待改 | 术语冲突：「航天数据」被改成「航天信息数据」。 |
| KEY-065 | DMSNF_AerospaceProgram_RecordSuffix | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | ，并取得试验记录 | ，成功取得试验数据 | 16/9 | 阻塞：内容/格式待改 | 术语冲突：「试验记录」被改成「试验数据」；且要与 KEY-064 拼接。 |
| KEY-066 | DMSNF_AerospaceProgram_TestFailedConsole | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 「{0}」试车失败：控制台被拆除或摧毁，燃料已损失，未取得任何数据。 | 「{0}」试车失控：试车测控控制台被拆除或摧毁，燃料已损失，未获得数据。 | 60/36 | 阻塞：内容/格式待改 | 术语冲突：新增「试车测控控制台」与术语表不一致；「失控」与 KEY-068 的「失败」不一致。 |
| KEY-067 | DMSNF_AerospaceProgram_TestFailedStand | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 「{0}」试车失败：试车台被拆除或摧毁，燃料已损失，未取得任何数据。 | 「{0}」试车失控：试车测控控制台被拆除或摧毁，燃料已损失，未获得数据。 | 60/36 | 阻塞：内容/格式待改 | 正确性冲突：语境是试车台被拆除或摧毁，新文案误写「控制台」；与 KEY-066 文本逐字相同；含术语冲突。 |
| KEY-068 | DMSNF_AerospaceProgram_TestFailedUnlink | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 「{0}」试车失败：控制台断开连接，燃料已损失，未取得任何数据。 | 「{0}」试车失败：试车测控控制台信号丢失，燃料已损失，未获得数据。 | 60/34 | 阻塞：内容/格式待改 | 术语冲突：「试车测控控制台」与术语表不一致。 |
| KEY-069 | DMSNF_Notice_FuelLoaded | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 试车台加注完成：{0} | 试车台加注作业结束：{0} | 30/13 | 可执行 |  |
| KEY-070 | DMSNF_Notice_StagingCancelled | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 已取消试车准备：{0} | 己取消试车准备工作：{0} | 30/13 | 阻塞：内容/格式待改 | 错字：「己取消」应为「已取消」。 |
| KEY-072 | DMSNF_Notice_AccidentText | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | {0} 在试车中发生{1}。 | {0} 试车工作事故{1}。 | 40/14 | 阻塞：内容/格式待改 | 语法/拼接冲突：新文案「{0} 试车工作事故{1}。」按占位符拼接不成立。 |
| KEY-077 | DMSNF_Notice_EngineCrashText | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 试车台上脱落的发动机正从空中砸向地面。 | 发动机从试车台上脱落，正从半空中砸向地面。 | 40/21 | 可执行 |  |

### 2.2 无变更：新文案=原文（6 条）

| ID | key / defName.字段 | 目标文件 | 原文=新文案 | 执行状态 | 备注 |
|---|---|---|---|---|---|
| TAB-01.label | DMSNF_AerospaceProgramTab.label | 1.7/Defs/Research/SpaceProject/DMSNF_ResearchTabs.xml | 空天计划 | 无变更 | 处理方式=需重写，但新文案=原文；请确认是无需再改还是尚未写。 |
| KEY-009 | DMSNF_EngineTestStand_Fuel | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 工质 | 无变更 |  |
| BLD-07.label | DMSNF_MassDriver.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_MassDriver.xml | 质量加速器 | 无变更 | 处理方式=需重写，但新文案=原文；请确认是无需再改还是尚未写。 |
| BLD-08.label | DMSNF_Building_CV3R.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml | CV-3"信使"级常规运载火箭 | 无变更（红线待确认） | 格式红线：新文案含英文直引号；且新文案=原文（处理方式却是需重写）。 |
| BLD-09.label | DMSNF_Building_CV1R.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml | CV-1"开拓者"级常规运载火箭 | 无变更（红线待确认） | 格式红线：新文案含英文直引号；且新文案=原文（处理方式却是需重写）。 |
| KEY-071 | DMSNF_Notice_AccidentLabel | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 试车事故：{0} | 无变更 |  |

### 2.3 需重写但新文案为空（2 条）

| ID | key | 目标文件 | 现行中文 | 处理方式 | 结论 |
|---|---|---|---|---|---|
| RES-04.label | DMSNF_ASP_OrbitalLaunch.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 轨道运载 | 需重写 | 不能自行补写；保持现状或等作者补文案 |
| KEY-004 | DMSNF_AerospaceResearchLocked | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 研究条件未满足 | 需重写 | 不能自行补写；保持现状或等作者补文案 |

### 2.4 可润色但未填写（60 条，保持现状）

| ID | key / defName.字段 | 目标文件 | 现行中文（不修改） | 结论 |
|---|---|---|---|---|
| KEY-001 | DMSNF_AerospaceDataRequirement | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 航天数据：{0} / {1} | 可润色未填，保持原文 |
| KEY-002 | DMSNF_AerospaceTestRecordsHeader | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 试验记录 | 可润色未填，保持原文 |
| KEY-003 | DMSNF_AerospaceTestRecordsMissing | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 缺少试验记录： | 可润色未填，保持原文 |
| KEY-005 | DMSNF_AerospaceRequirementsUnmet | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 研究条件未满足：{0} | 可润色未填，保持原文 |
| KEY-006 | DMSNF_EngineTestStand_Title | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 火箭试车台 | 可润色未填，保持原文 |
| KEY-008 | DMSNF_EngineTestStand_NotResearched | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 研究未完成 | 可润色未填，保持原文 |
| KEY-010 | DMSNF_EngineTestStand_Fixture | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 整备 | 可润色未填，保持原文 |
| KEY-011 | DMSNF_EngineTestStand_InStock | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 库存化合燃料 {0} | 可润色未填，保持原文 |
| KEY-012 | DMSNF_EngineTestStand_Progress | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 进度 | 可润色未填，保持原文 |
| KEY-013 | DMSNF_EngineTestStand_Remaining | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 剩余 {0} | 可润色未填，保持原文 |
| KEY-014 | DMSNF_EngineTestStand_ExpectedData | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 预计航天数据获得 | 可润色未填，保持原文 |
| KEY-015 | DMSNF_EngineTestStand_Fire | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 火灾 | 可润色未填，保持原文 |
| KEY-016 | DMSNF_EngineTestStand_Explosion | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 爆炸 | 可润色未填，保持原文 |
| KEY-017 | DMSNF_EngineTestStand_Separation | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 脱落 | 可润色未填，保持原文 |
| KEY-018 | DMSNF_EngineTestStand_Ready | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 就绪 | 可润色未填，保持原文 |
| KEY-019 | DMSNF_EngineTestStand_Back | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 返回 | 可润色未填，保持原文 |
| KEY-020 | DMSNF_EngineTestStand_Confirm | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 确认 | 可润色未填，保持原文 |
| KEY-021 | DMSNF_EngineTestStand_CancelPrepare | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 取消准备 | 可润色未填，保持原文 |
| KEY-022 | DMSNF_EngineTestStand_DataCap | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 上限 {0} | 可润色未填，保持原文 |
| KEY-023 | DMSNF_AerospaceConsole_Gizmo | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 空天计划 | 可润色未填，保持原文 |
| KEY-024 | DMSNF_AerospaceConsole_GizmoDesc | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 选择发动机试车、查看进度与燃料。 | 可润色未填，保持原文 |
| KEY-025 | DMSNF_AerospaceConsole_LinkGizmo | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 连接试车台 | 可润色未填，保持原文 |
| KEY-026 | DMSNF_AerospaceConsole_LinkGizmoDesc | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 点选一座尚未连线的火箭试车台。 | 可润色未填，保持原文 |
| KEY-027 | DMSNF_AerospaceConsole_UnlinkGizmo | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 断开连接 | 可润色未填，保持原文 |
| KEY-029 | DMSNF_AerospaceConsole_NotLinked | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 未连接试车台 | 可润色未填，保持原文 |
| KEY-030 | DMSNF_AerospaceConsole_InspectNoLink | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 未连接试车台。 | 可润色未填，保持原文 |
| KEY-031 | DMSNF_AerospaceConsole_InspectLinked | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 已连接：{0}（进度 {1}） | 可润色未填，保持原文 |
| KEY-032 | DMSNF_AerospaceConsole_InspectLinkedIdle | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 已连接：{0}（空闲） | 可润色未填，保持原文 |
| KEY-033 | DMSNF_AerospaceConsole_Linked | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 已连接试车台：{0} | 可润色未填，保持原文 |
| KEY-034 | DMSNF_AerospaceConsole_NoTarget | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 无效的目标。 | 可润色未填，保持原文 |
| KEY-035 | DMSNF_AerospaceConsole_NotTestStand | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 目标不是火箭试车台。 | 可润色未填，保持原文 |
| KEY-036 | DMSNF_AerospaceConsole_ConsoleBusy | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 本控制台已连接：{0} | 可润色未填，保持原文 |
| KEY-037 | DMSNF_AerospaceConsole_StandBusy | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 该试车台已被其它控制台连接（{0}） | 可润色未填，保持原文 |
| KEY-038 | DMSNF_EngineTestStand_CancelTest | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 取消试车 | 可润色未填，保持原文 |
| KEY-039 | DMSNF_AerospaceConsole_StartTest | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 开始试车 | 可润色未填，保持原文 |
| KEY-041 | DMSNF_AerospaceProgram_Title | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 空天计划 · {0} | 可润色未填，保持原文 |
| KEY-042 | DMSNF_AerospaceProgram_Data | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 航天数据：{0} | 可润色未填，保持原文 |
| KEY-043 | DMSNF_AerospaceProgram_Records | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 试验记录：{0} / {1} | 可润色未填，保持原文 |
| KEY-044 | DMSNF_AerospaceProgram_OperationsLaunchPad | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 飞行任务 | 可润色未填，保持原文 |
| KEY-045 | DMSNF_AerospaceProgram_RecordsHeader | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 试验记录 | 可润色未填，保持原文 |
| KEY-047 | DMSNF_AerospaceProgram_Busy | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 当前已有进行中的试验 | 可润色未填，保持原文 |
| KEY-048 | DMSNF_AerospaceProgram_NeedResearch | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 需要研究：{0} | 可润色未填，保持原文 |
| KEY-049 | DMSNF_AerospaceProgram_NotStartable | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 该活动不能在此开始 | 可润色未填，保持原文 |
| KEY-050 | DMSNF_AerospaceProgram_InspectData | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 航天数据：{0} | 可润色未填，保持原文 |
| KEY-051 | DMSNF_AerospaceProgram_InspectRecords | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 试验记录：{0} / {1} | 可润色未填，保持原文 |
| KEY-052 | DMSNF_AerospaceProgram_InspectActive | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 进行中：{0}（{1}） | 可润色未填，保持原文 |
| KEY-053 | DMSNF_AerospaceProgram_InspectNoConsole | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 未连接试车控制台。 | 可润色未填，保持原文 |
| KEY-054 | DMSNF_AerospaceProgram_InspectConsole | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 控制台：{0} | 可润色未填，保持原文 |
| KEY-055 | DMSNF_AerospaceProgram_NoStaged | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 尚未选定试车 | 可润色未填，保持原文 |
| KEY-057 | DMSNF_AerospaceProgram_NotLoaded | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 工质尚未加注完成（{0} / {1}） | 可润色未填，保持原文 |
| KEY-058 | DMSNF_AerospaceProgram_NotSupplied | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 整备件尚未搬齐 | 可润色未填，保持原文 |
| KEY-059 | DMSNF_AerospaceProgram_InspectFixture | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 整备：{0} {1} / {2}，{3} {4} / {5} | 可润色未填，保持原文 |
| KEY-060 | DMSNF_AerospaceProgram_InspectLoading | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 装填中：{0}，工质 {1} / {2} | 可润色未填，保持原文 |
| KEY-061 | DMSNF_AerospaceProgram_Started | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 已开始「{0}」，研究员将自动推进。 | 可润色未填，保持原文 |
| KEY-062 | DMSNF_AerospaceProgram_Cancelled | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 已取消「{0}」。 | 可润色未填，保持原文 |
| KEY-063 | DMSNF_AerospaceProgram_CompletedLetterLabel | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 空天试验完成：{0} | 可润色未填，保持原文 |
| KEY-073 | DMSNF_Notice_AccidentFire | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 火灾 | 可润色未填，保持原文 |
| KEY-074 | DMSNF_Notice_AccidentExplosion | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 爆炸 | 可润色未填，保持原文 |
| KEY-075 | DMSNF_Notice_AccidentSeparation | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 脱落 | 可润色未填，保持原文 |
| KEY-076 | DMSNF_Notice_EngineCrashLabel | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 发动机坠落 | 可润色未填，保持原文 |

### 2.5 勿动（1 条）

| ID | key | 目标文件 | 现行中文 | 保护原因 |
|---|---|---|---|---|
| KEY-007 | DMSNF_EngineTestStand_Meta | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | {0}　工质 {1} 到 {2} | 含全角空格 U+3000，禁止改成普通空格 |

### 2.6 暂不处理（41 条，不入本轮）

| 分组 | 数量 | ID=key 列表 |
|---|---|---|
| 代码中无引用（当前未用到的 Keyed） | 23 | KEY-007=DMSNF_AerospaceProgram_Hint、KEY-010=DMSNF_AerospaceProgram_Fuel、KEY-011=DMSNF_AerospaceProgram_NoFuelTank、KEY-012=DMSNF_AerospaceProgram_OperationsTestStand、KEY-015=DMSNF_AerospaceProgram_Active、KEY-016=DMSNF_AerospaceProgram_ActiveShort、KEY-017=DMSNF_AerospaceProgram_Remaining、KEY-018=DMSNF_AerospaceProgram_Start、KEY-019=DMSNF_AerospaceProgram_Cancel、KEY-020=DMSNF_AerospaceProgram_Close、KEY-022=DMSNF_AerospaceProgram_Pfl、KEY-023=DMSNF_AerospaceProgram_Ready、KEY-026=DMSNF_AerospaceProgram_NoFuel、KEY-028=DMSNF_AerospaceProgram_Invalid、KEY-029=DMSNF_AerospaceProgram_Cost、KEY-030=DMSNF_AerospaceProgram_RewardFirst、KEY-031=DMSNF_AerospaceProgram_RewardRepeat、KEY-032=DMSNF_AerospaceProgram_RewardRecord、KEY-033=DMSNF_AerospaceProgram_ConfirmStart、KEY-034=DMSNF_AerospaceProgram_ConfirmCancel、KEY-043=DMSNF_AerospaceProgram_Gizmo、KEY-044=DMSNF_AerospaceProgram_GizmoDesc、KEY-061=DMSNF_AerospaceConsole_NoCandidate |
| 纯格式（含占位符或符号，保持原样） | 4 | KEY-070=DMSNF_EngineTestStand_Loaded、KEY-071=DMSNF_EngineTestStand_Charge、KEY-073=DMSNF_EngineTestStand_FixtureItemLoad、KEY-074=DMSNF_EngineTestStand_FixtureItemNeed |
| 当前没有任何界面渲染（SpaceProject 下对 .description 零引用） | 14 | ACT-01.desc=DMSNF_Activity_AtmosphericFlightTest.description、ACT-02.desc=DMSNF_Activity_ChemicalEngineTest.description、ACT-03.desc=DMSNF_Activity_SoundingRocketLaunch.description、ACT-04.desc=DMSNF_Activity_OrbitalInsertionDeployment.description、ACT-05.desc=DMSNF_Activity_OrbitalPayloadCalibration.description、ACT-06.desc=DMSNF_Activity_ReentryThermalProtectionTest.description、ACT-07.desc=DMSNF_Activity_RendezvousDocking.description、ACT-08.desc=DMSNF_Activity_ElectricPropulsionTest.description、ACT-09.desc=DMSNF_Activity_HeavyLift.description、ACT-10.desc=DMSNF_Activity_OrbitalAssembly.description、ACT-11.desc=DMSNF_Activity_NuclearThermalEngineTest.description、ACT-12.desc=DMSNF_Activity_DeepSpaceMission.description、ACT-13.desc=DMSNF_Activity_RoutineSpaceOperation.description、ACT-14.desc=DMSNF_Activity_ShuttleFlight.description |

## 三、待确认问题

以下问题必须先得到你的答复，才可对相应行执行写盘；未涉及的行可按其他批次的批次计划推进。

| 编号 | 级别 | 涉及行 | 问题 | 建议/当前计划 |
|---|---|---|---|---|
| Q1 | 阻塞（依据） | 全表 | 同名工作簿有两个版本：Downloads 版已填 81 条新文案，仓库版（D:/ModDev/NewFrontier-dev/Source/DMSNF/Docs/Copy/...）0 条已填；主表 144 行状态全部为「待写」、已合入为空；变更记录称“基线 commit 见 README”，但 README 无具体 commit。 | 请确认：以 Downloads 版为唯一依据，并把其中 81 条新文案视为已批准目标；目标为当前 `D:/ModDev/NewFrontier-public`（实机 Mods 目录 junction 指向它）。否则本轮不能落盘。 |
| Q2 | 阻塞（缺文案） | RES-04.label、KEY-004 | 处理方式=需重写，但新文案为空。 | 请补文案或明确“保留原文”。在此之前这两行不改。 |
| Q3 | 阻塞（超限） | RES-05.label、KEY-028、ACT-06.label、ACT-14.label、RCP-01.label、RCP-03.desc | 新文案超过「字数上限」：RES-05.label 14>12；KEY-028 44>40；ACT-06.label 17>14；ACT-14.label 16>14；RCP-01.label 15>14；RCP-03.desc 121>120。ACT-14.label 末尾还多一个空格。 | 请提供不超限定稿（推荐），或明确允许超限并接受 UI 溢出风险。 |
| Q4 | 阻塞（术语冲突） | BLD-01.label、BLD-02.label、KEY-064、KEY-065、KEY-066、KEY-067、KEY-068 | 新文案改写术语表锁定词：火箭试车台→露天式发动机试车台；试车控制台→试车测控控制台；航天数据→航天信息数据；试验记录→试验数据。且表内未改的 KEY-006/KEY-053/KEY-042 等仍用旧词。 | 请确认以术语表为准还是批准新术语。建议保留术语表原词，否则会出现同一界面/同一封信内称呼不一致。 |
| Q5 | 阻塞（正确性） | KEY-067（对照 KEY-066） | KEY-067 语境是“试车台被拆除或摧毁”，新文案却写“试车测控控制台被拆除或摧毁”，且与 KEY-066 完全相同。 | 请给出区分“控制台被毁”和“试车台被毁”的文案，并与语境一致。 |
| Q6 | 阻塞（语境冲突） | KEY-028 | 语境要求讲清“正在试车时断开＝本次失败、燃料不退”；新文案只说“请勿断开…可能失控”，丢失失败与燃料不退的后果。 | 请提供满足语境且≤40 字的定稿。 |
| Q7 | 阻塞（拼接/语法） | KEY-072 | 新文案 `{0} 试车工作事故{1}。` 按占位符拼接不成立（如“XX 试车工作事故火灾。”）。 | 请提供保持 `{0}`/`{1}` 语序的完整句子。 |
| Q8 | 阻塞（错字） | KEY-070 | “己取消试车准备工作”中的“己”应为“已”。 | 建议改为“已取消…”，需你确认。 |
| Q9 | 阻塞（红线） | BLD-08.label、BLD-09.label | 新文案含英文直引号，违反表内红线“不要用英文直引号”；且两行新文案=原文。 | 请确认是否改成「」/“”中文引号，并确认这两行是否仍需重写。 |
| Q10 | 阻塞（语义） | RES-02.label | 研究项从「火箭推进」改为「发射工位与发射复合系统」，但描述仍是化学推进系统，语境说该研究解锁火箭试车台。 | 请确认改名是否有意，以及是否同步修改相关引用/术语。建议保留「火箭推进」。 |
| Q11 | 确认（无变化） | TAB-01.label、BLD-07.label | 处理方式=需重写，但新文案与原文相同。 | 确认是“无需再改”还是“尚未写”；未确认前按原文处理。 |
| Q12 | 确认（命名） | ACT-02.label、BLD-04.label、BLD-05.label | ACT-02 省略“化学”，与 ACT-08/ACT-11 不平行；BLD-04/05 改名为“轻型/超重型运载发射工位”，defName 与语境仍为“小型/大型发射台”。 | 确认是否按新名称上线；若只是润色，建议保留原建筑名或统一全套称呼。 |
| Q13 | 确认（范围） | 60 条可润色未填 | 这 60 条新文案为空，表内规则是“想改就改，不改也行”。 | 确认一律保持现状；若后续再补写，不纳入本次。 |
| Q14 | 确认（排除项） | 暂不处理 41 条 | 41 条在“暂不处理”工作表，不在主表；其中 14 条活动描述在现行 Def 中仍有中文。该表的 KEY 编号与主表复用但指向不同 key（如 KEY-007）。 | 确认本次不改、不删；执行/回滚以 key 为准，禁止用 ID 唯一定位；如需清理另行开单。 |
| Q15 | 建议（文字质量） | RES-01.desc、RES-04.desc、RES-06.desc、RES-07.desc、RES-13.desc、BLD-01.desc、BLD-06.desc、BLD-08.desc、BLD-09.desc、KEY-046 | 存在语法/用词/空格瑕疵：如“数据流传”“送入卡门线在外空间执行”“系统 ，”“使得成为…”“等待…中”等。 | 不阻塞落盘；建议作者一并定稿，否则按表原样执行。 |

---

*附表：`DMSNF_SpaceProject_Copy_Update_Plan_Rows_2026-12-20.csv`（144 行，含目标文件、字数、状态、备注）。*
