# DMSNF 空天计划中文文案更新方案（v2 · 2026-12-21）

**状态：已按方案执行；2026-12-21 实机验收后，`TAB-01.generalDescription` 按用户反馈重写，其余保持已执行文本。**

## 0. 依据与已确认决定

- 依据工作簿：`C:/Users/12135/Downloads/DMSNF_SpaceProject_Copy_v1_2026-11-29.xlsx`（SHA-256 `771A1BC4B86A99E33CC40616E1B1762BC650C7E3730A3633FEB54F19DEE68B73`）。
- 目标仓库：`D:/ModDev/NewFrontier-public`（分支 `feat/space-project-research`，基线 `ca1671c`）；实机 Mods 目录是指向它的 junction。
- 基线校验沿用 v1 结果：144/144 原中文与仓库一致，0 新增、0 删除；主表覆盖 12 个文件。

| 项目 | 已确认决定 | 落盘方式 |
|---|---|---|
| 依据版本 | Downloads 版 `DMSNF_SpaceProject_Copy_v1_2026-11-29.xlsx`（81 条新文案）为唯一依据，视为已批准 | 不再使用仓库内空表版 |
| 空白新文案 | RES-04.label、KEY-004 保留原文 | 不补写、不改动 |
| 字数上限 | 允许超限 | 最终 7 行超限，见超限清单 |
| 术语 | 全表统一替换 | 4 组旧词→新词；主表 144 条最终无旧词；41 条暂不处理不改 |
| KEY-067 / KEY-066 | 按推荐修正；KEY-066、KEY-067 的「试车失控」统一为「试车失败」 | KEY-067 改为试车台被拆/毁 |
| KEY-028 | 保留表内新文案，不采用旧文案 | 超限与“主级工况”表述按你的决定保留 |
| KEY-072 | 采用 `{0} 发生试车事故：{1}。` | 保持 {0}/{1} 语序 |
| RES-02 | 保留新研究名「发射工位与发射复合系统」；描述同步改 | 新描述见下，待你确认具体措辞 |
| 技术修正 | 错字、直引号、尾随空格、两处微排版一并修正 | 见 §2 修正清单 |
| 范围 | 主表 144 条；暂不处理 41 条不改、不删；本轮不动英文 | 不修改原 xlsx |

**本轮两段新拟文字：`RES-02.desc` 与验收后重写的 `TAB-01.generalDescription`。**

`RES-02.desc`：

> `发射工位、露天式发动机试车台与加注设施共同构成地面系统。所有推进器都必须先在地面完成试车才能装上飞行器。`

验收后重写的 `TAB-01.generalDescription`：

> `空天计划涵盖亚轨道飞行、轨道运载、在轨设施与深空探测。\n\n运载、推进与卫星等研究，既支撑探索，也能把运载火箭用作导弹；航天器之间同样会在轨道上交战。`

其余最终文本均来自表内新文案或你确认的修正/术语替换。

## 1. 最终范围与统计

范围：**主表 144 条**；`暂不处理` 41 条不改、不删；英文列和原 xlsx 不改。

| 类别 | 数量 | 说明 |
|---|---|---|
| 修改（最终文本与原文不同） | 90 | 75 条批准新文案带来的修改 + 13 条术语统一新增修改 + 2 条引号技术修正 |
| 保持原文（可润色未填） | 47 | 60 条可润色未填中，13 条被术语统一替换，余 47 条不改 |
| 无变化（新文案=原文） | 4 | TAB-01.label、KEY-009、BLD-07.label、KEY-071 |
| 保留原文（新文案为空） | 2 | RES-04.label、KEY-004 |
| 勿动 | 1 | KEY-007（含全角空格 U+3000） |
| 暂不处理 | 41 | 不改、不删（23 无引用 Keyed + 4 纯格式 + 14 活动描述） |
| 新增 / 删除 | 0 / 0 | 无新增 key、无删除 key |

### 1.1 术语统一（全表）

按你的第 1 条决定，以下 4 组老术语在主表 144 条中全部替换；替换后主表最终文本中旧词出现次数为 0。

| 旧术语 | 新术语 | 涉及行 | 数量 |
|---|---|---|---|
| 火箭试车台 | 露天式发动机试车台 | TAB-01.generalDescription、KEY-006、KEY-026、KEY-035 | 4 |
| 试车控制台 | 试车测控控制台 | KEY-053 | 1 |
| 航天数据 | 航天信息数据 | KEY-001、KEY-014、KEY-042、KEY-050 | 4 |
| 试验记录 | 试验数据 | KEY-002、KEY-003、KEY-043、KEY-045、KEY-051 | 5 |

说明：覆盖的 14 行中，13 行原本是“可润色未填、保持原文”，1 行是 `TAB-01.generalDescription`（表内新文案本身仍写旧词）。`暂不处理` 41 条不改，因此其中的旧术语仍保留在未使用字符串里。

### 1.2 最终超限清单（按确认，允许超限）

| ID | key | 上限 | 最终字数 | 说明 |
|---|---|---|---|---|
| RES-05.label | DMSNF_ASP_ReentryThermalProtection.label | 12 | 14 | 此前已确认允许超限 |
| KEY-006 | DMSNF_EngineTestStand_Title | 8 | 9 | 术语替换后新超限 |
| KEY-028 | DMSNF_AerospaceConsole_UnlinkGizmoDesc | 40 | 44 | 此前已确认允许超限 |
| ACT-06.label | DMSNF_Activity_ReentryThermalProtectionTest.label | 14 | 17 | 此前已确认允许超限 |
| ACT-14.label | DMSNF_Activity_ShuttleFlight.label | 14 | 15 | 此前已确认允许超限 |
| RCP-01.label | DMSNF_Make_SpaceSurveillancePayload.label | 14 | 15 | 此前已确认允许超限 |
| RCP-03.desc | DMSNF_Make_SpaceStationModulePayload.description | 120 | 121 | 此前已确认允许超限 |

