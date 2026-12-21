# DMSNF 空天计划中文文案更新执行报告（2026-12-21）

**执行结果：已按 v2 清单完成全部 90 条文案改动；144 条清单回读一致。2026-12-21 实机验收后，`TAB-01.generalDescription` 已按用户反馈重写，详见 §1.1。**

## 1. 依据与范围

- 依据：`Source/DMSNF/Docs/Copy/DMSNF_SpaceProject_Copy_Update_Plan_v2_2026-12-21.md` 与 `Source/DMSNF/Docs/Copy/DMSNF_SpaceProject_Copy_Update_Plan_Rows_v2_2026-12-21.csv`。
- 工作目录：`D:/ModDev/NewFrontier-public`。
- 范围：仅中文文案（Keyed + Def XML 的 label/description/generalTitle/generalDescription）；不改机制、数值、C# 逻辑、Def 结构、英文、xlsx、暂不处理 41 条。
- **最终定稿核对**：`RES-02.desc` 与用户给定文本逐字一致，未发现方案冲突：

> 发射工位、露天式发动机试车台与加注设施共同构成地面系统。所有推进器都必须先在地面完成试车才能装上飞行器。


### 1.1 实机验收后修订

实机验收后，`TAB-01.generalDescription` 因需体现空天计划的军事、对抗维度而重写；同时不再包含发动机试车与飞行记录等流程说明。最终文案为：

> 空天计划涵盖亚轨道飞行、轨道运载、在轨设施与深空探测。\n\n运载、推进与卫星等研究，既支撑探索，也能把运载火箭用作导弹；航天器之间同样会在轨道上交战。

该修订已同步到游戏文件、v2 方案与 v2 清单；其余 89 条修改和 54 条未修改项不变。

## 2. 改动文件与行数

共改动 **12 个文件、90 条文案、90 行**；`git diff --stat` 为 `90 insertions(+), 90 deletions(-)`。

| 文件 | 改动条数 | 行号 |
|---|---|---|
| 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml | 14 | 33, 45, 70, 82, 94, 106, 118, 130, 154, 166, 178, 202, 216, 228 |
| 1.7/Defs/Research/SpaceProject/DMSNF_ResearchTabs.xml | 2 | 7, 8 |
| 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml | 25 | 6, 7, 22, 23, 37, 38, 62, 88, 89, 114, 115, 139, 140, 163, 164, 189, 190, 215, 216, 240, 241, 271, 272, 298, 299 |
| 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml | 2 | 16, 17 |
| 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineWreck.xml | 2 | 14, 15 |
| 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_TestStandConsole.xml | 2 | 14, 15 |
| 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml | 2 | 6, 7 |
| 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml | 4 | 5, 6, 75, 76 |
| 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_MassDriver.xml | 1 | 6 |
| 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml | 4 | 10, 11, 53, 54 |
| 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml | 6 | 20, 21, 85, 86, 150, 151 |
| 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml | 26 | 239, 240, 241, 246, 247, 252, 259, 276, 277, 278, 279, 283, 284, 285, 286, 291, 293, 301, 305, 317, 329, 331, 337, 338, 340, 345 |

## 3. 逐条对应关系（90 条）

