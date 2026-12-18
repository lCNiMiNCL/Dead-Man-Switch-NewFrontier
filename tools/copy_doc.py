#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""DMSNF SpaceProject 文案协作文档 —— 导出与回填。

给不会用 Git 的文案合作者：导出 xlsx（一行一个 key），收回后按 key 写回 XML。

用法（仓库根目录）：
    python tools/copy_doc.py export               # 生成 xlsx + preview/*.png
    python tools/copy_doc.py apply --dry-run      # 只检查，不写盘
    python tools/copy_doc.py apply                # 写回 Defs / Keyed

设计要点
- 「原文（当前中文）」列是合并凭据：回填时逐行比对，与当前 XML 不一致就跳过并报冲突，
  避免合作者在旧快照上改的文案覆盖你本地的新改动。
- 只处理中文。英文 DefInjected 一律不动。
- 只把「代码里真有引用」的 key 放进主表；死 key 与不显示的 description 放「暂不处理」。
"""
from __future__ import annotations

import argparse
import re
import sys
import xml.etree.ElementTree as ET
from dataclasses import dataclass
from datetime import date
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
COPY_DIR = ROOT / "Source" / "DMSNF" / "Docs" / "Copy"
XLSX_PATH = COPY_DIR / "DMSNF_SpaceProject_Copy_v1_2026-11-29.xlsx"
PREVIEW_DIR = COPY_DIR / "preview"

DEFS = ROOT / "1.7" / "Defs"
LANG_CN = ROOT / "1.7" / "Languages" / "ChineseSimplified"
LANG_EN = ROOT / "1.7" / "Languages" / "English"
SRC = ROOT / "Source"

TAB_XML = DEFS / "Research/SpaceProject/DMSNF_ResearchTabs.xml"
RESEARCH_XML = DEFS / "Research/SpaceProject/DMSNF_SpaceResearchProjects.xml"
ACTIVITY_XML = DEFS / "Research/SpaceProject/DMSNF_AerospaceActivities.xml"
ITEM_XML = DEFS / "Things_item/SpaceProject/DMSNF_SpaceItem.xml"
RECIPE_XML = DEFS / "Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml"
THING_XMLS = [
    DEFS / "Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml",
    DEFS / "Things_buildings/SpaceProject/EngineTesting/DMSNF_TestStandConsole.xml",
    DEFS / "Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineWreck.xml",
    DEFS / "Things_buildings/SpaceProject/LaunchComplex/DMSNF_LaunchPad.xml",
    DEFS / "Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml",
    DEFS / "Things_buildings/SpaceProject/LaunchComplex/DMSNF_MassDriver.xml",
    DEFS / "Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml",
]

# ---------------------------------------------------------------------------
# 屏幕编号：预览图与主表用同一个编号，换实机截图时按编号替换 PNG 即可
# ---------------------------------------------------------------------------
SCREENS = {
    "S1": "研究页 · 空天计划页签（未选中项目时）",
    "S2": "研究页 · 项目详情",
    "S3": "研究页 · 航天门槛未满足",
    "S4": "火箭试车台 · 选择试车类型",
    "S5": "火箭试车台 · 设定工质 / 加注",
    "S6": "火箭试车台 · 试车中与操纵台",
    "S7": "空天计划窗口 · 发射台",
    "S8": "建造菜单 / 详情卡片",
    "S9": "工作台 · 载荷配方",
    "S10": "信件与顶部提示",
}

# ---------------------------------------------------------------------------
# 各 Def 的语境（合作者看不懂「物流居住」是什么，需要一句话）
# ---------------------------------------------------------------------------
RESEARCH_CTX = {
    "DMSNF_ASP_AtmosphericTestFlight": "空天计划的两个起点之一，前置是电力 / 电池 / 机械加工。本身不解锁建筑，只解锁后续研究。",
    "DMSNF_ASP_RocketPropulsion": "全树地基，也是唯一解锁建筑的项目——研究完才能造火箭试车台。",
    "DMSNF_ASP_SuborbitalSounding": "目前唯一能靠试车台独立走完的门槛（60 数据 + 化学试车记录），并解锁 3 条载荷配方。",
    "DMSNF_ASP_OrbitalLaunch": "第一次真正入轨。前置挂了运输仓与轨道科技，等于「运输舱技术的延伸」。",
    "DMSNF_ASP_ReentryThermalProtection": "与轨道运载并行分叉的一条线，管的是「回得来」。",
    "DMSNF_ASP_SatellitePlatform": "卫星平台是通信、感知两条支线的共同前置，措辞要能当「底座」用。",
    "DMSNF_ASP_OrbitalCommsNavigation": "通信导航星座，电推进的前置。",
    "DMSNF_ASP_OrbitalSensingScience": "在轨遥感支线，与大气试飞并线汇入。",
    "DMSNF_ASP_OrbitalLogisticsHabitation": "长期在轨居住与补给，通向重型运载。",
    "DMSNF_ASP_ElectricPropulsion": "电推进，深空三前置之一；对应试车台的「电推进试车」。",
    "DMSNF_ASP_HeavyLiftOrbitalAssembly": "Spacer 级，需要多分析仪；重型发射与轨道组装的分水岭。",
    "DMSNF_ASP_NuclearThermalPropulsion": "热核推进，Spacer 级；对应「热核发动机试车」。",
    "DMSNF_ASP_DeepSpaceOperations": "全树终点：500 数据 + 深空任务记录。",
}

ACTIVITY_CTX = {
    "DMSNF_Activity_ChemicalEngineTest": "试车台三种试车之一，也是目前唯一真能玩到的（7500 工作 + 200 工质）。",
    "DMSNF_Activity_ElectricPropulsionTest": "试车台侧，10000 工作；前置「通信导航」被 PFL 阻塞，暂时打不开。",
    "DMSNF_Activity_NuclearThermalEngineTest": "试车台侧，12500 工作；前置「重型运载」。",
    "DMSNF_Activity_AtmosphericFlightTest": "发射台只读列表里的一条，由 PFL 飞行事件记录。",
    "DMSNF_Activity_SoundingRocketLaunch": "解锁「轨道运载」用的记录，需要 PFL 的探空火箭。",
    "DMSNF_Activity_OrbitalInsertionDeployment": "入轨记录，卫星平台 / 通信导航 / 感知科学都要它。",
    "DMSNF_Activity_OrbitalPayloadCalibration": "在轨标定，感知科学需要。",
    "DMSNF_Activity_ReentryThermalProtectionTest": "再入试验，热防护与重型运载都要。",
    "DMSNF_Activity_RendezvousDocking": "交会对接，物流居住需要。",
    "DMSNF_Activity_HeavyLift": "重型发射，重型运载需要。",
    "DMSNF_Activity_OrbitalAssembly": "轨道组装，重型运载需要。",
    "DMSNF_Activity_DeepSpaceMission": "深空任务，终点项目需要。",
    "DMSNF_Activity_RoutineSpaceOperation": "日常任务，只发数据、不发记录（记录列没有勾）。",
    "DMSNF_Activity_ShuttleFlight": "穿梭机飞行，同样只发数据、不发记录。",
}

THING_CTX = {
    "DMSNF_EngineTestStand": "4×4 的试车建筑，研究「火箭推进」解锁；玩家最常看到的一座。",
    "DMSNF_TestStandConsole": "远程控制台，研究员站在这里推进试车，不必靠近台体。",
    "DMSNF_EngineWreck": "事故脱落后留下的残骸，拆开只出 1 块钢渣。",
    "DMSNF_LaunchpadS": "小型发射台，只读仪表盘；容纳 1000 化合燃料。",
    "DMSNF_LaunchpadL": "大型发射台，只读仪表盘；容纳 3000 化合燃料。",
    "DMSNF_Control_Terminal": "目前仍挂在轨道自动化（Rail）那条线上，不是空天计划终端。",
    "DMSNF_MassDriver": "质量加速器，描述目前只有一句占位，可以借这次补成完整文案。",
    "DMSNF_Building_CV3R": "奈良重工的常规运载火箭，主打人员轮换 / 补给 / 小卫星。",
    "DMSNF_Building_CV1R": "洲际导弹改的运载火箭，卖点是可靠、对烂发射场也凑合。",
}

RECIPE_CTX = {
    "DMSNF_Make_SpaceSurveillancePayload": "3 条 T1 民用配方之一；机械加工台 + 洁净环境（平均洁净度 ≥ 0.1）。",
    "DMSNF_Make_DataRelayPayload": "同上，材料更省（50 钢 + 5 零部件 + 10 金属陶瓷）。",
    "DMSNF_Make_SpaceStationModulePayload": "体积最大的一条：400 钢 + 30 零部件 + 200 金属陶瓷，12 级手工。",
}

# 研究项目 label 的字数上限放宽到 12；描述 70。
LABEL_LIMIT_RESEARCH = 12
DESC_LIMIT_RESEARCH = 70
LABEL_LIMIT_THING = 12
DESC_LIMIT_THING = 90
LABEL_LIMIT_ROCKET = 20
DESC_LIMIT_ROCKET = 120
LABEL_LIMIT_RECIPE = 14
DESC_LIMIT_RECIPE = 120


@dataclass
class Row:
    rid: str
    action: str          # 需重写 / 可润色 / 勿动 / 跳过
    screen: str
    limit: int
    key: str
    original: str
    context: str
    english: str = ""
    kind: str = ""       # Def 类型 / Keyed
    def_name: str = ""
    field: str = ""
    src: str = ""        # 相对仓库根的源文件
    note: str = ""       # 额外提示（写进语境列）

    @property
    def display(self) -> str:
        return SCREENS.get(self.screen, "")

    @property
    def editable(self) -> bool:
        return self.action in ("需重写", "可润色")


# ---------------------------------------------------------------------------
# 解析
# ---------------------------------------------------------------------------
def parse_defs(path: Path) -> list[ET.Element]:
    root = ET.parse(path).getroot()
    return [el for el in root if el.findtext("defName")]


def def_field(el: ET.Element, field: str) -> str:
    node = el.find(field)
    if node is None or node.text is None:
        return ""
    return node.text


def load_definjected() -> dict[str, str]:
    out: dict[str, str] = {}
    for p in LANG_EN.glob("DefInjected/**/*.xml"):
        if "DefInjected" not in p.parts:
            continue
        for el in ET.parse(p).getroot():
            out[el.tag] = (el.text or "")
    return out


def load_keyed(lang_dir: Path) -> dict[str, str]:
    out: dict[str, str] = {}
    for p in (lang_dir / "Keyed").glob("*.xml"):
        for el in ET.parse(p).getroot():
            out[el.tag] = (el.text or "")
    return out


def code_refs() -> str:
    """把所有 .cs 拼起来，用来判断 key 是否真的被代码引用。"""
    chunks = []
    for p in SRC.rglob("*.cs"):
        try:
            chunks.append(p.read_text(encoding="utf-8-sig", errors="ignore"))
        except OSError:
            continue
    return "\n".join(chunks)


def rel(path: Path) -> str:
    return path.relative_to(ROOT).as_posix()


# ---------------------------------------------------------------------------
# Keyed 元数据：屏幕 / 处理方式 / 字数上限 / 备注
# ---------------------------------------------------------------------------
KEYED_META: dict[str, tuple[str, str, int, str]] = {
    # S3 研究页门槛
    "DMSNF_AerospaceDataRequirement": ("S3", "可润色", 30, "详情面板里的「航天数据：120 / 150」，达标绿、未达标红"),
    "DMSNF_AerospaceTestRecordsHeader": ("S3", "可润色", 8, "详情面板里「试验记录」小标题"),
    "DMSNF_AerospaceTestRecordsMissing": ("S3", "可润色", 20, "锁定按钮 tooltip 的第二段首行"),
    "DMSNF_AerospaceResearchLocked": ("S3", "需重写", 14, "原版「开始研究」按钮被接管后显示的灰字，空间只有一行"),
    "DMSNF_AerospaceRequirementsUnmet": ("S3", "可润色", 40, "条件不够时顶部的气泡提示"),
    # S4 选类型
    "DMSNF_EngineTestStand_Title": ("S4", "可润色", 8, "窗口标题；进入后续步骤后标题会换成活动名"),
    "DMSNF_EngineTestStand_Meta": ("S4", "勿动", 30, "⚠ 含全角空格 U+3000（{0}　工质…），不要改成普通空格"),
    "DMSNF_EngineTestStand_NotResearched": ("S4", "可润色", 8, "行右侧的灰色印章，宽 120px"),
    # S5 设工质
    "DMSNF_EngineTestStand_Fuel": ("S5", "可润色", 6, "⚠ 叫「工质」不叫「燃料」，术语表锁死"),
    "DMSNF_EngineTestStand_Fixture": ("S5", "可润色", 6, "钢铁 + 零部件合称「整备」"),
    "DMSNF_EngineTestStand_InStock": ("S5", "可润色", 20, "后面跟一个数字"),
    "DMSNF_EngineTestStand_ExpectedData": ("S5", "可润色", 20, "下面跟「首次 +60 数据」等"),
    "DMSNF_EngineTestStand_Fire": ("S5", "可润色", 6, "事故名，后面跟百分比"),
    "DMSNF_EngineTestStand_Explosion": ("S5", "可润色", 6, "事故名"),
    "DMSNF_EngineTestStand_Separation": ("S5", "可润色", 6, "事故名：发动机整台飞出去"),
    "DMSNF_EngineTestStand_DataCap": ("S5", "可润色", 12, "重复衰减的累计上限"),
    "DMSNF_EngineTestStand_Progress": ("S5", "可润色", 8, "进度条上方"),
    "DMSNF_EngineTestStand_Remaining": ("S5", "可润色", 12, "「剩余 3.2 h」"),
    "DMSNF_EngineTestStand_Ready": ("S5", "可润色", 6, "状态印章"),
    "DMSNF_EngineTestStand_Back": ("S5", "可润色", 6, "按钮，96px 宽"),
    "DMSNF_EngineTestStand_Confirm": ("S5", "可润色", 6, "按钮"),
    "DMSNF_EngineTestStand_CancelPrepare": ("S5", "可润色", 12, "按钮"),
    "DMSNF_EngineTestStand_CancelTest": ("S6", "可润色", 12, "按钮"),
    # S6 试车中 / 操纵台
    "DMSNF_AerospaceConsole_Gizmo": ("S6", "可润色", 10, "操纵台的 gizmo 按钮"),
    "DMSNF_AerospaceConsole_GizmoDesc": ("S6", "可润色", 24, "gizmo 悬停说明"),
    "DMSNF_AerospaceConsole_LinkGizmo": ("S6", "可润色", 8, "gizmo"),
    "DMSNF_AerospaceConsole_LinkGizmoDesc": ("S6", "可润色", 24, "gizmo 悬停说明"),
    "DMSNF_AerospaceConsole_UnlinkGizmo": ("S6", "可润色", 8, "gizmo"),
    "DMSNF_AerospaceConsole_UnlinkGizmoDesc": ("S6", "需重写", 40, "要讲清「正在试车时断开＝本次失败、燃料不退」"),
    "DMSNF_AerospaceConsole_StartTest": ("S6", "可润色", 10, "gizmo，灰掉时下方会跟原因"),
    "DMSNF_AerospaceConsole_StartTestDesc": ("S6", "需重写", 24, "gizmo 悬停说明"),
    "DMSNF_AerospaceConsole_NotLinked": ("S6", "可润色", 12, "灰按钮上的禁用理由"),
    "DMSNF_AerospaceConsole_InspectNoLink": ("S6", "可润色", 16, "选中操纵台时的一行状态"),
    "DMSNF_AerospaceConsole_InspectLinked": ("S6", "可润色", 24, "后面跟设施名与百分比"),
    "DMSNF_AerospaceConsole_InspectLinkedIdle": ("S6", "可润色", 24, "空闲态"),
    "DMSNF_AerospaceConsole_Linked": ("S6", "可润色", 24, "连接成功时的顶部提示"),
    "DMSNF_AerospaceConsole_NoTarget": ("S6", "可润色", 12, "连接失败：目标无效/认不出来"),
    "DMSNF_AerospaceConsole_NotTestStand": ("S6", "可润色", 20, "点错了建筑"),
    "DMSNF_AerospaceConsole_ConsoleBusy": ("S6", "可润色", 24, "本台已连别的试车台"),
    "DMSNF_AerospaceConsole_StandBusy": ("S6", "可润色", 30, "该台已被别的操纵台占用"),
    # S7 空天计划窗口
    "DMSNF_AerospaceProgram_Title": ("S7", "可润色", 24, "窗口标题，{0} 是设施名"),
    "DMSNF_AerospaceProgram_Data": ("S7", "可润色", 24, "标题下那行统计，和下一行用空格拼接"),
    "DMSNF_AerospaceProgram_Records": ("S7", "可润色", 24, "同上"),
    "DMSNF_AerospaceProgram_OperationsLaunchPad": ("S7", "可润色", 8, "列表小标题"),
    "DMSNF_AerospaceProgram_RecordsHeader": ("S7", "可润色", 8, "下半区小标题"),
    "DMSNF_AerospaceProgram_WaitingPfl": ("S7", "需重写", 20, "每条飞行任务下面那行灰字，会重复十几次，别啰嗦"),
    "DMSNF_AerospaceProgram_Busy": ("S7", "可润色", 20, "禁用理由，窗口与 gizmo 共用"),
    "DMSNF_AerospaceProgram_NeedResearch": ("S7", "可润色", 30, "「需要研究：轨道运载」"),
    "DMSNF_AerospaceProgram_NotStartable": ("S7", "可润色", 20, "禁用理由"),
    "DMSNF_AerospaceProgram_NoStaged": ("S7", "可润色", 20, "禁用理由"),
    "DMSNF_AerospaceProgram_Roofed": ("S7", "需重写", 20, "试车台 16 格有屋顶时拒绝点火"),
    "DMSNF_AerospaceProgram_NotLoaded": ("S7", "可润色", 30, "工质没加满"),
    "DMSNF_AerospaceProgram_NotSupplied": ("S7", "可润色", 20, "整备件没搬齐"),
    "DMSNF_AerospaceProgram_InspectData": ("S7", "可润色", 24, "选中设施时的一行"),
    "DMSNF_AerospaceProgram_InspectRecords": ("S7", "可润色", 24, "同上"),
    "DMSNF_AerospaceProgram_InspectActive": ("S7", "可润色", 30, "同上"),
    "DMSNF_AerospaceProgram_InspectNoConsole": ("S7", "可润色", 16, "试车台没接控制台"),
    "DMSNF_AerospaceProgram_InspectConsole": ("S7", "可润色", 24, "后面跟控制台名"),
    "DMSNF_AerospaceProgram_InspectFixture": ("S7", "可润色", 40, "整备进度，一行里塞两样物品的用量"),
    "DMSNF_AerospaceProgram_InspectLoading": ("S7", "可润色", 40, "装填中的状态行"),
    # S10 信件与提示
    "DMSNF_AerospaceProgram_Started": ("S10", "可润色", 40, "开工时的顶部消息"),
    "DMSNF_AerospaceProgram_Cancelled": ("S10", "可润色", 30, "取消时的顶部消息"),
    "DMSNF_AerospaceProgram_CompletedLetterLabel": ("S10", "可润色", 30, "信件标题"),
    "DMSNF_AerospaceProgram_CompletedLetterText": ("S10", "需重写", 60, "⚠ {2} 是后缀片段（RecordSuffix），禁止调整语序"),
    "DMSNF_AerospaceProgram_RecordSuffix": ("S10", "需重写", 16, "⚠ 拼在上一行句尾，必须是可独立成句的片段"),
    "DMSNF_AerospaceProgram_TestFailedConsole": ("S10", "需重写", 60, "控制台被拆/被毁"),
    "DMSNF_AerospaceProgram_TestFailedStand": ("S10", "需重写", 60, "试车台被拆/被毁"),
    "DMSNF_AerospaceProgram_TestFailedUnlink": ("S10", "需重写", 60, "控制台断连"),
    "DMSNF_Notice_FuelLoaded": ("S10", "可润色", 30, "顶部消息"),
    "DMSNF_Notice_StagingCancelled": ("S10", "可润色", 30, "顶部消息"),
    "DMSNF_Notice_AccidentLabel": ("S10", "可润色", 16, "信件标题"),
    "DMSNF_Notice_AccidentText": ("S10", "需重写", 40, "⚠ {0}=设施名，{1}=事故名，语序受约束"),
    "DMSNF_Notice_AccidentFire": ("S10", "可润色", 6, "事故名，与试车台窗口共用同一个词"),
    "DMSNF_Notice_AccidentExplosion": ("S10", "可润色", 6, "事故名"),
    "DMSNF_Notice_AccidentSeparation": ("S10", "可润色", 6, "事故名"),
    "DMSNF_Notice_EngineCrashLabel": ("S10", "可润色", 12, "信件标题"),
    "DMSNF_Notice_EngineCrashText": ("S10", "需重写", 40, "发动机正从空中砸下来，点信可跳转"),
}

# 纯格式 / 死 key：不进主表
KEYED_SKIP: dict[str, str] = {
    "DMSNF_EngineTestStand_Loaded": "纯格式：{0} / {1}",
    "DMSNF_EngineTestStand_Charge": "纯格式：{0}×",
    "DMSNF_EngineTestStand_FixtureItemLoad": "纯格式：{0} {1} / {2}",
    "DMSNF_EngineTestStand_FixtureItemNeed": "纯格式：{0} ×{1}",
    "DMSNF_AerospaceProgram_Hint": "代码中无引用（0 处），窗口里没用到",
    "DMSNF_AerospaceProgram_Fuel": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_NoFuelTank": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_OperationsTestStand": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Active": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_ActiveShort": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Remaining": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Start": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Cancel": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Close": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Pfl": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Ready": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_NoFuel": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Invalid": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Cost": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_RewardFirst": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_RewardRepeat": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_RewardRecord": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_ConfirmStart": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_ConfirmCancel": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_Gizmo": "代码中无引用（0 处）",
    "DMSNF_AerospaceProgram_GizmoDesc": "代码中无引用（0 处）",
    "DMSNF_AerospaceConsole_NoCandidate": "代码中无引用（0 处）",
}


def _screen_no(code: str) -> int:
    return int(code[1:]) if code and code[1:].isdigit() else 99


_PREFIX_ORDER = {"TAB": 0, "RES": 1, "ACT": 2, "BLD": 3, "RCP": 4, "KEY": 5}
_FIELD_ORDER = {"label": 0, "description": 1, "generalTitle": 2, "generalDescription": 3}


def _rid_key(rid: str) -> tuple[int, int, int]:
    base, _, fld = rid.partition(".")
    pre, _, num = base.partition("-")
    return (_PREFIX_ORDER.get(pre, 9),
            int(num) if num.isdigit() else 0,
            _FIELD_ORDER.get(fld, 2))


def build_rows() -> tuple[list[Row], list[Row]]:
    en = load_definjected()
    en_keyed = load_keyed(LANG_EN)
    cn_keyed = load_keyed(LANG_CN)
    src_text = code_refs()
    rows: list[Row] = []
    skipped: list[Row] = []

    def add_def(rid, kind, path, el, field, screen, limit, ctx, action="需重写"):
        dn = el.findtext("defName") or ""
        original = def_field(el, field)
        if not original:
            return
        rows.append(Row(
            rid=rid, action=action, screen=screen, limit=limit,
            key=f"{dn}.{field}", original=original, context=ctx,
            english=en.get(f"{dn}.{field}", ""), kind=kind,
            def_name=dn, field=field, src=rel(path),
        ))

    # 研究页签
    tab = parse_defs(TAB_XML)[0]
    for fld, lim, ctx in [
        ("label", 8, "研究页顶栏的页签名，只有 8 个字的宽度"),
        ("generalTitle", 20, "页签左侧面板的大标题（Medium 字号，占 50px 高）"),
        ("generalDescription", 80, "大标题下方的说明；⚠ 内含 \\n\\n 两处空行转义，必须保留"),
    ]:
        add_def("TAB-01." + fld, "ResearchTabDef", TAB_XML, tab, fld, "S1", lim, ctx)

    # 研究项目
    projects = parse_defs(RESEARCH_XML)
    for i, el in enumerate(projects, 1):
        dn = el.findtext("defName") or ""
        ctx = RESEARCH_CTX.get(dn, "")
        add_def(f"RES-{i:02d}.label", "ResearchProjectDef", RESEARCH_XML, el, "label",
                "S2", LABEL_LIMIT_RESEARCH, ctx)
        add_def(f"RES-{i:02d}.desc", "ResearchProjectDef", RESEARCH_XML, el, "description",
                "S2", DESC_LIMIT_RESEARCH, ctx)

    # 活动（只取 label：description 当前无界面渲染）
    activities = parse_defs(ACTIVITY_XML)
    for i, el in enumerate(activities, 1):
        dn = el.findtext("defName") or ""
        source = el.findtext("source") or ""
        screen = "S4" if source == "TestStand" else "S7"
        add_def(f"ACT-{i:02d}.label", "AerospaceActivityDef", ACTIVITY_XML, el, "label",
                screen, 14, ACTIVITY_CTX.get(dn, ""))

    # 建筑 / 火箭
    thing_idx = 0
    for path in THING_XMLS:
        for el in parse_defs(path):
            dn = el.findtext("defName") or ""
            thing_idx += 1
            rocket = dn.startswith("DMSNF_Building_")
            add_def(f"BLD-{thing_idx:02d}.label", "ThingDef", path, el, "label", "S8",
                    LABEL_LIMIT_ROCKET if rocket else LABEL_LIMIT_THING,
                    THING_CTX.get(dn, ""))
            add_def(f"BLD-{thing_idx:02d}.desc", "ThingDef", path, el, "description", "S8",
                    DESC_LIMIT_ROCKET if rocket else DESC_LIMIT_THING,
                    THING_CTX.get(dn, ""))

    # 配方
    for i, el in enumerate(parse_defs(RECIPE_XML), 1):
        dn = el.findtext("defName") or ""
        ctx = RECIPE_CTX.get(dn, "")
        add_def(f"RCP-{i:02d}.label", "RecipeDef", RECIPE_XML, el, "label", "S9",
                LABEL_LIMIT_RECIPE, ctx)
        add_def(f"RCP-{i:02d}.desc", "RecipeDef", RECIPE_XML, el, "description", "S9",
                DESC_LIMIT_RECIPE, ctx)

    # Keyed
    k = 0
    for key, text in cn_keyed.items():
        if not re.match(r"DMSNF_(Aerospace|EngineTestStand|Notice)", key):
            continue
        k += 1
        rid = f"KEY-{k:03d}"
        if key in KEYED_SKIP:
            skipped.append(Row(rid=rid, action="跳过", screen="", limit=0, key=key,
                               original=text, context="", english="",
                               kind="Keyed", note=KEYED_SKIP[key]))
            continue
        if key not in KEYED_META:
            raise SystemExit(f"KEYED_META 缺少 {key} 的配置")
        screen, action, limit, note = KEYED_META[key]
        referenced = f'"{key}"' in src_text
        if not referenced:
            skipped.append(Row(rid=rid, action="跳过", screen="", limit=0, key=key,
                               original=text, context="", english="",
                               kind="Keyed", note="代码中无引用（0 处），疑似遗留"))
            continue
        skipped_note = ""
        if key in ("DMSNF_AerospaceProgram_CompletedLetterText",
                   "DMSNF_AerospaceProgram_RecordSuffix",
                   "DMSNF_Notice_AccidentText"):
            skipped_note = "⚠ 语序受拼接约束"
        rows.append(Row(rid=rid, action=action, screen=screen, limit=limit, key=key,
                        original=text, context=note + ("　" + skipped_note if skipped_note else ""),
                        english=en_keyed.get(key, ""), kind="Keyed",
                        src=rel(LANG_CN / "Keyed/DMSNF_General.xml")))

    # 活动 description 当前不显示，放暂不处理
    for i, el in enumerate(activities, 1):
        dn = el.findtext("defName") or ""
        desc = def_field(el, "description")
        if not desc:
            continue
        skipped.append(Row(rid=f"ACT-{i:02d}.desc", action="跳过", screen="", limit=0,
                           key=f"{dn}.description", original=desc, context="",
                           english=en.get(f"{dn}.description", ""),
                           kind="AerospaceActivityDef", def_name=dn,
                           field="description", src=rel(ACTIVITY_XML),
                           note="当前没有任何界面渲染（SpaceProject 下对 .description 零引用）"))

    rows.sort(key=lambda r: (_screen_no(r.screen), _rid_key(r.rid)))
    # Keyed 的 ID 按最终顺序重排，读表时不会跳号；Def 的 ID 保留 XML 顺序便于定位
    n = 0
    for row in rows:
        if row.kind == "Keyed":
            n += 1
            row.rid = f"KEY-{n:03d}"
    return rows, skipped


# ---------------------------------------------------------------------------
# 导出 xlsx
# ---------------------------------------------------------------------------
def est_lines(text: str, col_width: float) -> int:
    """估算换行数：中文按 2 个宽度单位、ASCII 按 1 个。"""
    if not text:
        return 1
    units = sum(2 if ord(ch) > 127 else 1 for ch in str(text))
    return max(1, -(-units // max(1, int(col_width))))


def export_xlsx(rows: list[Row], skipped: list[Row], embed_preview: bool = False) -> Path:
    from openpyxl import Workbook
    from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
    from openpyxl.utils import get_column_letter
    from openpyxl.worksheet.datavalidation import DataValidation

    COPY_DIR.mkdir(parents=True, exist_ok=True)

    head_fill = PatternFill("solid", fgColor="22252B")
    head_font = Font(name="Microsoft YaHei", size=10, bold=True, color="FFFFFF")
    body_font = Font(name="Microsoft YaHei", size=10)
    tech_font = Font(name="Consolas", size=9, color="666666")
    fill_must = PatternFill("solid", fgColor="FFF3D6")   # 需重写
    fill_polish = PatternFill("solid", fgColor="FFFFFF")  # 可润色
    fill_lock = PatternFill("solid", fgColor="EDEDED")    # 勿动
    fill_edit = PatternFill("solid", fgColor="EAF3FF")    # 可编辑区
    thin = Side(style="thin", color="D0D0D0")
    border = Border(left=thin, right=thin, top=thin, bottom=thin)

    wb = Workbook()

    # ---- README ----
    ws = wb.active
    ws.title = "README"
    ws.sheet_view.showGridLines = False
    ws.column_dimensions["A"].width = 4
    ws.column_dimensions["B"].width = 118
    must = sum(1 for r in rows if r.action == "需重写")
    polish = sum(1 for r in rows if r.action == "可润色")
    lock = sum(1 for r in rows if r.action == "勿动")

    lines: list[tuple[str, str]] = [
        ("title", "新边疆 · 空天计划 —— 中文文案填写表"),
        ("sub", f"导出日期 {date.today().isoformat()}　·　共 {len(rows)} 行，其中「需重写」{must} 行、「可润色」{polish} 行、「勿动」{lock} 行"),
        ("gap", ""),
        ("h", "这是什么"),
        ("p", "《新边疆》是一个 RimWorld 模组。这张表里是「空天计划」这条研究线会出现在游戏界面上的全部中文文案，"),
        ("p", "包括研究项目的名字和说明、发动机试车台的操作界面、发射台窗口、载荷配方和事故信件。"),
        ("p", "你要做的是：把「新文案」这一列写成你觉得更好的中文。原有的中文是初稿，不用迁就它。"),
        ("gap", ""),
        ("h", "怎么填"),
        ("p", "1. 只填三列：「新文案」「疑问」「状态」。其余列是给程序用的，改了会出错。"),
        ("p", "2. 一行 = 游戏里的一句话。「处理方式」写着「需重写」的优先写；「可润色」的想改就改，不改也行；"),
        ("p", "   「勿动」的是纯格式或空格陷阱，请保持原样。"),
        ("p", "3. 「预览图」列写着 S1～S10。翻到表格里的「预览图」工作表，每张图用红圈标了对应 key 的位置。"),
        ("p", "4. 拿不准的写到「疑问」列，我会逐条回你；不要在主表里留「（待定）」。"),
        ("p", "5. 写完把「状态」改成「已写」；整行都写完再改，中途别反复改同一行。"),
        ("gap", ""),
        ("h", "红线（违反会导致文本加载失败或排版崩）"),
        ("p", "· 不要出现 & < > 三个符号。引号用「」或“”，不要用英文直引号。"),
        ("p", "· 看到 {0} {1} {2} 原样保留，位置尽量不动——它们是程序替换的占位符。"),
        ("p", "· 看到 \\n 是换行转义，两个字符都要留着，不要换成真换行。"),
        ("p", "· 不要在文案里写具体数值（60 数据、200 燃料、7500 工时），数值会变，文案不跟着变。"),
        ("p", "· 专有名词：CV-1 / CV-3 / PFL / UOSF / DMSNF 一律不译；其余按「术语表」的写法。"),
        ("gap", ""),
        ("h", "文字风格"),
        ("p", "克制、半技术、偶尔一句冷幽默。参考三条已经定稿的句子："),
        ("p", "　火箭推进：化学火箭的燃烧室、喷管与推进剂体系。是所有后续运载方案的基础。"),
        ("p", "　大气再入与热防护：再入走廊、烧蚀层与热结构。没有它，入轨只是一张单程票。"),
        ("p", "　热核推进：把反应堆塞进发动机。效率极高，代价写在另一份文件里。"),
        ("p", "说明文字 2～3 句：第一句讲是什么，第二句讲为什么重要。不要写成产品说明书。"),
        ("gap", ""),
        ("h", "工作表说明"),
        ("p", "· 主表：要填的都在这里，一行一个 key。"),
        ("p", "· 术语表：中英对照 + 哪些词不许换。动笔前先看一眼。"),
        ("p", "· 待确认：你的问题写这里，我在「我的答复」列回。"),
        ("p", "· 变更记录：我合入后会记一笔，你能看到自己写到哪。"),
        ("p", "· 暂不处理：当前用不到的条目，不用管。"),
        ("gap", ""),
        ("h", "预览图说明"),
        ("p", "「预览图」工作表里是 S1～S10，按代码里的真实面板宽度和字号绘制（放大 2 倍渲染，换行位置与"),
        ("p", "游戏内一致），用来判断一句话会不会溢出。图里的文字是「现在的样子」，不是「应该的样子」。"),
        ("p", "另外 preview 文件夹里另存了一份 PNG，方便单独放大看；换成实机截图时编号不变。"),
        ("gap", ""),
        ("h", "交付"),
        ("p", "填完把整个 xlsx 原样发回，文件名不要改。不要新增/删除行，不要合并单元格。"),
    ]
    r = 1
    for kind, text in lines:
        cell = ws.cell(row=r, column=2, value=text)
        cell.alignment = Alignment(vertical="center", wrap_text=True)
        if kind == "title":
            cell.font = Font(name="Microsoft YaHei", size=16, bold=True)
            ws.row_dimensions[r].height = 30
        elif kind == "sub":
            cell.font = Font(name="Microsoft YaHei", size=9, color="777777")
        elif kind == "h":
            cell.font = Font(name="Microsoft YaHei", size=11, bold=True, color="8A4B08")
            ws.row_dimensions[r].height = 22
        elif kind == "gap":
            ws.row_dimensions[r].height = 8
        else:
            cell.font = Font(name="Microsoft YaHei", size=10)
            ws.row_dimensions[r].height = 19
        r += 1

    # ---- 主表 ----
    ws = wb.create_sheet("主表")
    headers = ["ID", "处理方式", "预览图", "字数上限", "key", "原文（当前中文）", "新文案",
               "语境", "疑问", "状态", "显示位置", "现有英文", "类型", "defName", "字段", "已合入"]
    widths = [12, 9, 7, 8, 40, 46, 46, 44, 22, 8, 30, 40, 20, 34, 14, 12]
    for c, (h, w) in enumerate(zip(headers, widths), 1):
        cell = ws.cell(row=1, column=c, value=h)
        cell.fill = head_fill
        cell.font = head_font
        cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        cell.border = border
        ws.column_dimensions[get_column_letter(c)].width = w
    ws.row_dimensions[1].height = 26
    ws.freeze_panes = "A2"

    for i, row in enumerate(rows, start=2):
        vals = [row.rid, row.action, row.screen, row.limit or "", row.key, row.original, "",
                row.context, "", "待写", row.display, row.english, row.kind,
                row.def_name, row.field, ""]
        for c, v in enumerate(vals, 1):
            cell = ws.cell(row=i, column=c, value=v)
            cell.font = body_font if c <= 11 else tech_font
            cell.alignment = Alignment(vertical="top", wrap_text=(c in (5, 6, 8, 12)),
                                       horizontal="center" if c in (1, 2, 3, 4, 10) else "left")
            cell.border = border
            if c == 2:
                cell.fill = {"需重写": fill_must, "可润色": fill_polish, "勿动": fill_lock}.get(row.action, fill_polish)
            elif c == 7 and row.editable:
                cell.fill = fill_edit
            elif c == 9 and row.editable:
                cell.fill = fill_edit
        # 行高按最长的一列估算，避免 Excel 打开时文字被裁掉
        lines = max(est_lines(row.original, widths[5]),
                    est_lines(row.context, widths[7]),
                    est_lines(row.english, widths[11]),
                    est_lines(row.key, widths[4]))
        ws.row_dimensions[i].height = max(16, lines * 14 + 4)

    last = len(rows) + 1
    ws.auto_filter.ref = f"A1:P{last}"
    dv = DataValidation(type="list", formula1='"待写,已写,存疑,建议删除"', allow_blank=False)
    ws.add_data_validation(dv)
    dv.add(f"J2:J{last}")

    # 只锁技术列，把 新文案 / 疑问 / 状态 留给他
    from openpyxl.styles import Protection
    for i in range(2, last + 1):
        for c in range(1, 17):
            cell = ws.cell(row=i, column=c)
            cell.protection = Protection(locked=c not in (7, 9, 10))
    ws.protection.sheet = True
    ws.protection.autoFilter = True
    ws.protection.sort = True
    ws.protection.formatColumns = True

    # ---- 术语表 ----
    ws = wb.create_sheet("术语表")
    ws.column_dimensions["A"].width = 18
    ws.column_dimensions["B"].width = 30
    ws.column_dimensions["C"].width = 60
    for c, h in enumerate(["中文（固定）", "英文（固定，本批不填）", "说明"], 1):
        cell = ws.cell(row=1, column=c, value=h)
        cell.fill = head_fill
        cell.font = head_font
        cell.border = border
    glossary = [
        ("空天计划", "Aerospace Program", "研究页签名，全项目统一，不要写成「太空计划」"),
        ("航天数据", "Aerospace data", "研究门槛资源，试车/任务产出"),
        ("试验记录", "Test records", "完成活动后获得的一次性凭证"),
        ("火箭试车台", "Rocket Engine Test Stand", "建筑名"),
        ("试车控制台", "test stand console", "远程操纵台"),
        ("工质", "Propellant", "⚠ 不要写成「燃料」；试车窗口里统一用这个词"),
        ("整备件", "Fixtures", "钢铁 + 零部件的合称"),
        ("装药", "charge", "窗口里的 ×1.00 倍率"),
        ("化合燃料", "chemfuel", "原版物品，必须沿用官方译名"),
        ("运载火箭", "launch vehicle", ""),
        ("载荷", "payload", ""),
        ("在轨", "on-orbit", "不要写「轨道上」和「在轨」混用"),
        ("再入", "reentry", "不要写「重返大气层」"),
        ("不译", "—", "CV-1 / CV-3 / PFL / UOSF / DMSNF 原样保留"),
    ]
    for i, (a, b, c) in enumerate(glossary, 2):
        for col, v in enumerate([a, b, c], 1):
            cell = ws.cell(row=i, column=col, value=v)
            cell.font = body_font
            cell.alignment = Alignment(vertical="center", wrap_text=True)
            cell.border = border
    ws.freeze_panes = "A2"

    # ---- 待确认 ----
    ws = wb.create_sheet("待确认")
    for c, (h, w) in enumerate(zip(["编号", "位置（key）", "问题", "我的建议", "我的答复"], [8, 40, 50, 50, 50]), 1):
        cell = ws.cell(row=1, column=c, value=h)
        cell.fill = head_fill
        cell.font = head_font
        cell.border = border
        ws.column_dimensions[get_column_letter(c)].width = w

    # ---- 变更记录 ----
    ws = wb.create_sheet("变更记录")
    for c, (h, w) in enumerate(zip(["日期", "谁", "改了什么", "影响行数"], [14, 12, 70, 12]), 1):
        cell = ws.cell(row=1, column=c, value=h)
        cell.fill = head_fill
        cell.font = head_font
        cell.border = border
        ws.column_dimensions[get_column_letter(c)].width = w
    for c, v in enumerate([date.today().isoformat(), "DMSNF", "导出版 v1，基线 commit 见 README", len(rows)], 1):
        cell = ws.cell(row=2, column=c, value=v)
        cell.font = body_font
        cell.border = border

    # ---- 暂不处理 ----
    ws = wb.create_sheet("暂不处理")
    for c, (h, w) in enumerate(zip(["ID", "key", "原文（当前中文）", "原因"], [12, 44, 60, 60]), 1):
        cell = ws.cell(row=1, column=c, value=h)
        cell.fill = head_fill
        cell.font = head_font
        cell.border = border
        ws.column_dimensions[get_column_letter(c)].width = w
    for i, row in enumerate(skipped, 2):
        for c, v in enumerate([row.rid, row.key, row.original, row.note], 1):
            cell = ws.cell(row=i, column=c, value=v)
            cell.font = tech_font if c == 2 else body_font
            cell.alignment = Alignment(vertical="top", wrap_text=(c >= 3))
            cell.border = border
        ws.row_dimensions[i].height = max(16, est_lines(row.original, 60) * 14 + 4)
    ws.freeze_panes = "A2"

    if embed_preview:
        add_preview_sheet(wb, index=2)

    wb.save(XLSX_PATH)
    return XLSX_PATH


def add_preview_sheet(wb, index: int | None = None) -> None:
    """把 preview/*.png 内嵌成一张工作表，让 xlsx 单文件自解释。"""
    from openpyxl.drawing.image import Image as XLImage
    from openpyxl.styles import Font

    ws = wb.create_sheet("预览图", index) if index is not None else wb.create_sheet("预览图")
    ws.sheet_view.showGridLines = False
    ws.column_dimensions["A"].width = 3
    ws.column_dimensions["B"].width = 14

    head = ws.cell(row=1, column=2, value="S1–S10 界面示意图（2× 渲染，换行位置与游戏内一致）")
    head.font = Font(name="Microsoft YaHei", size=13, bold=True)
    ws.row_dimensions[1].height = 26
    ws.cell(row=2, column=2,
            value="图里的文字是「现在的样子」，不是「应该的样子」。红圈编号对应主表「预览图」列。").font = \
        Font(name="Microsoft YaHei", size=9, color="777777")

    row = 4
    for i in range(1, 11):
        code = f"S{i}"
        path = PREVIEW_DIR / f"{code}.png"
        if not path.exists():
            continue
        cap = ws.cell(row=row, column=2, value=f"{code} · {SCREENS.get(code, '')}")
        cap.font = Font(name="Microsoft YaHei", size=11, bold=True, color="8A4B08")
        ws.row_dimensions[row].height = 22
        row += 1

        img = XLImage(str(path))
        scale = 900 / img.width
        img.width = int(img.width * scale)
        img.height = int(img.height * scale)
        img.anchor = f"B{row}"
        ws.add_image(img)
        need = -(-int(img.height) // 20) + 1
        for k in range(need):
            ws.row_dimensions[row + k].height = 15
        row += need


# ---------------------------------------------------------------------------
# 回填
# ---------------------------------------------------------------------------
PLACEHOLDER = re.compile(r"\{\d+\}")


def read_xlsx(path: Path) -> list[dict]:
    from openpyxl import load_workbook
    wb = load_workbook(path)
    ws = wb["主表"]
    headers = [c.value for c in ws[1]]
    idx = {h: i for i, h in enumerate(headers)}
    out = []
    for row in ws.iter_rows(min_row=2, values_only=True):
        if not row or not row[idx["key"]]:
            continue
        out.append({
            "rid": row[idx["ID"]] or "",
            "action": row[idx["处理方式"]] or "",
            "key": str(row[idx["key"]]),
            "original": row[idx["原文（当前中文）"]] or "",
            "new": row[idx["新文案"]] or "",
            "kind": row[idx["类型"]] or "",
            "def_name": row[idx["defName"]] or "",
            "field": row[idx["字段"]] or "",
            "status": row[idx["状态"]] or "",
        })
    return out


def check_text(new: str, old: str, limit: int | None) -> list[str]:
    problems = []
    for ch, name in (("&", "&"), ("<", "<"), (">", ">")):
        if ch in new:
            problems.append(f"含非法字符 {name}")
    if set(PLACEHOLDER.findall(new)) != set(PLACEHOLDER.findall(old)):
        problems.append(f"占位符不一致：原文 {sorted(set(PLACEHOLDER.findall(old)))}，新文 {sorted(set(PLACEHOLDER.findall(new)))}")
    if ("\\n" in old) != ("\\n" in new):
        problems.append("换行转义 \\n 丢失或新增")
    if limit and len(new) > limit:
        problems.append(f"超长：{len(new)} > {limit}")
    if new.strip() != new:
        problems.append("首尾有空格")
    return problems


def apply_rows(rows: list[dict], dry_run: bool, limit_map: dict[str, int]) -> int:
    """返回写入条数。逐条做基线比对。"""
    from openpyxl import load_workbook  # noqa: F401  (确保依赖可用)

    changes: dict[Path, list[tuple[str, str, str]]] = {}
    conflicts, skipped, bad = [], [], []
    written = 0

    for row in rows:
        new = (row["new"] or "").strip()
        if not new:
            continue
        if row["action"] not in ("需重写", "可润色"):
            skipped.append(f'{row["rid"]} {row["key"]}（处理方式={row["action"]}，不参与回填）')
            continue
        problems = check_text(new, row["original"], limit_map.get(row["key"]))
        if problems:
            bad.append(f'{row["rid"]} {row["key"]}：' + "；".join(problems))
            continue

        if row["kind"] == "Keyed":
            path = LANG_CN / "Keyed/DMSNF_General.xml"
            current = keyed_value(path, row["key"])
            if current is None:
                conflicts.append(f'{row["key"]}：Keyed 里找不到该 key')
                continue
            if current != row["original"]:
                conflicts.append(f'{row["key"]}：原文已变\n    表内={row["original"]!r}\n    当前={current!r}')
                continue
            changes.setdefault(path, []).append((row["key"], row["original"], new))
        else:
            path, cur = find_def_field(row["kind"], row["def_name"], row["field"])
            if path is None:
                conflicts.append(f'{row["def_name"]}.{row["field"]}：找不到对应 Def')
                continue
            if cur != row["original"]:
                conflicts.append(f'{row["def_name"]}.{row["field"]}：原文已变\n    表内={row["original"]!r}\n    当前={cur!r}')
                continue
            changes.setdefault(path, []).append(
                ("def", row["def_name"], row["field"], row["original"], new))

    for path, items in changes.items():
        text, had_bom = read_xml(path)
        for item in items:
            if item[0] == "def":
                _, def_name, field, old, new = item
                text = replace_def_field(text, def_name, field, old, new)
            else:
                key, old, new = item
                text = replace_keyed(text, key, old, new)
            written += 1
        if not dry_run:
            write_xml(path, text, had_bom)

    print(f"\n可写入 {written} 条，涉及 {len(changes)} 个文件" + ("（dry-run，未落盘）" if dry_run else ""))
    if conflicts:
        print(f"\n[基线冲突 {len(conflicts)} 条] 这些行在你导出之后被改过，已跳过：")
        for c in conflicts[:40]:
            print("  - " + c)
    if bad:
        print(f"\n[格式不合格 {len(bad)} 条] 已跳过：")
        for b in bad[:40]:
            print("  - " + b)
    if skipped:
        print(f"\n[非回填行 {len(skipped)} 条]")
        for s in skipped[:20]:
            print("  - " + s)
    if dry_run:
        print("\n写入预览：")
        for path, items in changes.items():
            for item in items[:3]:
                print(f"  {rel(path)} :: {item[0]} -> {item[-1][:40]}")
    return written


def read_xml(path: Path) -> tuple[str, bool]:
    raw = path.read_bytes()
    had_bom = raw.startswith(b"\xef\xbb\xbf")
    return raw.decode("utf-8-sig"), had_bom


def write_xml(path: Path, text: str, had_bom: bool) -> None:
    data = text.encode("utf-8")
    if had_bom:
        data = b"\xef\xbb\xbf" + data
    path.write_bytes(data)


def keyed_value(path: Path, key: str) -> str | None:
    text, _ = read_xml(path)
    m = re.search(rf"<{re.escape(key)}>(.*?)</{re.escape(key)}>", text, re.S)
    return m.group(1) if m else None


def replace_keyed(text: str, key: str, old: str, new: str) -> str:
    pattern = re.compile(rf"<{re.escape(key)}>{re.escape(old)}</{re.escape(key)}>")
    if not pattern.search(text):
        # 原文含 XML 实体时逐字符比较会失败，退化为按标签替换
        pattern = re.compile(rf"<{re.escape(key)}>.*?</{re.escape(key)}>", re.S)
    return pattern.sub(f"<{key}>{new}</{key}>", text, count=1)


DEF_FILES = {p for p in DEFS.rglob("*.xml")}


def find_def_field(kind: str, def_name: str, field: str) -> tuple[Path | None, str]:
    for path in DEF_FILES:
        try:
            els = parse_defs(path)
        except ET.ParseError:
            continue
        for el in els:
            if el.findtext("defName") == def_name:
                return path, def_field(el, field)
    return None, ""


def replace_def_field(text: str, def_name: str, field: str, old: str, new: str) -> str:
    """在 defName 之后、下一个 defName 之前替换 <field>。"""
    anchor = f"<defName>{def_name}</defName>"
    i = text.find(anchor)
    if i < 0:
        raise RuntimeError(f"找不到 defName {def_name}")
    j = text.find("<defName>", i + len(anchor))
    block = text[i:j] if j > 0 else text[i:]

    pat = re.compile(rf"<{field}>(.*?)</{field}>", re.S)
    m = pat.search(block)
    if m:
        new_block = block[:m.start()] + f"<{field}>{new}</{field}>" + block[m.end():]
    else:
        # 没有该字段：插到 defName 后面，缩进对齐 defName 行
        line_start = text.rfind("\n", 0, i) + 1
        indent = text[line_start:i]
        new_block = block.replace(anchor, f"{anchor}\n{indent}<{field}>{new}</{field}>", 1)
    return text[:i] + new_block + (text[i + len(block):] if j > 0 else "")


# ---------------------------------------------------------------------------
def main() -> int:
    ap = argparse.ArgumentParser(description="SpaceProject 文案协作文档")
    sub = ap.add_subparsers(dest="cmd", required=True)
    e = sub.add_parser("export", help="生成 xlsx 与预览图")
    e.add_argument("--no-preview", action="store_true")
    a = sub.add_parser("apply", help="把填好的 xlsx 写回 XML")
    a.add_argument("--file", default=str(XLSX_PATH))
    a.add_argument("--dry-run", action="store_true")
    args = ap.parse_args()

    if args.cmd == "export":
        rows, skipped = build_rows()
        if not args.no_preview:
            try:
                sys.path.insert(0, str(Path(__file__).parent))
                import copy_preview
                made = copy_preview.render_all(rows)
                print(f"  预览图 {len(made)} 张 -> {rel(PREVIEW_DIR)}")
            except Exception as ex:  # noqa: BLE001
                print(f"  [警告] 预览图生成失败：{ex}")
        path = export_xlsx(rows, skipped, embed_preview=not args.no_preview)
        print(f"已生成 {rel(path)}（{path.stat().st_size / 1024:.0f} KB，预览图已内嵌）")
        print(f"  主表 {len(rows)} 行：需重写 {sum(1 for r in rows if r.action=='需重写')} / "
              f"可润色 {sum(1 for r in rows if r.action=='可润色')} / "
              f"勿动 {sum(1 for r in rows if r.action=='勿动')}")
        print(f"  暂不处理 {len(skipped)} 行")
        return 0

    items = read_xlsx(Path(args.file))
    rows, _skipped = build_rows()
    limit_map = {r.key: r.limit for r in rows if r.limit}
    apply_rows(items, args.dry_run, limit_map)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