KEY-006 是术语替换后新增的超限（「火箭试车台」8 字以内 →「露天式发动机试车台」9 字）；其余 6 行是此前已确认允许超限的行。ACT-14.label 去掉尾随空格后仍为 15 字 > 14。

### 1.3 本方案明确改动的特殊条目

| ID | 表内新文案/原中文 | 最终文案 | 说明 |
|---|---|---|---|
| KEY-066 | 「{0}」试车失控：试车测控控制台被拆除或摧毁，燃料已损失，未获得数据。 | 「{0}」试车失败：试车测控控制台被拆除或摧毁，燃料已损失，未获得数据。 | 表内新文案；统一为「试车失败」 |
| KEY-067 | 「{0}」试车失控：试车测控控制台被拆除或摧毁，燃料已损失，未获得数据。 | 「{0}」试车失败：试车台被拆除或摧毁，燃料已损失，未获得数据。 | 表内新文案；按试车台原因修正 |
| KEY-072 | {0} 试车工作事故{1}。 | {0} 发生试车事故：{1}。 | 表内新文案；按确认修正句式 |
| RES-02.desc | 由推进剂，燃烧室与喷管构成的化学推进系统。是运载火箭的动力部分。 | 发射工位、露天式发动机试车台与加注设施共同构成地面系统。所有推进器都必须先在地面完成试车才能装上飞行器。 | 表内新文案；新拟描述（同步研究名） |
| KEY-070 | 己取消试车准备工作：{0} | 已取消试车准备工作：{0} | 表内新文案；错字修正 己→已 |
| BLD-08.label | CV-3"信使"级常规运载火箭 | CV-3「信使」级常规运载火箭 | 表内新文案；英文直引号改中文引号 |
| BLD-09.label | CV-1"开拓者"级常规运载火箭 | CV-1「开拓者」级常规运载火箭 | 表内新文案；英文直引号改中文引号 |
| ACT-14.label | 航天器大气层飞行段与在轨运行段  | 航天器大气层飞行段与在轨运行段 | 表内新文案；去尾随空格 |
| RES-01.desc | 可重复使用的有翼航天器:相较于大部可回收火箭来说拥有着更大的运力和便携性。 | 可重复使用的有翼航天器：相较于大部可回收火箭来说拥有着更大的运力和便携性。 | 表内新文案；半角冒号改全角 |
| BLD-06.desc | 依托综合电子系统与指令与数据处理系统 ，监控着多项子系统数据以及与来访飞船进行交会对接的授权。 | 依托综合电子系统与指令与数据处理系统，监控着多项子系统数据以及与来访飞船进行交会对接的授权。 | 表内新文案；去逗号前空格 |

`KEY-028` 按你的第 3 条保留表内新文案，不采用原文：

> 试车进入主级工况，发动机正在运行时请勿断开连接，在热试车中断开连接可能会导致发动机失控。


此条保留后，文案中的「主级工况」「发动机失控」在源码中没有对应状态；实际行为是断开即失败、燃料不退、不发数据。该不一致已按你的决定接受，作为后续文案风险保留记录。

### 1.4 最终目标文件（12 个）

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

## 2. 逐条最终对照

完整 144 条也见附表 `DMSNF_SpaceProject_Copy_Update_Plan_Rows_v2_2026-12-21.csv`，含目标文件、字数、是否超限、是否修改与变更依据。

### 2.1 修改行（90 条，按执行批次）

#### B1 · Keyed 消息、提示与信件（批次覆盖 77 行，修改 26 条）