| ID | 文件:行 | 最终文案 |
|---|---|---|
| TAB-01.generalTitle | 1.7/Defs/Research/SpaceProject/DMSNF_ResearchTabs.xml:7 | 空天计划 |
| TAB-01.generalDescription | 1.7/Defs/Research/SpaceProject/DMSNF_ResearchTabs.xml:8 | 空天计划涵盖亚轨道飞行、轨道运载、在轨设施与深空探测。\n\n运载、推进与卫星等研究，既支撑探索，也能把运载火箭用作导弹；航天器之间同样会在轨道上交战。 |
| RES-01.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:6 | 试验有翼航天器 |
| RES-01.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:7 | 可重复使用的有翼航天器：相较于大部可回收火箭来说拥有着更大的运力和便携性。 |
| RES-02.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:22 | 发射工位与发射复合系统 |
| RES-02.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:23 | 发射工位、露天式发动机试车台与加注设施共同构成地面系统。所有推进器都必须先在地面完成试车才能装上飞行器。 |
| RES-03.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:37 | 亚轨道飞行系统 |
| RES-03.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:38 | 亚轨道技术验证与回收试验，将载荷送入卡门线，用于测试各项子系统。 |
| RES-04.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:62 | 有效载荷精确入轨控制，将载荷送入卡门线在外空间执行各项科学实验。 |
| RES-05.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:88 | 再入气动控制系统与热防护系统 |
| RES-05.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:89 | 大气再入是航天器返航必要的一环。热防护系统由热隔离层和热保护层组成。 |
| RES-06.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:114 | 通用卫星平台 |
| RES-06.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:115 | 卫星平台通常根据任务安装子系统，定制化的平台架构支撑起了海量的数据流传。 |
| RES-07.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:139 | 通导一体化星座 |
| RES-07.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:140 | 该卫星不仅为全球提供全天候的天基宽带通信，更通过低轨导航增强定位。 |
| RES-08.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:163 | 遥感卫星星座 |
| RES-08.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:164 | 由多颗不同轨道，不同配置的遥感卫星与地面接收中心组成的庞大网络体系。 |
| RES-09.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:189 | 近地轨道人居基础设施 |
| RES-09.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:190 | 由在轨居住舱和环境控制与生命保障系统组成，同时包含各项任务的子系统。 |
| RES-10.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:215 | 离子电推进系统 |
| RES-10.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:216 | 离子推进系统是与化学推进完全不同的技术路线，主要面向深空作业和轨道基础设施建设。 |
| RES-11.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:240 | 超重型运载与空间在轨组装 |
| RES-11.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:241 | 超重型火箭负责将百吨级巨型模块突破大气层送进预定轨道，而在轨组装系统则将不同模块拼接为庞大且复杂的作业节点。 |
| RES-12.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:271 | 热核推进技术 |
| RES-12.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:272 | 一种用核裂变热能替换化学能的推进方式，提供了化学推进无法企及的高比冲和电推进无法企及的大推力。 |
| RES-13.label | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:298 | 深空作业体系 |
| RES-13.desc | 1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml:299 | 由不同的技术体系所构建起在地外空间执行不同类别任务，是正式迈向深空的第一步。 |
| KEY-001 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:239 | 航天信息数据：{0} / {1} |
| KEY-002 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:240 | 试验数据 |
| KEY-003 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:241 | 缺少试验数据： |
| ACT-02.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:45 | 全系统热试车 |
| ACT-08.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:130 | 电推进系统地面试车 |
| ACT-11.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:178 | 热核全系统地面热试车 |
| KEY-006 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:305 | 露天式发动机试车台 |
| KEY-014 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:317 | 预计航天信息数据获得 |
| KEY-026 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:291 | 点选一座尚未连线的露天式发动机试车台。 |
| KEY-028 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:293 | 试车进入主级工况，发动机正在运行时请勿断开连接，在热试车中断开连接可能会导致发动机失控。 |
| KEY-035 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:301 | 目标不是露天式发动机试车台。 |
| KEY-040 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:329 | 在已准备的试车台进行热试车。 |
| ACT-01.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:33 | 大气层内飞行试验技术 |
| ACT-03.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:70 | 探空火箭飞行试验技术 |
| ACT-04.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:82 | 轨道注入与部署试验技术 |
| ACT-05.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:94 | 在轨定标与真实性检验技术 |
| ACT-06.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:106 | 再入气动热力学与热防护系统验证技术 |
| ACT-07.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:118 | 空间交会与对接技术 |
| ACT-09.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:154 | 大载荷轨道注入发射技术 |
| ACT-10.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:166 | 空间模块在轨组装验证技术 |
| ACT-12.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:202 | 深空探测器综合系统验证技术 |
| ACT-13.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:216 | 航天业务化运行 |
| ACT-14.label | 1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml:228 | 航天器大气层飞行段与在轨运行段 |
| KEY-042 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:246 | 航天信息数据：{0} |
| KEY-043 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:247 | 试验数据：{0} / {1} |
| KEY-045 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:252 | 试验数据 |
| KEY-046 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:259 | 等待 PFL 发射事件中 |
| KEY-050 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:278 | 航天信息数据：{0} |
| KEY-051 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:279 | 试验数据：{0} / {1} |
| KEY-053 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:286 | 未连接试车测控控制台。 |
| KEY-056 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:331 | 受限空间无法点火试车 |
| BLD-01.label | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml:16 | 露天式发动机试车台 |
| BLD-01.desc | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml:17 | 用于发动机热试车的试车台：研究员在这可以完成化学推进，离子电推进与热核发动机热试车不同的发动机工作。 |
| BLD-02.label | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_TestStandConsole.xml:14 | 试车测控控制台 |
| BLD-02.desc | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_TestStandConsole.xml:15 | 由多项子系统组成，负责监控发动机的各项详细数据；研究员在这便可执行点火与关机。 |
| BLD-03.label | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineWreck.xml:14 | 热毁伤部件残骸 |
| BLD-03.desc | 1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineWreck.xml:15 | 脱落的发动机从试车台上飞出摔在地面，回收也许能从中获得点钢渣？ |
| BLD-04.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml:5 | 轻型运载发射工位 |
| BLD-04.desc | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml:6 | 轻型发射工位没有高耸的固定勤务塔，多采用简易桁架结构或牵制释放装置，可发射运输舱或常规运载火箭。 |
| BLD-05.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml:75 | 超重型运载发射工位 |
| BLD-05.desc | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml:76 | 超重型发射工位是复杂且庞大的发射复合，拥有更丰富的加注系统与地下双面导流槽，同时还有大型综合辅助塔。 |
| BLD-06.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml:6 | 在轨综合指挥控制终端 |
| BLD-06.desc | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml:7 | 依托综合电子系统与指令与数据处理系统，监控着多项子系统数据以及与来访飞船进行交会对接的授权。 |
| BLD-07.desc | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_MassDriver.xml:6 | 质量加速器是一座固定在地面的电磁轨道，利用外部电能将载荷直接弹射至轨道或深空。 |
| BLD-08.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml:10 | CV-3「信使」级常规运载火箭 |
| BLD-08.desc | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml:11 | 奈良重工面向殖民地办公室推广的标准所专门开发的轻型运载火箭，主要任务是殖民地与在轨空间站之间的人员轮换，同时负责空间站补给和小型卫星的部署。 |
| BLD-09.label | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml:53 | CV-1「开拓者」级常规运载火箭 |
| BLD-09.desc | 1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml:54 | 该型火箭是太空竞赛中的早期运载火箭，同时是殖民舰队的联盟号原型火箭，虽然设计落后也早已被殖民舰队淘汰，但凭借部分设计简单所带来的高可靠性，使得成为大部分文明世界跃过卡门线的第一枚箭。 |
| RCP-01.label | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml:20 | 高精度天基空间目标监视系统载荷 |
| RCP-01.desc | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml:21 | 在无菌车间内装配轨道监视载荷：传感器组件、承力结构与接口支架。金属陶瓷需经烧结炉炼制；装配间需无菌且无污渍，环境不满足时工序自动暂停，清扫后在加工台手动继续。 |
| RCP-02.label | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml:85 | 中继卫星系统载荷 |
| RCP-02.desc | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml:86 | 在无菌车间里装配数据中继载荷：收发信机、天线阵面与电源模块。核心微波组件的金属陶瓷需经烧结炉炼制；装配间须无菌且无污渍，环境参数超标时工序将自动暂停，清扫后需在加工台手动恢复。 |
| RCP-03.label | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml:150 | 太空实验室舱段模块载荷 |
| RCP-03.desc | 1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml:151 | 在无菌车间里总装空间站模块：加压舱段、对接环与内部支架，其体积与重量均按整段入轨发射与在轨对接要求设计。内部精密组件的金属陶瓷需经高温烧结炉炼制；装配间须铺洁净地面（如无菌地砖）且无污渍，环境不满足时工序会自动暂停，清扫后需在加工台手动恢复。 |
| KEY-064 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:276 | 「{0}」完成，获得 {1} 航天信息数据{2}。 |
| KEY-065 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:277 | ，成功取得试验数据 |
| KEY-066 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:283 | 「{0}」试车失败：试车测控控制台被拆除或摧毁，燃料已损失，未获得数据。 |
| KEY-067 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:284 | 「{0}」试车失败：试车台被拆除或摧毁，燃料已损失，未获得数据。 |
| KEY-068 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:285 | 「{0}」试车失败：试车测控控制台信号丢失，燃料已损失，未获得数据。 |
| KEY-069 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:337 | 试车台加注作业结束：{0} |
| KEY-070 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:338 | 已取消试车准备工作：{0} |
| KEY-072 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:340 | {0} 发生试车事故：{1}。 |
| KEY-077 | 1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml:345 | 发动机从试车台上脱落，正从半空中砸向地面。 |

