# The Dead Man's Switch - New Frontier (DMSNF)

「新边疆」是失能机关（The Dead Man's Switch）的拓展模组，聚焦于殖民舰队技术的迭代与在地化融合。模组包含更多工业设备、电力设施、新型材料、机兵单位、武器系统，并增强与殖民舰队交互的内容，同时注重与第三方模组的联动兼容。

## 当前版本

- **Mod 版本：** 0.4.0
- **RimWorld 版本：** 1.7
- **许可证：** GPL v3（见 [LICENSE](LICENSE)）

## 特性简介

- **AutoFacilities**
  - 蓄能缓冲、自动钻井矿机、燃料/电力复合生成设施。
- **Biological / 生化链**
  - 生化材料与菌类/细胞类资源链。
- **ColonialOffice**
  - 殖民办公室一体化联络平台：CPCB 资质评定、特许采办、物资配给、支援服务、配额经济、跑马灯新闻等。
- **Retrofit**
  - 改装组件系统，支持对生产设施与工作台进行自动化、化工、燃烧、切割、人机工学、感应、PID、伺服锤、缝纫、VFD 等改装。
- **SpaceLaunch**
  - 发射台与发射链路：居中燃料口、放置校验补丁、发射/离港特效；火箭建造（含重型线）已移交 PioneerFrameworkLite。
- **SpaceResearch / 空天计划**
  - 空天计划研究页、航天数据与试验记录、火箭试车台与研究员执行链；发动机试车可在试车台推进，飞行任务等待 PFL 飞行事件接入。

## 安装

1. 下载或克隆本仓库到 RimWorld 的 `Mods` 目录。
2. 确保已安装以下依赖：
   - [Harmony](https://github.com/pardeike/HarmonyRimWorld/releases/latest)
   - RimWorld Biotech DLC
   - RimWorld Odyssey DLC
   - [The Dead Man's Switch](https://steamcommunity.com/sharedfiles/filedetails/?id=3121742525)
   - [Fortified Feature Framework](https://github.com/AobaKuma/Fortified-Framework)
3. 在游戏 Mod 列表中启用 DMSNF，并确保其加载顺序在依赖之后。

> **SpaceLaunch 说明**：火箭建造、回收与装配由 [PioneerFrameworkLite](https://github.com/lCNiMiNCL/PioneerFramework) 承接，当前尚未接入；本版本只保留发射台、燃料口补丁与发射/离港特效。

> 仓库中的 `Assemblies/DMSNF.dll` 为提交版 Release 构建。如需从源码自行编译，见 [Source/DMSNF/README_build.md](Source/DMSNF/README_build.md) 与 [CONTRIBUTING.md](CONTRIBUTING.md)。

## 兼容联动

- Combat Extended（CE）
- Vanilla Factions Expanded（VFE）
- Fortifications - Industrial / Citadel
- Cinders of the Embergarden
- Vanilla Expanded Power / Production
- Royalty 相关支援与许可内容

Retrofit 对第三方工作台/设施的兼容范围记录在 [Retrofit_Compatibility_Whitelist.txt](Retrofit_Compatibility_Whitelist.txt)（资料文件，非游戏内加载配置）。

具体加载目录见 `LoadFolders.xml`。

## 贡献

欢迎提交 Issue 与 PR。开发环境、代码风格与 PR 流程请见 [CONTRIBUTING.md](CONTRIBUTING.md)。

## 许可证

本项目以 **GPL v3** 许可证发布，详见 [LICENSE](LICENSE)。