| ID | key / defName.字段 | 原文（当前中文） | 最终文案 | 变更依据/备注 |
|---|---|---|---|---|
| KEY-001 | DMSNF_AerospaceDataRequirement | 航天数据：{0} / {1} | 航天信息数据：{0} / {1} | 保持原文（无可写新文案）；术语统一 航天数据→航天信息数据 |
| KEY-002 | DMSNF_AerospaceTestRecordsHeader | 试验记录 | 试验数据 | 保持原文（无可写新文案）；术语统一 试验记录→试验数据 |
| KEY-003 | DMSNF_AerospaceTestRecordsMissing | 缺少试验记录： | 缺少试验数据： | 保持原文（无可写新文案）；术语统一 试验记录→试验数据 |
| KEY-006 | DMSNF_EngineTestStand_Title | 火箭试车台 | 露天式发动机试车台 | 保持原文（无可写新文案）；术语统一 火箭试车台→露天式发动机试车台；超限 9>8 |
| KEY-014 | DMSNF_EngineTestStand_ExpectedData | 预计航天数据获得 | 预计航天信息数据获得 | 保持原文（无可写新文案）；术语统一 航天数据→航天信息数据 |
| KEY-026 | DMSNF_AerospaceConsole_LinkGizmoDesc | 点选一座尚未连线的火箭试车台。 | 点选一座尚未连线的露天式发动机试车台。 | 保持原文（无可写新文案）；术语统一 火箭试车台→露天式发动机试车台 |
| KEY-028 | DMSNF_AerospaceConsole_UnlinkGizmoDesc | 断开与当前试车台的连接。若正在试车，本次试车判定失败、燃料不退。 | 试车进入主级工况，发动机正在运行时请勿断开连接，在热试车中断开连接可能会导致发动机失控。 | 表内新文案；超限 44>40 |
| KEY-035 | DMSNF_AerospaceConsole_NotTestStand | 目标不是火箭试车台。 | 目标不是露天式发动机试车台。 | 保持原文（无可写新文案）；术语统一 火箭试车台→露天式发动机试车台 |
| KEY-040 | DMSNF_AerospaceConsole_StartTestDesc | 在已加注的试车台上点火。 | 在已准备的试车台进行热试车。 | 表内新文案 |
| KEY-042 | DMSNF_AerospaceProgram_Data | 航天数据：{0} | 航天信息数据：{0} | 保持原文（无可写新文案）；术语统一 航天数据→航天信息数据 |
| KEY-043 | DMSNF_AerospaceProgram_Records | 试验记录：{0} / {1} | 试验数据：{0} / {1} | 保持原文（无可写新文案）；术语统一 试验记录→试验数据 |
| KEY-045 | DMSNF_AerospaceProgram_RecordsHeader | 试验记录 | 试验数据 | 保持原文（无可写新文案）；术语统一 试验记录→试验数据 |
| KEY-046 | DMSNF_AerospaceProgram_WaitingPfl | 等待 PFL 发射事件 | 等待 PFL 发射事件中 | 表内新文案 |
| KEY-050 | DMSNF_AerospaceProgram_InspectData | 航天数据：{0} | 航天信息数据：{0} | 保持原文（无可写新文案）；术语统一 航天数据→航天信息数据 |
| KEY-051 | DMSNF_AerospaceProgram_InspectRecords | 试验记录：{0} / {1} | 试验数据：{0} / {1} | 保持原文（无可写新文案）；术语统一 试验记录→试验数据 |
| KEY-053 | DMSNF_AerospaceProgram_InspectNoConsole | 未连接试车控制台。 | 未连接试车测控控制台。 | 保持原文（无可写新文案）；术语统一 试车控制台→试车测控控制台 |
| KEY-056 | DMSNF_AerospaceProgram_Roofed | 台体上方有屋顶，无法点火 | 受限空间无法点火试车 | 表内新文案 |
| KEY-064 | DMSNF_AerospaceProgram_CompletedLetterText | 「{0}」完成，获得 {1} 航天数据{2}。 | 「{0}」完成，获得 {1} 航天信息数据{2}。 | 表内新文案 |
| KEY-065 | DMSNF_AerospaceProgram_RecordSuffix | ，并取得试验记录 | ，成功取得试验数据 | 表内新文案 |
| KEY-066 | DMSNF_AerospaceProgram_TestFailedConsole | 「{0}」试车失败：控制台被拆除或摧毁，燃料已损失，未取得任何数据。 | 「{0}」试车失败：试车测控控制台被拆除或摧毁，燃料已损失，未获得数据。 | 表内新文案；统一为「试车失败」 |
| KEY-067 | DMSNF_AerospaceProgram_TestFailedStand | 「{0}」试车失败：试车台被拆除或摧毁，燃料已损失，未取得任何数据。 | 「{0}」试车失败：试车台被拆除或摧毁，燃料已损失，未获得数据。 | 表内新文案；按试车台原因修正 |
| KEY-068 | DMSNF_AerospaceProgram_TestFailedUnlink | 「{0}」试车失败：控制台断开连接，燃料已损失，未取得任何数据。 | 「{0}」试车失败：试车测控控制台信号丢失，燃料已损失，未获得数据。 | 表内新文案 |
| KEY-069 | DMSNF_Notice_FuelLoaded | 试车台加注完成：{0} | 试车台加注作业结束：{0} | 表内新文案 |
| KEY-070 | DMSNF_Notice_StagingCancelled | 已取消试车准备：{0} | 已取消试车准备工作：{0} | 表内新文案；错字修正 己→已 |
| KEY-072 | DMSNF_Notice_AccidentText | {0} 在试车中发生{1}。 | {0} 发生试车事故：{1}。 | 表内新文案；按确认修正句式 |
| KEY-077 | DMSNF_Notice_EngineCrashText | 试车台上脱落的发动机正从空中砸向地面。 | 发动机从试车台上脱落，正从半空中砸向地面。 | 表内新文案 |

#### B2 · 页签/研究项目/活动标签（批次覆盖 29 行，修改 27 条）

