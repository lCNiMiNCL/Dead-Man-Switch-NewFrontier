# Changelog

本项目版本号以 `About.xml` 的 `modVersion` 为准。

## [Unreleased]


### 新增：轨道自动化系统

- 无 AI 的轨道工作机械体「河姆渡」（`DMSNF_Mech_RailDrone`，空思考树、剥离机械师体系）
- 两层指令网格（主层字节 + 附加层 int）与配套建筑：轨道、装货站、卸货站、干活地板、充电节点、三种道岔（电量/清单/编号判据）、收料仓
- 三条派单路径：普通工作台 = 收料仓供料 + 原版配方 toil；Fortified 半自动台 = 它自己的 `StartBill`/`TickInterval`/`Finish` 账本；原版台 + 自动化改装 = 本 mod 的 `CompAutonomousWorkbench`
- 兼容补丁合集：未完成品创建者、仅限机械体台账、电量需求补挂、技能要求按固定技能等级判定
- 设计说明见 [`Source/DMSNF/Docs/RailAutomation_Introduction.md`](Source/DMSNF/Docs/RailAutomation_Introduction.md)

### 改善：轨道自动化界面

- 道岔配置窗口重做：三个出口各一行、**行标改成语义**（"电量低于设定值" / "清单内" / "编号更小"），右侧用五段选择器选方向；窗口高度改为按内容测算，消掉下半一百多像素的空白
- 收料仓进料过滤窗口重做：加表头三列（物品 / 已存 / 上限）、行分隔线、空列表提示，"移除"与"清空过滤"改用危险色
- 两个窗口都改用 `ColonialOfficeUIUtility` 的规范色板与控件助手（不自建配色）
- **判据输出号（0 / 1 / 2）不再出现在任何玩家可见处**：界面上按语义表达，检视面板也改成按语义列；`DMSNF_RailSwitch_Output` 键因此删除
- 道岔电量阈值加 −/+ 步进（无修饰 ±1、Shift ±10、Ctrl/Cmd ±5，到量程两端置灰）
- 仍未做：机体编号窗口的改造、gizmo 图标（那 5 个按钮目前显示原版洋红色"贴图缺失"占位）、地图内选中可视化、检视面板的朝向/作用格

### 修复：轨道自动化

- 修复普通工作台收尾时原版 `FinishRecipeAndStartStoringProduct` 可能创建 `HaulToCell`、把河姆渡带离轨道并卡在外面的问题：收尾期间临时按 `DropOnFloor` 处理，并在 `finally` 中精确还原 `storeMode` / `storeGroup`
- 修复多仓绑定重构后读档时 `1x1` 收料仓先于 `3x1` 工作台 spawn，`PruneBoundBenches` 误删尚未 spawn 工作台绑定、导致收料仓读档后显示未绑定的问题：反查表重建改到 `PostMapInit`
- 机械孕育账单 `Bill_Mech` 不再进入普通台派单路径


## [0.4.0] - 2026-10-13

### 迁移：RimWorld 1.7

- 构建目标从 `net48` 升级到 `net10.0`，引用程序集切换为 RimWorld 1.7 的 `Assembly-CSharp` / `UnityStubs` / `Waylith`（不再使用 Unity 拆分模块）
- Harmony 升级到 3.0.0.0，Fortified Feature Framework 升级到 1.7 版
- `About.xml` 支持版本改为 1.7，内容目录 `1.6/` 重命名为 `1.7/`，`LoadFolders.xml`、打包与校验脚本同步
- 修复 1.7 引用程序集可空性元数据引入的 18 处 CS86xx 警告；Mod 版本提升到 0.4.0

## [0.3.3] - 2026-09-30

### 新增：自动燃料钻井开工钻探期
- 自动燃料钻井建成后需要 100 钢铁钻探材料，材料到位后进入 3 游戏日钻探期；钻探期不产出燃料、不消耗钨钢。
- 钻探完成后恢复原有燃料产出循环，并重置首批产出倒计时。
- 新增 `DMSNF_DeliverDrillMaterial` Job / WorkGiver 及对应中英文翻译键。
- 对旧存档中的既有钻井不做特殊迁移处理，读档后会按新组件默认状态进入开工流程。

## [0.3.21] - 2026-09-18

### 工程化 / 规范化
- csproj 迁移至 SDK 风格，目标框架升级到 `net48`
- 启用 `Nullable`、确定性构建、`TreatWarningsAsErrors`（Release）
- 新增 GitHub Actions CI：
  - Debug / Release 构建
  - 确定性 Release 校验
  - 已提交 DLL 一致性校验
  - XML / DefOf / 翻译键 / LoadFolders 校验
- 新增 `global.json`、DLL 重建/校验脚本、`validate_config.py`
- 新增 README、CONTRIBUTING、LICENSE（GPL v3）
- 可空引用警告清理至 0
- 新增纯逻辑单元测试项目 `Source/DMSNF.Tests`
- 新增 `.editorconfig` 与测试项目 `dotnet format` 门禁
- 新增发布检查清单与 release 工作流

### 本地化
- 补齐 16 个英文翻译键

### 修复
- 移除 `LoadFolders.xml` 中失效的 `1.6/Royalty` 路径
- 修复季度最后一天提前判违约，导致征购合约无法在季末完成交付与离图结算的问题
- 修复跨季后上一季度违约状态误判为当前季度暂停，导致季度配额发放与周期补货被跳过的问题
- 修复季度首日违约惩罚与季度配额发放顺序竞争，导致新季度配额被违约扣款抵消的问题
- 修复火力支援取消选点仍扣除配额与冷却的问题
- 修复征购收益预览与实际结算取整/军事保底不一致的问题
- 加固征购合同生成数量下限，避免调量到 0 或负数
- 修复物资空投取消选址后购物车丢失与订单残留的问题
- 修复征购物资表未显示已交付/需求进度的问题
- 修复 CPCB 评定范围为空时仍可通过评定的问题
- 将征购收益比例调整改为确定性取整，避免消耗全局随机序列
- 修复征购套餐目录条目在重复 thingDef 下可能反查串位的问题
- 限制 CPCB 制作/运输仓发射记录只统计玩家派系行为

## [0.3.1]

### 既有版本
- 当前发布版本：0.3.1
- 具体历史改动请参见 Git 提交记录。