未修改项：54 条（47 条可润色未填保持原文、4 条新文案=原文、2 条新文案为空保留原文、1 条勿动）；暂不处理 41 条未动。

## 4. 校验结果

### 4.1 构建 / 单测 / 配置校验

- `dotnet build Source/DMSNF/DMSNF.csproj --configuration Release -v:minimal -p:NuGetAudit=false`：**成功，0 个警告，0 个错误**（exit 0）。
- `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj --configuration Release -v:minimal -p:NuGetAudit=false`：**通过 145、失败 0、跳过 0**（exit 0）。
- `python tools/validate_config.py`：**全部通过**（exit 0）。
- 本次 `TAB-01.generalDescription` 验收后重写完成后，以上三项已重新运行，结果相同（构建 0 警告 0 错误、145 项测试通过、配置校验全通过）。

validate_config 输出：

```text
OK: parsed 106 XML files
OK: collected 265 defs from Defs XML
OK: 7 DefOf fields found and present in Defs
OK: 1104 Keyed keys consistent across ['ChineseSimplified', 'English'] (2 lang(s))
OK: 711 Translate() keys checked; all custom keys are declared in Keyed files
OK: 248 DefInjected tags across 2 language(s), all reference existing DefNames
OK: 14 XML enum values match their C# enums
OK: 14 aerospace activities / 13 research projects (11 gated); full-graph data/record reachability OK
INFO: DMSNF test stands alone can finish 1/11 gated projects: DMSNF_ASP_SuborbitalSounding
INFO: gated projects blocked on PFL/vanilla flight events: DMSNF_ASP_DeepSpaceOperations, DMSNF_ASP_ElectricPropulsion, DMSNF_ASP_HeavyLiftOrbitalAssembly, DMSNF_ASP_NuclearThermalPropulsion, DMSNF_ASP_OrbitalCommsNavigation, DMSNF_ASP_OrbitalLaunch, DMSNF_ASP_OrbitalLogisticsHabitation, DMSNF_ASP_OrbitalSensingScience, DMSNF_ASP_ReentryThermalProtection, DMSNF_ASP_SatellitePlatform
OK: 11 procurement bundles / 26 slots reference 44 known catalog entries
OK: About.xml modVersion 0.4.0 matches AssemblyVersion 0.4.0.0, README.md and CHANGELOG.md
OK: 9 LoadFolders entries point to existing paths
OK: 403 XML class references resolve to C# types
OK: 17 external class references matched whitelist
OK: 68 texPath entries resolve to texture files
OK: 13 space research projects avoid SimpleResearchBench
All DMSNF config validation checks passed.
```