| ID | key / defName.字段 | 原文（当前中文） | 最终文案 | 变更依据/备注 |
|---|---|---|---|---|
| TAB-01.generalTitle | DMSNF_AerospaceProgramTab.generalTitle | 新边疆 · 空天计划 | 空天计划 | 表内新文案 |
| RES-01.label | DMSNF_ASP_AtmosphericTestFlight.label | 大气层试验飞行器 | 试验有翼航天器 | 表内新文案 |
| RES-02.label | DMSNF_ASP_RocketPropulsion.label | 火箭推进 | 发射工位与发射复合系统 | 表内新文案 |
| RES-03.label | DMSNF_ASP_SuborbitalSounding.label | 亚轨道探空技术 | 亚轨道飞行系统 | 表内新文案 |
| RES-05.label | DMSNF_ASP_ReentryThermalProtection.label | 大气再入与热防护 | 再入气动控制系统与热防护系统 | 表内新文案；超限 14>12 |
| RES-06.label | DMSNF_ASP_SatellitePlatform.label | 卫星平台 | 通用卫星平台 | 表内新文案 |
| RES-07.label | DMSNF_ASP_OrbitalCommsNavigation.label | 通信导航 | 通导一体化星座 | 表内新文案 |
| RES-08.label | DMSNF_ASP_OrbitalSensingScience.label | 感知科学 | 遥感卫星星座 | 表内新文案 |
| RES-09.label | DMSNF_ASP_OrbitalLogisticsHabitation.label | 物流居住 | 近地轨道人居基础设施 | 表内新文案 |
| RES-10.label | DMSNF_ASP_ElectricPropulsion.label | 电推进技术 | 离子电推进系统 | 表内新文案 |
| RES-11.label | DMSNF_ASP_HeavyLiftOrbitalAssembly.label | 重型运载与轨道组装 | 超重型运载与空间在轨组装 | 表内新文案 |
| RES-12.label | DMSNF_ASP_NuclearThermalPropulsion.label | 热核推进 | 热核推进技术 | 表内新文案 |
| RES-13.label | DMSNF_ASP_DeepSpaceOperations.label | 深空作业 | 深空作业体系 | 表内新文案 |
| ACT-02.label | DMSNF_Activity_ChemicalEngineTest.label | 化学发动机试车 | 全系统热试车 | 表内新文案 |
| ACT-08.label | DMSNF_Activity_ElectricPropulsionTest.label | 电推进试车 | 电推进系统地面试车 | 表内新文案 |
| ACT-11.label | DMSNF_Activity_NuclearThermalEngineTest.label | 热核发动机试车 | 热核全系统地面热试车 | 表内新文案 |
| ACT-01.label | DMSNF_Activity_AtmosphericFlightTest.label | 大气层试飞 | 大气层内飞行试验技术 | 表内新文案 |
| ACT-03.label | DMSNF_Activity_SoundingRocketLaunch.label | 探空火箭试射 | 探空火箭飞行试验技术 | 表内新文案 |
| ACT-04.label | DMSNF_Activity_OrbitalInsertionDeployment.label | 入轨与部署试验 | 轨道注入与部署试验技术 | 表内新文案 |
| ACT-05.label | DMSNF_Activity_OrbitalPayloadCalibration.label | 在轨载荷标定试验 | 在轨定标与真实性检验技术 | 表内新文案 |
| ACT-06.label | DMSNF_Activity_ReentryThermalProtectionTest.label | 大气再入与热防护试验 | 再入气动热力学与热防护系统验证技术 | 表内新文案；超限 17>14 |
| ACT-07.label | DMSNF_Activity_RendezvousDocking.label | 交会对接试验 | 空间交会与对接技术 | 表内新文案 |
| ACT-09.label | DMSNF_Activity_HeavyLift.label | 重型发射 | 大载荷轨道注入发射技术 | 表内新文案 |
| ACT-10.label | DMSNF_Activity_OrbitalAssembly.label | 轨道组装试验 | 空间模块在轨组装验证技术 | 表内新文案 |
| ACT-12.label | DMSNF_Activity_DeepSpaceMission.label | 深空任务试验 | 深空探测器综合系统验证技术 | 表内新文案 |
| ACT-13.label | DMSNF_Activity_RoutineSpaceOperation.label | 常规航天任务 | 航天业务化运行 | 表内新文案 |
| ACT-14.label | DMSNF_Activity_ShuttleFlight.label | 穿梭机飞行 | 航天器大气层飞行段与在轨运行段 | 表内新文案；去尾随空格；超限 15>14 |

#### B3 · 建筑与配方标签（批次覆盖 12 行，修改 11 条）

| ID | key / defName.字段 | 原文（当前中文） | 最终文案 | 变更依据/备注 |
|---|---|---|---|---|
| BLD-01.label | DMSNF_EngineTestStand.label | 火箭试车台 | 露天式发动机试车台 | 表内新文案 |
| BLD-02.label | DMSNF_TestStandConsole.label | 试车控制台 | 试车测控控制台 | 表内新文案 |
| BLD-03.label | DMSNF_EngineWreck.label | 发动机残骸 | 热毁伤部件残骸 | 表内新文案 |
| BLD-04.label | DMSNF_LaunchpadS.label | 小型发射台 | 轻型运载发射工位 | 表内新文案 |
| BLD-05.label | DMSNF_LaunchpadL.label | 大型发射台 | 超重型运载发射工位 | 表内新文案 |
| BLD-06.label | DMSNF_Control_Terminal.label | 轨道设施控制终端 | 在轨综合指挥控制终端 | 表内新文案 |
| BLD-08.label | DMSNF_Building_CV3R.label | CV-3"信使"级常规运载火箭 | CV-3「信使」级常规运载火箭 | 表内新文案；英文直引号改中文引号 |
| BLD-09.label | DMSNF_Building_CV1R.label | CV-1"开拓者"级常规运载火箭 | CV-1「开拓者」级常规运载火箭 | 表内新文案；英文直引号改中文引号 |
| RCP-01.label | DMSNF_Make_SpaceSurveillancePayload.label | 制造空间目标监视载荷 | 高精度天基空间目标监视系统载荷 | 表内新文案；超限 15>14 |
| RCP-02.label | DMSNF_Make_DataRelayPayload.label | 制造数据中继载荷 | 中继卫星系统载荷 | 表内新文案 |
| RCP-03.label | DMSNF_Make_SpaceStationModulePayload.label | 制造太空站模块载荷 | 太空实验室舱段模块载荷 | 表内新文案 |

#### B4 · 说明文（generalDescription/description）（批次覆盖 26 行，修改 26 条）

| ID | key / defName.字段 | 原文（当前中文） | 最终文案 | 变更依据/备注 |
|---|---|---|---|---|
| TAB-01.generalDescription | DMSNF_AerospaceProgramTab.generalDescription | 从大气层试验飞行器到轨道基础设施，再到深空作业。\n\n发动机试车在火箭试车台进行，由研究员执行；飞行任务由 PFL/原版飞行事件记录。 | 空天计划涵盖亚轨道飞行、轨道运载、在轨设施与深空探测。\n\n运载、推进与卫星等研究，既支撑探索，也能把运载火箭用作导弹；航天器之间同样会在轨道上交战。 | 验收后重写（军事对抗维度；介绍页简介） |
| RES-01.desc | DMSNF_ASP_AtmosphericTestFlight.description | 第一代可回收试验飞行器：把发动机、结构和控制律放进同一台机器里跑一遍，确认它能起飞、能回来。 | 可重复使用的有翼航天器：相较于大部可回收火箭来说拥有着更大的运力和便携性。 | 表内新文案；半角冒号改全角 |
| RES-02.desc | DMSNF_ASP_RocketPropulsion.description | 化学火箭的燃烧室、喷管与推进剂体系。是所有后续运载方案的基础。 | 发射工位、露天式发动机试车台与加注设施共同构成地面系统。所有推进器都必须先在地面完成试车才能装上飞行器。 | 表内新文案；新拟描述（同步研究名） |
| RES-03.desc | DMSNF_ASP_SuborbitalSounding.description | 把载荷送到大气层外再落回，验证弹道、分离与回收流程。 | 亚轨道技术验证与回收试验，将载荷送入卡门线，用于测试各项子系统。 | 表内新文案 |
| RES-04.desc | DMSNF_ASP_OrbitalLaunch.description | 真正入轨：级间分离、入轨精度与整流罩抛离。 | 有效载荷精确入轨控制，将载荷送入卡门线在外空间执行各项科学实验。 | 表内新文案 |
| RES-05.desc | DMSNF_ASP_ReentryThermalProtection.description | 再入走廊、烧蚀层与热结构。没有它，入轨只是一张单程票。 | 大气再入是航天器返航必要的一环。热防护系统由热隔离层和热保护层组成。 | 表内新文案 |
| RES-06.desc | DMSNF_ASP_SatellitePlatform.description | 标准化星体平台：姿控、供电、热控与载荷接口。 | 卫星平台通常根据任务安装子系统，定制化的平台架构支撑起了海量的数据流传。 | 表内新文案 |
| RES-07.desc | DMSNF_ASP_OrbitalCommsNavigation.description | 星间链路与导航星座，让地面知道自己在哪、卫星知道自己在哪。 | 该卫星不仅为全球提供全天候的天基宽带通信，更通过低轨导航增强定位。 | 表内新文案 |
| RES-08.desc | DMSNF_ASP_OrbitalSensingScience.description | 在轨观测平台与遥感数据处理。 | 由多颗不同轨道，不同配置的遥感卫星与地面接收中心组成的庞大网络体系。 | 表内新文案 |
| RES-09.desc | DMSNF_ASP_OrbitalLogisticsHabitation.description | 长期在轨的人与货：补给、居住舱与轮换。 | 由在轨居住舱和环境控制与生命保障系统组成，同时包含各项任务的子系统。 | 表内新文案 |
| RES-10.desc | DMSNF_ASP_ElectricPropulsion.description | 高比冲电推进，慢但省，深空任务的必需品。 | 离子推进系统是与化学推进完全不同的技术路线，主要面向深空作业和轨道基础设施建设。 | 表内新文案 |
| RES-11.desc | DMSNF_ASP_HeavyLiftOrbitalAssembly.description | 把上百吨的东西送上轨道，并在轨道上把它拼起来。 | 超重型火箭负责将百吨级巨型模块突破大气层送进预定轨道，而在轨组装系统则将不同模块拼接为庞大且复杂的作业节点。 | 表内新文案 |
| RES-12.desc | DMSNF_ASP_NuclearThermalPropulsion.description | 把反应堆塞进发动机。效率极高，代价写在另一份文件里。 | 一种用核裂变热能替换化学能的推进方式，提供了化学推进无法企及的高比冲和电推进无法企及的大推力。 | 表内新文案 |
| RES-13.desc | DMSNF_ASP_DeepSpaceOperations.description | 离开行星圈之后的长期任务：导航、维生、通信延迟与返航窗口。 | 由不同的技术体系所构建起在地外空间执行不同类别任务，是正式迈向深空的第一步。 | 表内新文案 |
| BLD-01.desc | DMSNF_EngineTestStand.description | 一座用于发动机静态点火的试车台：混凝土基座、钢制承力架与中央试车工位。研究员可在此完成化学、电推进与热核发动机试车。 | 用于发动机热试车的试车台：研究员在这可以完成化学推进，离子电推进与热核发动机热试车不同的发动机工作。 | 表内新文案 |
| BLD-02.desc | DMSNF_TestStandConsole.description | 火箭试车台的远程操作台。研究员在这里监控试车数据、推进试验进度；点火后的高温与浓烟全在试车台那边，人不必靠近。 | 由多项子系统组成，负责监控发动机的各项详细数据；研究员在这便可执行点火与关机。 | 表内新文案 |
| BLD-03.desc | DMSNF_EngineWreck.description | 脱落的发动机摔在地面上留下的残骸，拆开能捡回一点钢渣，顺便清出地面。 | 脱落的发动机从试车台上飞出摔在地面，回收也许能从中获得点钢渣？ | 表内新文案 |
| BLD-04.desc | DMSNF_LaunchpadS.description | 一个基础的火箭发射台，配备简易燃料储罐与小型导流槽，可容纳1000单位化合燃料。仅能发射运输仓或常规运载火箭。 | 轻型发射工位没有高耸的固定勤务塔，多采用简易桁架结构或牵制释放装置，可发射运输舱或常规运载火箭。 | 表内新文案 |
| BLD-05.desc | DMSNF_LaunchpadL.description | 一座航天发射综合体，包含一座综合辅助塔、大型导流槽与地下燃料库，可容纳3000单位化合燃料。 | 超重型发射工位是复杂且庞大的发射复合，拥有更丰富的加注系统与地下双面导流槽，同时还有大型综合辅助塔。 | 表内新文案 |
| BLD-06.desc | DMSNF_Control_Terminal.description | 轨道设施控制终端。 | 依托综合电子系统与指令与数据处理系统，监控着多项子系统数据以及与来访飞船进行交会对接的授权。 | 表内新文案；去逗号前空格 |
| BLD-07.desc | DMSNF_MassDriver.description | 一座巨大的质量加速器。 | 质量加速器是一座固定在地面的电磁轨道，利用外部电能将载荷直接弹射至轨道或深空。 | 表内新文案 |
| BLD-08.desc | DMSNF_Building_CV3R.description | 由奈良重工研制的运载火箭。它主要负责殖民地与高轨道设施之间的人员轮换、常规补给以及小型卫星的部署，是殖民办公室推广标准化物流体系的关键一环。 | 奈良重工面向殖民地办公室推广的标准所专门开发的轻型运载火箭，主要任务是殖民地与在轨空间站之间的人员轮换，同时负责空间站补给和小型卫星的部署。 | 表内新文案 |
| BLD-09.desc | DMSNF_Building_CV1R.description | 作为殖民舰队装备历史最悠久、技术最成熟的运载火箭，其原型是于地球时期设计的洲际弹道导弹。尽管运力有限且不可回收，但其极高的可靠性和对简陋发射场地的适应性，使其在无数个初生的殖民世界上空划出了第一道航迹。 | 该型火箭是太空竞赛中的早期运载火箭，同时是殖民舰队的联盟号原型火箭，虽然设计落后也早已被殖民舰队淘汰，但凭借部分设计简单所带来的高可靠性，使得成为大部分文明世界跃过卡门线的第一枚箭。 | 表内新文案 |
| RCP-01.desc | DMSNF_Make_SpaceSurveillancePayload.description | 在洁净车间里装配轨道监视载荷：传感器组件、承力结构与接口支架。金属陶瓷需烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 | 在无菌车间内装配轨道监视载荷：传感器组件、承力结构与接口支架。金属陶瓷需经烧结炉炼制；装配间需无菌且无污渍，环境不满足时工序自动暂停，清扫后在加工台手动继续。 | 表内新文案 |
| RCP-02.desc | DMSNF_Make_DataRelayPayload.description | 在洁净车间里装配数据中继载荷：收发信机、天线阵面与电源模块。金属陶瓷需烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 | 在无菌车间里装配数据中继载荷：收发信机、天线阵面与电源模块。核心微波组件的金属陶瓷需经烧结炉炼制；装配间须无菌且无污渍，环境参数超标时工序将自动暂停，清扫后需在加工台手动恢复。 | 表内新文案 |
| RCP-03.desc | DMSNF_Make_SpaceStationModulePayload.description | 在洁净车间里总装太空站模块：加压舱段、对接环与内部支架，体积和重量都按整段在轨总装设计。金属陶瓷需烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 | 在无菌车间里总装空间站模块：加压舱段、对接环与内部支架，其体积与重量均按整段入轨发射与在轨对接要求设计。内部精密组件的金属陶瓷需经高温烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 | 表内新文案；超限 121>120 |