### 4.2 自定义清单与约束检查

- 144/144 条目标文本与 v2 CSV「最终文案」逐字一致；90 条标记修改均已生效，54 条未修改项保持原文。
- 主表 144 条最终文本中 `火箭试车台`、`试车控制台`、`航天数据`、`试验记录` 四个旧词出现 0 次。
- `& < >` 0 处；英文直引号 0 处；所有 `{0}/{1}/{2}` 占位符的数量与顺序与原文一致（含 KEY-064+KEY-065 拼接、KEY-072 `{0}/{1}`）。
- `TAB-01.generalDescription` 的字面 `\n\n` 保留；`KEY-007` 的全角空格 U+3000 保留。
- 12 个文件均可被 XML 解析；文件保持 CRLF、无 BOM；构建后无 DLL 或其他二进制改动。

## 5. 仍待处理 / 已知风险

- **实机界面验收未做**：未启动游戏检查 S1–S10（build/test/XML 校验已完成）。
- **英文未同步**：RES-02 新名/新描述与四组中文新术语未同步英文，当前英文仍为旧内容；需后续单独处理。
- **xlsx 术语表未更新**：原工作簿术语表仍写旧词；本次不修改原 xlsx，建议后续回写术语表。
- **超限文本 7 行**（已按决定接受）：RES-05.label、KEY-006、KEY-028、ACT-06.label、ACT-14.label、RCP-01.label、RCP-03.desc。其中 KEY-006 是术语替换后新超限。
- **KEY-028 已知内容风险**：保留表内新文案；其中「主级工况」「发动机失控」在源码中没有对应状态，实际行为仍是试车失败、燃料不退、不发数据。
- **暂不处理 41 条**仍保留旧术语（当前无界面引用）；将来启用时需再统一。

## 6. 方案歧义 / 冲突结论

- `RES-02.desc`：v2 方案已与用户最终定稿同步；无冲突、无需改写。
- `TAB-01.generalDescription`：已按 2026-12-21 实机验收主题要求重写为军事对抗版，并已同步游戏文件、v2 方案与 v2 清单。
- 90 条修改均可唯一定位并写入；无跳过行、无未写入的变更行。