### 2.2 未变更行（54 条）

| 类别 | ID | key / defName.字段 | 最终文本（保持原样） | 说明 |
|---|---|---|---|---|
| 可润色未填 | KEY-005 | DMSNF_AerospaceRequirementsUnmet | 研究条件未满足：{0} | 保持原文，不改 |
| 可润色未填 | KEY-008 | DMSNF_EngineTestStand_NotResearched | 研究未完成 | 保持原文，不改 |
| 可润色未填 | KEY-010 | DMSNF_EngineTestStand_Fixture | 整备 | 保持原文，不改 |
| 可润色未填 | KEY-011 | DMSNF_EngineTestStand_InStock | 库存化合燃料 {0} | 保持原文，不改 |
| 可润色未填 | KEY-012 | DMSNF_EngineTestStand_Progress | 进度 | 保持原文，不改 |
| 可润色未填 | KEY-013 | DMSNF_EngineTestStand_Remaining | 剩余 {0} | 保持原文，不改 |
| 可润色未填 | KEY-015 | DMSNF_EngineTestStand_Fire | 火灾 | 保持原文，不改 |
| 可润色未填 | KEY-016 | DMSNF_EngineTestStand_Explosion | 爆炸 | 保持原文，不改 |
| 可润色未填 | KEY-017 | DMSNF_EngineTestStand_Separation | 脱落 | 保持原文，不改 |
| 可润色未填 | KEY-018 | DMSNF_EngineTestStand_Ready | 就绪 | 保持原文，不改 |
| 可润色未填 | KEY-019 | DMSNF_EngineTestStand_Back | 返回 | 保持原文，不改 |
| 可润色未填 | KEY-020 | DMSNF_EngineTestStand_Confirm | 确认 | 保持原文，不改 |
| 可润色未填 | KEY-021 | DMSNF_EngineTestStand_CancelPrepare | 取消准备 | 保持原文，不改 |
| 可润色未填 | KEY-022 | DMSNF_EngineTestStand_DataCap | 上限 {0} | 保持原文，不改 |
| 可润色未填 | KEY-023 | DMSNF_AerospaceConsole_Gizmo | 空天计划 | 保持原文，不改 |
| 可润色未填 | KEY-024 | DMSNF_AerospaceConsole_GizmoDesc | 选择发动机试车、查看进度与燃料。 | 保持原文，不改 |
| 可润色未填 | KEY-025 | DMSNF_AerospaceConsole_LinkGizmo | 连接试车台 | 保持原文，不改 |
| 可润色未填 | KEY-027 | DMSNF_AerospaceConsole_UnlinkGizmo | 断开连接 | 保持原文，不改 |
| 可润色未填 | KEY-029 | DMSNF_AerospaceConsole_NotLinked | 未连接试车台 | 保持原文，不改 |
| 可润色未填 | KEY-030 | DMSNF_AerospaceConsole_InspectNoLink | 未连接试车台。 | 保持原文，不改 |
| 可润色未填 | KEY-031 | DMSNF_AerospaceConsole_InspectLinked | 已连接：{0}（进度 {1}） | 保持原文，不改 |
| 可润色未填 | KEY-032 | DMSNF_AerospaceConsole_InspectLinkedIdle | 已连接：{0}（空闲） | 保持原文，不改 |
| 可润色未填 | KEY-033 | DMSNF_AerospaceConsole_Linked | 已连接试车台：{0} | 保持原文，不改 |
| 可润色未填 | KEY-034 | DMSNF_AerospaceConsole_NoTarget | 无效的目标。 | 保持原文，不改 |
| 可润色未填 | KEY-036 | DMSNF_AerospaceConsole_ConsoleBusy | 本控制台已连接：{0} | 保持原文，不改 |
| 可润色未填 | KEY-037 | DMSNF_AerospaceConsole_StandBusy | 该试车台已被其它控制台连接（{0}） | 保持原文，不改 |
| 可润色未填 | KEY-038 | DMSNF_EngineTestStand_CancelTest | 取消试车 | 保持原文，不改 |
| 可润色未填 | KEY-039 | DMSNF_AerospaceConsole_StartTest | 开始试车 | 保持原文，不改 |
| 可润色未填 | KEY-041 | DMSNF_AerospaceProgram_Title | 空天计划 · {0} | 保持原文，不改 |
| 可润色未填 | KEY-044 | DMSNF_AerospaceProgram_OperationsLaunchPad | 飞行任务 | 保持原文，不改 |
| 可润色未填 | KEY-047 | DMSNF_AerospaceProgram_Busy | 当前已有进行中的试验 | 保持原文，不改 |
| 可润色未填 | KEY-048 | DMSNF_AerospaceProgram_NeedResearch | 需要研究：{0} | 保持原文，不改 |
| 可润色未填 | KEY-049 | DMSNF_AerospaceProgram_NotStartable | 该活动不能在此开始 | 保持原文，不改 |
| 可润色未填 | KEY-052 | DMSNF_AerospaceProgram_InspectActive | 进行中：{0}（{1}） | 保持原文，不改 |
| 可润色未填 | KEY-054 | DMSNF_AerospaceProgram_InspectConsole | 控制台：{0} | 保持原文，不改 |
| 可润色未填 | KEY-055 | DMSNF_AerospaceProgram_NoStaged | 尚未选定试车 | 保持原文，不改 |
| 可润色未填 | KEY-057 | DMSNF_AerospaceProgram_NotLoaded | 工质尚未加注完成（{0} / {1}） | 保持原文，不改 |
| 可润色未填 | KEY-058 | DMSNF_AerospaceProgram_NotSupplied | 整备件尚未搬齐 | 保持原文，不改 |
| 可润色未填 | KEY-059 | DMSNF_AerospaceProgram_InspectFixture | 整备：{0} {1} / {2}，{3} {4} / {5} | 保持原文，不改 |
| 可润色未填 | KEY-060 | DMSNF_AerospaceProgram_InspectLoading | 装填中：{0}，工质 {1} / {2} | 保持原文，不改 |
| 可润色未填 | KEY-061 | DMSNF_AerospaceProgram_Started | 已开始「{0}」，研究员将自动推进。 | 保持原文，不改 |
| 可润色未填 | KEY-062 | DMSNF_AerospaceProgram_Cancelled | 已取消「{0}」。 | 保持原文，不改 |
| 可润色未填 | KEY-063 | DMSNF_AerospaceProgram_CompletedLetterLabel | 空天试验完成：{0} | 保持原文，不改 |
| 可润色未填 | KEY-073 | DMSNF_Notice_AccidentFire | 火灾 | 保持原文，不改 |
| 可润色未填 | KEY-074 | DMSNF_Notice_AccidentExplosion | 爆炸 | 保持原文，不改 |
| 可润色未填 | KEY-075 | DMSNF_Notice_AccidentSeparation | 脱落 | 保持原文，不改 |
| 可润色未填 | KEY-076 | DMSNF_Notice_EngineCrashLabel | 发动机坠落 | 保持原文，不改 |
| 新文案=原文 | TAB-01.label | DMSNF_AerospaceProgramTab.label | 空天计划 | 无变化，不改 |
| 新文案=原文 | KEY-009 | DMSNF_EngineTestStand_Fuel | 工质 | 无变化，不改 |
| 新文案=原文 | BLD-07.label | DMSNF_MassDriver.label | 质量加速器 | 无变化，不改 |
| 新文案=原文 | KEY-071 | DMSNF_Notice_AccidentLabel | 试车事故：{0} | 无变化，不改 |
| 新文案为空 | RES-04.label | DMSNF_ASP_OrbitalLaunch.label | 轨道运载 | 按确认保留原文 |
| 新文案为空 | KEY-004 | DMSNF_AerospaceResearchLocked | 研究条件未满足 | 按确认保留原文 |
| 勿动 | KEY-007 | DMSNF_EngineTestStand_Meta | {0}　工质 {1} 到 {2} | 含全角空格 U+3000，保护不动 |

### 2.3 暂不处理（41 条，范围不变）

维持 v1 方案 §2.6 的 41 条排除清单：23 条无引用 Keyed、4 条纯格式、14 条活动描述；不修改、不删除。

## 3. 执行批次、顺序与操作

| 批次 | 优先级 | 范围 | 覆盖行数 | 修改数 | 涉及文件 |
|---|---|---|---|---|---|
| B0 | P0 | 确认本方案；冻结基线、备份 12 个文件、建分支/标签 | 144 | 0 | 12 个文件 |
| B1 | P1 | Keyed 消息、提示与信件 | 77 | 26 | DMSNF_General.xml |
| B2 | P1 | 页签/研究项目/活动标签 | 29 | 27 | DMSNF_ResearchTabs.xml、DMSNF_SpaceResearchProjects.xml、DMSNF_AerospaceActivities.xml |
| B3 | P2 | 建筑与配方标签 | 12 | 11 | 7 个 ThingDef XML + DMSNF_SpacePayloadRecipes.xml |
| B4 | P3 | 说明文 | 26 | 26 | 研究/建筑/配方 XML 的 description/generalDescription |
| B5 | P0 | 全量校验 + 实机验收 | 144 | — | 全部 12 个文件 |

操作顺序：
1. B0：记录 `git rev-parse HEAD`；备份 12 个文件；建立新分支（建议 `feat/space-copy-v2-2026-12-21`）；确认本次范围。
2. B1：只写 `DMSNF_General.xml` 中 26 条最终文案；按 key 定位；先做 XML 解析、占位符检查；提交。
3. B2：写 3 个研究/活动 XML 的标签；按 defName+字段定位；提交。
4. B3：写 7 个 ThingDef XML 和配方 XML 的标签；提交。
5. B4：写说明文；核对 `\n\n`、空格、全角引号；提交。
6. B5：按 §4 校验；重启游戏看 S1–S10；确认后再推送。

**实现要求：** 先把 v2 CSV 的「最终文案」当唯一输入；每条写入前校验“当前值=原文”；不要做仓库级字符串全局替换。术语替换必须通过最终文案落盘，因为注释、未使用 Keyed、暂不处理条目里仍可能出现旧词，全局替换会误伤。

## 4. 校验一致性

- **清单回读**：重新解析 12 个 XML，对 144 条按 `key/defName+字段` 取最终文本，与 v2 CSV「最终文案」逐字比较；需 144/144 一致，90 条修改、54 条未变，且无多余改动。
- **术语检查**：主表 144 条最终文本中不含 `火箭试车台`、`试车控制台`、`航天数据`、`试验记录` 四个旧词；41 条暂不处理保持原样。
- **格式检查**：`& < >` 为 0；英文直引号 `"` 为 0；`TAB-01.generalDescription` 保留字面 `\n\n`；`KEY-007` 的全角空格 U+3000 不变；XML 全部可解析。
- **占位符检查**：对比每条修改前后的 `{0}/{1}/{2}` 数量与顺序；全部一致；特别核对 KEY-064+KEY-065 的拼接与 KEY-072 的 `{0}/{1}`。
- **配置校验**：`python tools/validate_config.py` 通过（Keyed 键集合、DefInjected 引用、Translate 键、XML/DefOf 等）。
- **英文回归**：`1.7/Languages/English/` 相关文件哈希前后不变；`1.7/Defs` 只改目标文本，不改 defName、研究前置、解锁物。
- **差异审阅**：`git diff --stat` 只出现 12 个目标文件；逐 hunk 确认没有误改注释、其他语言、暂不处理条目。
- **实机验收**：重启游戏检查 S1–S10；重点看 7 条超限、KEY-006 标题、RES-02 新名/新描述、KEY-064/065 信件、KEY-066/067/068 失败提示、KEY-072 事故信件、BLD-08/09 名称。
- **构建**：本轮仅改 XML，不需要重新编译 DLL；若走发布流程，游戏关闭后再跑 `tools/verify-all.ps1`。

## 5. 回滚方式与风险

- **回滚**：每个批次单独 commit，失败按批次 revert；B0 保留 12 个原文件备份，紧急情况整文件覆盖回滚；单行回滚用 v2 CSV 的「原文（当前中文）」。XML 在启动时读取，回滚后重启游戏。
- **风险 1：英文仍为旧内容。** 本轮不动英文列；RES-02 新名/新描述、四组中文术语与英文 `Rocket Propulsion`、`Test records` 等将不一致，需要后续单独同步。
- **风险 2：术语表已过期。** 原 xlsx 的术语表仍写旧词；本方案把新术语映射登记在 v2 文档中，但未修改原 xlsx。建议后续更新工作簿术语表，避免下一轮再次冲突。
- **风险 3：超限文本。** 共 7 行超限（含术语替换后的 KEY-006），可能溢出；已按你的决定接受，需在实机验收中重点看 S1–S10。
- **风险 4：KEY-028 的机制描述与代码不一致。** 已按你的决定保留新文案；记录为已知风险，不改代码。
- **风险 5：术语语义漂移。** 「试验记录→试验数据」会让测试记录与航天数据两个概念都叫“数据”，且英文仍为 `Test records`；已按全表统一执行。
- **风险 6：未纳入的旧术语。** `暂不处理` 41 条仍保留旧术语，但当前没有界面引用；若将来启用这些条目，需要再做一次术语统一。
- **禁止**：不要全局字符串替换；不要改 `暂不处理`、英文、xlsx 或其它无关文件；不要在没有备份时直接在实机 junction 上改动。

## 6. 待确认

**新增文本：RES-02.desc（已确认）与 TAB-01.generalDescription（验收后重写）。** RES-02.desc 拟定为：

> `发射工位、露天式发动机试车台与加注设施共同构成地面系统。所有推进器都必须先在地面完成试车才能装上飞行器。`

如果你确认这段描述，v2 方案即可执行；如果你希望由文案填写者重新写，请给出定稿后再执行。除此之外，本方案没有未决定的内容。

---
*版本说明：v1 为问题排查/初版规划，本 v2 已按 2026-12-21 的决定定稿。原工作簿与现有文案均未改动。*
