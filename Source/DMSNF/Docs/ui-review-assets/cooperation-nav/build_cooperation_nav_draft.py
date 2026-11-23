# -*- coding: utf-8 -*-
"""
合作事务页 · 导航骨架设计稿生成器 · V1
=====================================
一份坐标表 → 同时产出 SVG 与 PNG。坐标一律由本脚本打印，文档只抄打印值。

用法：
    python build_cooperation_nav_draft.py a        # 方案 A：左侧 204 竖列 + 频道嵌套
    python build_cooperation_nav_draft.py c        # 方案 C：面板内二级导航行 + 支援页左频道列
    python build_cooperation_nav_draft.py lock     # 封锁态（两方案共用壳层）

依赖：Pillow（不需要浏览器、不需要 cairosvg）。
"""
import base64
import hashlib
import io
import os
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ICON_DIR = os.path.join(HERE, "..", "home-layout", "icons")

VARIANT = (sys.argv[1].strip().lower() if len(sys.argv) > 1 else "a")
_VARS = ("a", "c", "lock", "s1", "s2", "s3", "t", "l", "e")
assert VARIANT in _VARS, "变体只能是 " + " / ".join(_VARS)
SCHEME = {"a": "A", "c": "C", "lock": "Lock", "s1": "S1", "s2": "S2", "s3": "S3",
          "t": "T", "l": "L", "e": "E"}[VARIANT]
VERSION = "V1" + SCHEME
IS_SUPPORT = VARIANT.startswith("s")
IS_CHANNEL = VARIANT in ("t", "l", "e")
NAME = (f"ColonialOffice_Cooperation_Support_{VERSION}" if IS_SUPPORT
        else (f"ColonialOffice_Cooperation_Channels_{VERSION}" if IS_CHANNEL
              else f"ColonialOffice_Cooperation_Nav_{VERSION}"))
OUT_SVG = os.path.join(HERE, NAME + ".svg")
OUT_PNG = os.path.join(HERE, NAME + ".png")

SS = 2
FONT_PATH = r"C:\Windows\Fonts\msyh.ttc"

# ============================== 内容区（只改这里） ==============================
PLATFORM = "殖民办公室一体化联络平台"
COLONY = "晨曦殖民地"
SCOPE_BTN = "基地范围"

TABS = ["主页", "产业概况", "合作事务"]          # 一级：V10 / V29 已定稿
TAB_SELECTED = 2

AFFAIRS = ["资质许可", "物资配给", "任务承接", "特许采办", "支援服务"]   # 二级：Keyed Nav_*
AFFAIRS_SELECTED = 4

CHANNELS = ["军事支援", "商贸联络", "后勤服务", "外部雇佣"]             # 06 §2.5 顺序
CHANNEL_SELECTED = 0

BREADCRUMB = "cf://colony-office/affairs/support/"
FOOTER_LEFT = "区域动态静默中，门户频道待机。"

BRIEF_TITLE = "战斗增援"
BRIEF_DESC = "向指定区域派遣一支地面战斗编队。编队构成与规模可在下文选项中指定。"
GROUP_LABEL = "作战编群"
GROUP_OPTIONS = ["线列", "突击", "机动", "特遣"]
GROUP_SELECTED = 0
TIER_LABEL = "增援规模"
TIER_OPTIONS = ["轻量 1200", "标准 4000", "加强 8000"]
TIER_SELECTED = 1
SELECTION_LABEL = "当前选定"
SELECTION_VALUE = "线列分队"
SELECTION_SUB = "标准 4000"
SUMMARY_LABEL = "编成概要"
SUMMARY_HEAD = ["名称", "定位", "数量"]
SUMMARY_ROWS = 3
COND_LABEL = "当前条件"
COND_ROWS = ["盟友关系", "地图可用", "后勤服务可用", "温度适宜"]
STATUS_OK = "可请求"
COST_LABEL = "舰队关系影响"
COST_VALUE = "−25"
BTN = "请求支援"

LOCK_TITLE = "访问受限"
LOCK_REASON = "您的访问请求已被舰队后勤信息管理系统拒绝。当前殖民地与武装殖民舰队处于敌对关系，门户网站全部事务已暂停。"
LOCK_INFO = [("封锁编号", "FLS-2291"), ("生效时间", "5503 年 春 第 6 天"), ("恢复方法", "外交途径改善关系")]
LOCK_BTN = "联系舰队联络官"
# ==============================================================================

BG, BAND, PANEL, PANEL_HI, PANEL_HOVER = "#060708", "#111215", "#191C21", "#33373F", "#202328"
RECESS = "#101114"
RULE = "#2E323A"
TXT, MUTE, COPPER, WHITE = "#EEF1F5", "#878E98", "#D48C3C", "#FBF9F7"
GREEN, AMBER, DANGER, DISABLED = "#5A7A4A", "#D1B34B", "#FF8F78", "#2A2D34"
GREEN_T = "#85B26F"
MARQUEE = "#4A4E56"
NEAR_BLACK = "#010101"                           # I-28 罩层基底（须比 canvas 更暗）

# ------------------------------- 几何 ---------------------------------
SAFE_X, SAFE_W = 32, 1216
URL_Y, URL_H = 24, 26
HEADER_Y, HEADER_H = 58, 40                      # I-03：58..98
NAV_Y, NAV_H = 106, 32
PANEL_X, PANEL_Y, PANEL_W, PANEL_H = 32, 146, 1216, 518
PANEL_BOTTOM = PANEL_Y + PANEL_H                # 664
FOOTER_LINE_Y, FOOTER_BASE = 672, 688

# I-03：五条带的自报骨架。自检按这张表核对重叠与 8px 间隙。
BANDS = [("URL", URL_Y, URL_Y + URL_H), ("顶栏", HEADER_Y, HEADER_Y + HEADER_H),
         ("导航", NAV_Y, NAV_Y + NAV_H), ("面板", PANEL_Y, PANEL_BOTTOM),
         ("底栏", FOOTER_LINE_Y, FOOTER_LINE_Y + 24)]

TAB_L, TAB_R = SAFE_X, SAFE_X + SAFE_W
TAB_DIVIDERS = (436, 844)
TAB_CENTERS = (234, 640, 1046)
TAB_BASE = NAV_Y + 21

INSET = 16
COL_BOUNDS = [SAFE_X + i * 102 for i in range(13)]

SUB_Y, SUB_H = PANEL_Y, 40                   # 146..186（面板内，非独立带）
SUB_RULE_Y = SUB_Y + SUB_H                      # 186
SUB_CELL_W = 204                                 # 2 个列边界间距：5 格落 32/236/440/644/848，止于 1052，右侧留 2 列
SUB_BASE = SUB_Y + 25

# 页面级 26px 标题（D-01）：面板内左上 x=48。页眉压到 40 后业务页只剩 11/14 两级，
# 这条把 26 级还给页面，并在自己下沿画一条真实分界（上方二级导航行、下方内容区各有内容）。
PAGE_TITLE_X = SAFE_X + 16                      # 48
PAGE_TITLE_BASE = SUB_RULE_Y + 30               # 216
PAGE_TITLE_RULE_Y = PAGE_TITLE_BASE + 16        # 232

C_CONTENT_TOP = PAGE_TITLE_RULE_Y + 8           # 240
RAIL_X, RAIL_W = SAFE_X, 204
CONTENT_X = RAIL_X + RAIL_W + INSET             # 252
CONTENT_W = SAFE_X + SAFE_W - CONTENT_X         # 996

A_RAIL_TOP = PANEL_Y + 8                        # 218
A_ROW_H, A_ROW_GAP = 40, 4
A_CH_H, A_CH_GAP = 36, 4
A_CONTENT_TOP = A_RAIL_TOP

CH_TOP = C_CONTENT_TOP                          # = 内容区起始线
CH_H, CH_GAP = 36, 4
CH_STRIP_W = 4
CH_TEXT_PAD = INSET

BRIEF_PAD = INSET
LINE_S, LINE_T = 22, 17
SECTION_GAP = 10
LABEL_TO_CONTENT = 12
DIVIDER_H = 13
CONTROL_H = 30
CONTROL_GAP = 4
BTN_W, BTN_H = 168, 36
BODY_MAX_W = 476


def b64(path):
    with open(path, "rb") as f:
        return base64.b64encode(f.read()).decode()


ICON_LOGO = b64(os.path.join(ICON_DIR, "logo.png"))

ops = []


def rect(x, y, w, h, fill, alpha=1.0):
    ops.append(("rect", float(x), float(y), float(w), float(h), fill, float(alpha)))


def line(x1, y, x2):
    ops.append(("hline", float(x1), float(y), float(x2)))


def vline(x, y1, y2):
    ops.append(("vline", float(x), float(y1), float(y2)))


def border(x, y, w, h, col=DISABLED):
    ops.append(("border", float(x), float(y), float(w), float(h), col))


def text(x, y, size, fill, s, anchor="start"):
    ops.append(("text", float(x), float(y), size, fill, s, anchor))


def image(x, y, w, h, data):
    ops.append(("img", float(x), float(y), float(w), float(h), data))


_fonts = {}


def _font(size):
    key = size * SS
    if key not in _fonts:
        _fonts[key] = ImageFont.truetype(FONT_PATH, int(round(key)))
    return _fonts[key]


def advance(s, size):
    return _font(size).getlength(s) / SS


def wrap_lines(s, size, max_w):
    rows, cur, out = [], 0.0, ""
    for ch in s:
        w = advance(ch, size)
        if cur + w > max_w:
            rows.append(out)
            out, cur = "", 0.0
        out += ch
        cur += w
    rows.append(out)
    return rows


def wrap_rows(s, size, max_w):
    return len(wrap_lines(s, size, max_w))


def seg_width(total_w, n):
    return (total_w - CONTROL_GAP * (n - 1)) / n


# ------------------------------ 壳层 -----------------------------------
def draw_shell(enabled=True):
    rect(0, 0, 1280, 720, BG)
    line(SAFE_X, URL_Y, TAB_R)
    line(SAFE_X, URL_Y + URL_H, TAB_R)
    text(40, 42, 11, MUTE, BREADCRUMB)
    text(1168, 42, 11, MUTE, "上一页", "end")
    text(1206, 42, 11, MUTE, "主页", "end")
    text(1244, 42, 11, COPPER, "关闭", "end")

    rect(SAFE_X, HEADER_Y, SAFE_W, HEADER_H, BAND)
    line(SAFE_X, HEADER_Y + HEADER_H, TAB_R)
    image(48, 66, 24, 24, ICON_LOGO)
    text(82, 87, 14, TXT, PLATFORM)
    text(1096, 87, 14, TXT, COLONY, "end")
    rect(1120, 66, 112, 24, GREEN if enabled else DISABLED)
    text(1176, 83, 14, WHITE, SCOPE_BTN, "middle")

    rect(SAFE_X, NAV_Y, SAFE_W, NAV_H, BAND)
    line(SAFE_X, NAV_Y, TAB_R)
    line(SAFE_X, NAV_Y + NAV_H, TAB_R)
    for i in range(len(TABS)):
        if enabled and i == TAB_SELECTED:
            left = TAB_L if i == 0 else TAB_DIVIDERS[i - 1]
            right = TAB_R if i == len(TABS) - 1 else TAB_DIVIDERS[i]
            rect(left, NAV_Y, right - left, NAV_H, PANEL_HI)
    for x in TAB_DIVIDERS:
        vline(x, NAV_Y + 7, NAV_Y + 25)
    for i, label in enumerate(TABS):
        col = TXT if (enabled and i == TAB_SELECTED) else (DISABLED if not enabled else MUTE)
        text(TAB_CENTERS[i], TAB_BASE, 14, col, label, "middle")
    if enabled:
        left = TAB_L if TAB_SELECTED == 0 else TAB_DIVIDERS[TAB_SELECTED - 1]
        right = TAB_R if TAB_SELECTED == len(TABS) - 1 else TAB_DIVIDERS[TAB_SELECTED]
        rect(left, NAV_Y + NAV_H - 2, right - left, 2, COPPER)

    line(SAFE_X, FOOTER_LINE_Y, TAB_R)
    text(48, FOOTER_BASE, 11, MARQUEE, FOOTER_LEFT)


def mix(a, b, t):
    """把 b 以 t 的比例混进 a —— 对应代码里的 accent @4% 半透明填充。"""
    a, b = a.lstrip("#"), b.lstrip("#")
    return "#%02X%02X%02X" % tuple(
        int(round(int(a[i:i + 2], 16) * (1 - t) + int(b[i:i + 2], 16) * t)) for i in (0, 2, 4))



SLOT_GREEN = mix(PANEL, GREEN, 0.04)            # 频道行选中底


def draw_subnav():
    """二级导航：5 格 × 2 列（32/236/440/644/848，止于 1052），标签左对齐 +16。
    选中 = 标签宽度的 2px 状态条 + 亮字；不填底、不画格子边——格子边离一级选中板左缘
    （844，gutter 中心）只差 4px，会形成一条看得见的错位缝。"""
    for i, label in enumerate(AFFAIRS):
        x = SAFE_X + i * SUB_CELL_W
        sel = i == AFFAIRS_SELECTED
        text(x + INSET, SUB_BASE, 14, TXT if sel else MUTE, label)
        if sel:
            rect(x + INSET, SUB_RULE_Y - 2, advance(label, 14), 2, COPPER)
    line(SAFE_X, SUB_RULE_Y, TAB_R)


def draw_page_title(label):
    """页面级 26px 标题（D-01）。全站唯一的重音：业务页没有它，就只剩 11/14 两级，
    四个业务页会读成纯表单。标题下沿一条 1px 是真实分界（上是导航行、下是内容区）。"""
    text(PAGE_TITLE_X, PAGE_TITLE_BASE, 26, TXT, label)
    line(SAFE_X, PAGE_TITLE_RULE_Y, TAB_R)


def draw_rail_affairs():
    y = A_RAIL_TOP
    for i, label in enumerate(AFFAIRS):
        sel = i == AFFAIRS_SELECTED
        if sel:
            rect(RAIL_X, y, RAIL_W, A_ROW_H, PANEL_HI)
        text(RAIL_X + INSET, y + A_ROW_H / 2 + 5, 14, TXT if sel else MUTE, label)
        y += A_ROW_H + A_ROW_GAP
    for i, label in enumerate(CHANNELS):
        sel = i == CHANNEL_SELECTED
        if sel:
            rect(RAIL_X, y, RAIL_W, A_CH_H, SLOT_GREEN)
            rect(RAIL_X, y + (A_CH_H - 28) / 2, CH_STRIP_W, 28, GREEN)
        text(RAIL_X + INSET * 2, y + A_CH_H / 2 + 5, 14, TXT if sel else MUTE, label)
        y += A_CH_H + A_CH_GAP
    return y - A_CH_GAP


def draw_rail_channels():
    vline(RAIL_X + RAIL_W, CH_TOP - 8, PANEL_BOTTOM)
    y = CH_TOP
    for i, label in enumerate(CHANNELS):
        sel = i == CHANNEL_SELECTED
        if sel:
            rect(RAIL_X, y, RAIL_W, CH_H, SLOT_GREEN)
            rect(RAIL_X, y + (CH_H - 28) / 2, CH_STRIP_W, 28, GREEN)
        text(RAIL_X + CH_TEXT_PAD, y + CH_H / 2 + 5, 14, TXT if sel else MUTE, label)
        y += CH_H + CH_GAP


# ------------------------------ 简报骨架 -------------------------------
def blocks(content_w):
    """返回 [(kind, label, height)]；高度按「标签行 → 内容 → 段距」累加。

    2026-11-21 版面决定（交接 §7.1 / 本文档 §5）：编成概要移覆层、当前条件移右栏、
    成本与主按钮固定面板右下。三者都不在主叠里，所以主叠只剩六项——
    整叠由 662px 降到 353px，470px 内容窗里放得下。
    """
    body_w = min(content_w - 2 * BRIEF_PAD, BODY_MAX_W)
    desc_rows = wrap_rows(BRIEF_DESC, 14, body_w)
    return [
        ("title", "服务名称", LABEL_TO_CONTENT + LINE_S + SECTION_GAP),
        ("desc", "服务简介", LABEL_TO_CONTENT + desc_rows * LINE_S + SECTION_GAP),
        ("status", "状态", LABEL_TO_CONTENT + LINE_S + SECTION_GAP),
        ("divider", None, DIVIDER_H),
        ("seg", GROUP_LABEL, LABEL_TO_CONTENT + LINE_S + 8 + CONTROL_H + SECTION_GAP),
        ("seg", TIER_LABEL, LABEL_TO_CONTENT + LINE_S + 8 + CONTROL_H + SECTION_GAP),
        ("selection", SELECTION_LABEL, LABEL_TO_CONTENT + LINE_S + SECTION_GAP),
    ], desc_rows


def measure_code_parity(content_w):
    """按 MeasureCombatAidBriefHeight 的项逐项累加（宽度取简报内容宽）。"""
    body_w = min(content_w - 2 * BRIEF_PAD, BODY_MAX_W)
    desc_rows = wrap_rows(BRIEF_DESC, 14, body_w)
    h = 16                                  # MilitaryBriefContentTopPad
    h += LINE_S + 10                        # 标题
    h += desc_rows * LINE_S + 10            # 简介
    h += DIVIDER_H                          # 装饰分隔线
    h += LINE_S + 10 + 22 + 10              # 编群标签 + 分段（SegmentedRowH 22）
    h += LINE_S + 10 + 22 + 10              # 规模标签 + 分段
    h += LINE_S + 10                        # 当前选定
    h += LINE_S + 10                        # 编成概要标签
    h += LINE_T + 6 + SUMMARY_ROWS * (LINE_S + 4) + 4     # 三列表
    h += DIVIDER_H
    h += len(COND_ROWS) * LINE_S            # 条件行
    h += BTN_H + 16                         # 按钮 + 底部内边距
    h += 2 * 20                             # MilitaryBriefInnerPad
    return h, desc_rows


def build_blocks(x0, w, top, bottom):
    """左栏主叠。放不下的整块不画，并且必须报出「丢了哪几块、丢了多少」。

    旧版只画一条琥珀线写「截断 192px」：数字是整叠溢出量，不是实际丢失量——真实情况是
    309px 内容（编成概要＋分隔线＋当前条件＋成本与唯一的「请求支援」按钮）整块消失，
    同时面板底部还空着 117px。读图的人只会以为「差一点点」，所以这里改成按块报名字。
    """
    stack, desc_rows = blocks(w)
    y = top
    for i, (kind, label, h) in enumerate(stack):
        if y + h > bottom:
            dropped = stack[i:]
            rect(x0, bottom - 2, w, 2, AMBER)
            names = "＋".join((lbl or kind) for kind, lbl, _ in dropped)
            text(x0 + w - INSET, bottom - 8, 11, AMBER,
                 f"整块丢弃 {sum(h for _, _, h in dropped)}px（{names}）", "end")
            return y - top, dropped
        line(x0, y, x0 + w)
        if label:
            text(x0, y + LABEL_TO_CONTENT, 11, MUTE, label)
        if kind == "title":
            text(x0, y + LABEL_TO_CONTENT + LINE_S, 14, TXT, BRIEF_TITLE)
        elif kind == "desc":
            body_w = min(w, BODY_MAX_W)
            for j, row in enumerate(wrap_lines(BRIEF_DESC, 14, body_w)):
                text(x0, y + LABEL_TO_CONTENT + LINE_S + j * LINE_S, 14, MUTE, row)
        elif kind == "status":
            text(x0, y + LABEL_TO_CONTENT + LINE_S, 14, GREEN, STATUS_OK)
        elif kind == "seg":
            opts = GROUP_OPTIONS if label == GROUP_LABEL else TIER_OPTIONS
            sel = GROUP_SELECTED if label == GROUP_LABEL else TIER_SELECTED
            cap = 560 if label == GROUP_LABEL else 480
            cw = min(w, cap)
            cy = y + LABEL_TO_CONTENT + LINE_S + 8
            sw = seg_width(cw, len(opts))
            for k, o in enumerate(opts):
                sx = x0 + k * (sw + CONTROL_GAP)
                if k == sel:
                    rect(sx, cy, sw, CONTROL_H, GREEN)
                    text(sx + sw / 2, cy + CONTROL_H / 2 + 5, 11, WHITE, o, "middle")
                else:
                    text(sx + sw / 2, cy + CONTROL_H / 2 + 5, 11, MUTE, o, "middle")
        elif kind == "selection":
            vy = y + LABEL_TO_CONTENT + LINE_S
            text(x0, vy, 14, TXT, SELECTION_VALUE)
            text(x0 + w - INSET, vy, 14, MUTE, SELECTION_SUB, "end")
        y += h
    return y - top, []


def draw_lock():
    """封锁态只表明壳层：一级导航全禁用，二级导航与频道列都不存在。
    封锁页正文沿用 Page_ColonialOfficeBlocked，本轮不改，故不在此虚构。"""
    rect(PANEL_X, PANEL_Y, PANEL_W, PANEL_H, PANEL)
    x, y = SAFE_X + 48, PANEL_Y + 64
    text(x, y, 26, DANGER, LOCK_TITLE)
    line(SAFE_X, PANEL_Y + 92, TAB_R)
    text(x, y + 56, 11, MUTE, "封锁页正文沿用 Page_ColonialOfficeBlocked，本轮不改")


# ------------------------------ 支援页（第二步：内容与三态）------------------------------
SUP_LX, SUP_LW = CONTENT_X, 580                  # 左栏 252..832
SUP_RX, SUP_RW = 848, 400                        # 右栏 848..1248（列边界 9 起点）
SUP_SEG_GAP = 8
SUP_BTN_W, SUP_BTN_H = 168, 36
SUP_BTN_X = SUP_RX + SUP_RW - INSET - SUP_BTN_W  # 1064
SUP_BTN_Y = PANEL_BOTTOM - INSET - SUP_BTN_H     # 612
SUP_ACTION_RULE_Y = SUP_BTN_Y - 16               # 596
SUP_ROW_H = 22
SUP_NAME_BASE = C_CONTENT_TOP + 22               # 262
SUP_DESC_BASE = SUP_NAME_BASE + 30               # 292


def sup_layout(desc_text):
    """支援页/频道页的纵向位置一律从这里取。

    旧版把 SUP_DIV_Y / SUP_COL_Y / SUP_COND_LABEL_BASE / SUP_COND_ROW0 写成字面量
    （356 / 364 / 378 / 400），而 SUP_NAME_BASE 早已改成推导值——两者差 64px，
    于是「简介」与分界线之间留了一个 **102px 的死洞**。这里全部推导，简介行数按实际折行算。
    """
    rows = wrap_lines(desc_text, 14, BODY_MAX_W)
    div_y = SUP_DESC_BASE + max(1, len(rows)) * LINE_S + 14
    col_y = div_y + 8
    return {"rows": rows, "div_y": div_y, "col_y": col_y,
            "cond_label": col_y + 14, "cond_row0": col_y + 36}


def draw_conditions(conds, label_y, row0):
    """右栏条件列表：文字自带成败语义，颜色只标异常项（I-19 双编码）。"""
    text(SUP_RX, label_y, 11, MUTE, COND_LABEL)
    for i, (label, ok) in enumerate(conds):
        text(SUP_RX, row0 + i * SUP_ROW_H, 14, MUTE if ok else AMBER, label)


def draw_action_zone(cost_label, cost_value, btn, enabled=True):
    """底部操作区：通栏分界 + 成本紧贴按钮左侧 + 按钮右下固定。
    支援页与合作事务默认页共用同一套位置，避免同组字段随页面漂移（D-09）。"""
    line(SUP_LX, SUP_ACTION_RULE_Y, SUP_RX + SUP_RW - INSET)
    base = SUP_BTN_Y + SUP_BTN_H / 2 + 5
    val_w = advance(cost_value, 14)
    lab_w = advance(cost_label, 11)
    text(SUP_BTN_X - INSET, base, 14, COPPER, cost_value, "end")
    text(SUP_BTN_X - INSET - val_w - 8 - lab_w, base, 11, MUTE, cost_label)
    if enabled:
        rect(SUP_BTN_X, SUP_BTN_Y, SUP_BTN_W, SUP_BTN_H, GREEN)
        text(SUP_BTN_X + SUP_BTN_W / 2, base, 14, WHITE, btn, "middle")
    else:
        # 禁用态：描边 + 灰字。不用灰块压灰字（代码现状 disabledTextColor 与 disabledBg 同色，字看不见）
        border(SUP_BTN_X, SUP_BTN_Y, SUP_BTN_W, SUP_BTN_H)
        text(SUP_BTN_X + SUP_BTN_W / 2, base, 14, MUTE, btn, "middle")

SUP_STATES = {
    "1": {"status": "可请求", "scol": GREEN, "btn": True,
          "conds": [("地图可用", True), ("后勤服务可用", True), ("温度适宜", True), ("冷却已结束", True)]},
    "2": {"status": "当前合作范围暂不包含该项支援", "scol": AMBER, "btn": False,
          "conds": [("地图可用", True), ("后勤服务可用", True), ("温度适宜", True), ("冷却已结束", True)]},
    "3": {"status": "当前条件尚未满足", "scol": AMBER, "btn": False,
          "conds": [("地图可用", True), ("后勤服务可用", True), ("温度超出范围", False), ("冷却剩余 8 小时", False)]},
}


def draw_support(state):
    """支援页主面板（方案 C 骨架下）。26px 页标题在面板内左上（D-01），六字段按 06 §12.1 落位：
    名称 / 简介 / 状态（含原因）/ 成本 / 条件 / 按钮；编成概要移覆层，不在主面板。
    条件行按 GAP-03 删除「盟友关系」行——关系语义由状态行承担。"""
    st = SUP_STATES[state]
    L = sup_layout(BRIEF_DESC)
    text(SUP_LX, SUP_NAME_BASE, 14, TXT, BRIEF_TITLE)
    line(SUP_LX, L["div_y"], PANEL_X + PANEL_W - INSET)
    for i, row in enumerate(L["rows"]):
        text(SUP_LX, SUP_DESC_BASE + i * LINE_S, 14, MUTE, row)

    def picker(label, options, sel, y):
        text(SUP_LX, y, 11, MUTE, label)
        w = (SUP_LW - SUP_SEG_GAP * (len(options) - 1)) / len(options)
        for i, o in enumerate(options):
            x = SUP_LX + i * (w + SUP_SEG_GAP)
            if i == sel:
                rect(x, y + 8, w, CONTROL_H, GREEN)
                text(x + w / 2, y + 8 + CONTROL_H / 2 + 5, 14, WHITE, o, "middle")
            else:
                text(x + w / 2, y + 8 + CONTROL_H / 2 + 5, 14, MUTE, o, "middle")
        return y + 8 + CONTROL_H + 14

    after_tier = picker(TIER_LABEL, TIER_OPTIONS, TIER_SELECTED,
                        picker(GROUP_LABEL, GROUP_OPTIONS, GROUP_SELECTED, L["cond_label"]))

    # 左栏收尾：状态（06 §12.1 第 3 字段，代码目前没有）
    text(SUP_LX, after_tier, 11, MUTE, "状态")
    text(SUP_LX, after_tier + LINE_S, 14, st["scol"], st["status"])

    draw_conditions(st["conds"], L["cond_label"], L["cond_row0"])
    draw_action_zone(COST_LABEL, COST_VALUE, BTN, st["btn"])


# ------------------------------ 另外三个频道（验证骨架）------------------------------
CH_VARIANTS = {"t": 1, "l": 2, "e": 3}          # 商贸 / 后勤 / 外部

CH_DATA = {
    "t": {"name": "贸易商队",
          "desc": "向武装殖民舰队签发贸易商队通行证。",
          "picker": ("商队档案", ["Bulk Goods Trader", "Combat Supplier", "Exotic Goods Trader"], 0),
          "conds": [("地图温度适宜商队抵达", True), ("商队申请冷却已结束", True)],
          "cost": ("舰队关系影响", "−15"), "btn": "签发此商队通行证", "status": ("可请求", GREEN)},
    "l": {"name": "工人队",
          "desc": "",   # Keyed 无工人队简介键：不编造，留空并在文档登记文案缺口
          "readouts": [("人数", "4"), ("工期", "6 天")],
          "conds": [("许可档案已载入", True), ("配额充足", True), ("冷却已结束", True)],
          "cost": ("配额点数", "−1024"), "btn": "请求支援", "status": ("可请求", GREEN)},
    "e": {"name": "外部雇佣合约",
          "desc": "通过舰队认证的第三方承包商雇佣额外武装力量。合约条款、费用及人员管理由外部中介独立处理，舰队不介入具体合同执行。",
          "rows": [("雇佣武装小队", "浏览并签订新的雇佣合同"),
                   ("管理现有合同", "查看、续约或终止已签订的雇佣合同")]},
}


def draw_channel(kind):
    d = CH_DATA[kind]
    L = sup_layout(d["desc"])
    cl = L["cond_label"]
    text(SUP_LX, SUP_NAME_BASE, 14, TXT, d["name"])
    line(SUP_LX, L["div_y"], PANEL_X + PANEL_W - INSET)
    for i, row in enumerate(L["rows"]):
        text(SUP_LX, SUP_DESC_BASE + i * LINE_S, 14, MUTE, row)

    if kind == "e":
        # 外部区域：VEF 门户，无成本、无条件、无主操作按钮——骨架必须允许「没有操作区」
        y = cl + 6
        for i, (name, sub) in enumerate(d["rows"]):
            text(SUP_LX, y, 14, TXT, name)
            text(SUP_LX, y + 20, 11, MUTE, sub)
            if i < len(d["rows"]) - 1:      # 末行不收线：线下面没内容就是装饰（I-20）
                line(SUP_LX, y + 40, SUP_RX + SUP_RW - INSET)
            y += 56
        return

    if kind == "t":
        # 商队档案：内联分段（≤4 项）。标签是运行时 TraderKindDef.LabelCap，
        # 本机 Core 无中文，中文环境里这几项本身就显示英文——稿里照画，暴露文案缺口。
        label, opts, sel = d["picker"]
        text(SUP_LX, cl, 11, MUTE, label)
        w = (SUP_LW - SUP_SEG_GAP * (len(opts) - 1)) / len(opts)
        for i, o in enumerate(opts):
            x = SUP_LX + i * (w + SUP_SEG_GAP)
            if i == sel:
                rect(x, cl + 8, w, CONTROL_H, GREEN)
                text(x + w / 2, cl + 8 + CONTROL_H / 2 + 5, 14, WHITE, o, "middle")
            else:
                text(x + w / 2, cl + 8 + CONTROL_H / 2 + 5, 14, MUTE, o, "middle")
        text(SUP_LX, cl + 76, 11, MUTE, "状态")
        text(SUP_LX, cl + 98, 14, d["status"][1], d["status"][0])
    else:
        for i, (label, value) in enumerate(d["readouts"]):
            x = SUP_LX + i * 160
            text(x, cl, 11, MUTE, label)
            text(x, cl + 20, 14, TXT, value)
        text(SUP_LX, cl + 72, 11, MUTE, "状态")
        text(SUP_LX, cl + 94, 14, d["status"][1], d["status"][0])

    draw_conditions(d["conds"], cl, L["cond_row0"])

    line(SUP_LX, SUP_ACTION_RULE_Y, SUP_RX + SUP_RW - INSET)
    base = SUP_BTN_Y + SUP_BTN_H / 2 + 5
    label, value = d["cost"]
    val_w = advance(value, 14)
    lab_w = advance(label, 11)
    text(SUP_BTN_X - INSET, base, 14, COPPER, value, "end")
    text(SUP_BTN_X - INSET - val_w - 8 - lab_w, base, 11, MUTE, label)
    bw = max(SUP_BTN_W, advance(d["btn"], 14) + 40)
    bx = SUP_RX + SUP_RW - INSET - bw
    rect(bx, SUP_BTN_Y, bw, SUP_BTN_H, GREEN)
    text(bx + bw / 2, base, 14, WHITE, d["btn"], "middle")


# ------------------------------ 编成概要覆层（变体 c）------------------------------
OV_W, OV_H = 720, 256
OV_X, OV_Y = (1280 - OV_W) // 2, 228            # 居中：280, 228
OV_PAD = 24
OV_TITLE_BASE = OV_Y + OV_PAD + 26              # 278
OV_RULE_Y = OV_TITLE_BASE + 16                  # 294
OV_HEAD_BASE = OV_RULE_Y + 24                   # 318
OV_ROW_TOP = OV_HEAD_BASE + 10                  # 328
OV_ROW_H = 44
OV_MID_X = OV_X + 340                           # 620
OV_FOOT_RULE_Y = OV_ROW_TOP + SUMMARY_ROWS * OV_ROW_H   # 460
overlay_mark = None


def draw_summary_overlay():
    """编成概要覆层：I-27（主面板不滚动 → 变长列表走覆层）+ I-28（罩层 / 居中 / 标题行固定 / 下层禁交互）。

    表体遵 D-10：表头 11 灰、行文本 14、行高 44、列内缩 16、表底必须有收口线。
    行值来自编成 Def，**稿中不虚构**——这里只画结构、留三行空槽，并在面板内注明数据来源。
    """
    global overlay_mark
    rect(0, 0, 1280, 720, NEAR_BLACK, 0.88)     # 全屏罩层；下层一律禁交互
    overlay_mark = len(ops)
    rect(OV_X, OV_Y, OV_W, OV_H, PANEL)
    text(OV_X + OV_PAD, OV_TITLE_BASE, 26, TXT, SUMMARY_LABEL)
    text(OV_X + OV_W - OV_PAD, OV_TITLE_BASE, 14, GREEN_T, "关闭", "end")
    line(OV_X, OV_RULE_Y, OV_X + OV_W)
    text(OV_X + OV_PAD, OV_HEAD_BASE, 11, MUTE, SUMMARY_HEAD[0])
    text(OV_MID_X, OV_HEAD_BASE, 11, MUTE, SUMMARY_HEAD[1])
    text(OV_X + OV_W - OV_PAD, OV_HEAD_BASE, 11, MUTE, SUMMARY_HEAD[2], "end")
    # 表体走 SpecPanelBgRecess（token 表里它的用途就写着「输入框、表体、内嵌区」）：
    # 不加这一层，三行空槽在面板上会读成「一个没做完的空框」。
    rect(OV_X + OV_PAD, OV_ROW_TOP, OV_W - 2 * OV_PAD, SUMMARY_ROWS * OV_ROW_H, RECESS)
    for r in range(SUMMARY_ROWS):
        line(OV_X + OV_PAD, OV_ROW_TOP + r * OV_ROW_H, OV_X + OV_W - OV_PAD)
    line(OV_X + OV_PAD, OV_FOOT_RULE_Y, OV_X + OV_W - OV_PAD)      # 表底收口线
    # 稿注落在面板外：写在面板内会被当成正文读
    text(OV_X, OV_Y + OV_H + 16, 11, MUTE, "稿注：行值由编成 Def 提供，稿中不虚构")


# ------------------------------ 组装 -----------------------------------
draw_shell(enabled=(VARIANT != "lock"))
panel_mark = len(ops)

if VARIANT == "lock":
    draw_lock()
    content_x, content_w, content_top, content_h, drawn, dropped = 0, 0, PANEL_BOTTOM, 0, 0, []
elif IS_SUPPORT:
    rect(PANEL_X, PANEL_Y, PANEL_W, PANEL_H, PANEL)
    draw_subnav()
    draw_page_title(CHANNELS[CHANNEL_SELECTED])
    draw_rail_channels()
    content_top = C_CONTENT_TOP
    content_x, content_w = CONTENT_X, CONTENT_W
    content_h = PANEL_BOTTOM - content_top
    rail_bottom = CH_TOP + len(CHANNELS) * (CH_H + CH_GAP) - CH_GAP
    draw_support(VARIANT[1])
    drawn, dropped = content_h, []
elif IS_CHANNEL:
    rect(PANEL_X, PANEL_Y, PANEL_W, PANEL_H, PANEL)
    CHANNEL_SELECTED = CH_VARIANTS[VARIANT]
    draw_subnav()
    draw_page_title(CHANNELS[CHANNEL_SELECTED])
    draw_rail_channels()
    content_top = C_CONTENT_TOP
    content_x, content_w = CONTENT_X, CONTENT_W
    content_h = PANEL_BOTTOM - content_top
    rail_bottom = CH_TOP + len(CHANNELS) * (CH_H + CH_GAP) - CH_GAP
    draw_channel(VARIANT)
    drawn, dropped = content_h, []
else:
    rect(PANEL_X, PANEL_Y, PANEL_W, PANEL_H, PANEL)
    if VARIANT == "c":
        draw_subnav()
        draw_page_title(CHANNELS[CHANNEL_SELECTED])
        draw_rail_channels()
        content_top = C_CONTENT_TOP
        rail_bottom = CH_TOP + len(CHANNELS) * (CH_H + CH_GAP) - CH_GAP
        content_x, content_w = SUP_LX, SUP_LW
        content_h = PANEL_BOTTOM - content_top
        draw_support("1")                        # 主面板与 s1 同一套几何：c 只多一层覆层
        drawn, dropped = content_h, []
        draw_summary_overlay()
    else:
        rail_bottom = draw_rail_affairs()
        vline(RAIL_X + RAIL_W, A_RAIL_TOP, PANEL_BOTTOM)
        content_top = A_CONTENT_TOP
        content_x, content_w = CONTENT_X, CONTENT_W
        content_h = PANEL_BOTTOM - content_top
        drawn, dropped = build_blocks(content_x, content_w, content_top, PANEL_BOTTOM)

# 超出面板底的部分按视口裁掉（琥珀线标出截断位置）；只裁面板内的绘制，不动壳层
ops[panel_mark:] = [op for op in ops[panel_mark:]
                    if not (op[0] in ("text", "hline", "vline") and op[2] > PANEL_BOTTOM)]

# ------------------------------ SVG 后端 -------------------------------
def esc(s):
    return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def anc(a):
    return ' text-anchor="end"' if a == "end" else (' text-anchor="middle"' if a == "middle" else "")


out = ['<?xml version="1.0" encoding="UTF-8"?>',
       '<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="720" viewBox="0 0 1280 720" '
       'role="img" aria-labelledby="title desc">',
       f'  <title id="title">殖民办公室 · 合作事务导航骨架 {VERSION}</title>',
       f'  <desc id="desc">1280×720 导航骨架稿 {VERSION}；一级导航 3 项，二级导航 {len(AFFAIRS)} 项，'
       f'支援频道 {len(CHANNELS)} 项。内容区 y={content_top}..{PANEL_BOTTOM}，'
       f'主叠已用 {drawn}px，整块丢弃 {len(dropped)} 块。由 build_cooperation_nav_draft.py 生成，勿手改。</desc>',
       '  <defs><style>text { font-family: "Microsoft YaHei", "Segoe UI", Arial, sans-serif; }</style></defs>']
for op in ops:
    k = op[0]
    if k == "rect":
        _, x, y, w, h, fill, al = op
        extra = f' fill-opacity="{al:g}"' if al < 1 else ""
        out.append(f'  <rect x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" fill="{fill}"{extra}/>')
    elif k == "border":
        _, x, y, w, h, col = op
        out.append(f'  <rect x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" fill="none" '
                   f'stroke="{col}" stroke-width="1" shape-rendering="crispEdges"/>')
    elif k == "hline":
        _, x1, y, x2 = op
        out.append(f'  <line x1="{x1:g}" y1="{y:g}" x2="{x2:g}" y2="{y:g}" stroke="{RULE}" '
                   'stroke-width="1" shape-rendering="crispEdges"/>')
    elif k == "vline":
        _, x, y1, y2 = op
        out.append(f'  <line x1="{x:g}" y1="{y1:g}" x2="{x:g}" y2="{y2:g}" stroke="{RULE}" '
                   'stroke-width="1" shape-rendering="crispEdges"/>')
    elif k == "text":
        _, x, y, size, fill, s, a = op
        out.append(f'  <text x="{x:g}" y="{y:g}" font-size="{size}" fill="{fill}"{anc(a)}>{esc(s)}</text>')
    else:
        _, x, y, w, h, data = op
        out.append(f'  <image x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" '
                   f'href="data:image/png;base64,{data}"/>')
out.append('</svg>')
with open(OUT_SVG, "w", encoding="utf-8") as f:
    f.write("\n".join(out) + "\n")

# ------------------------------ PNG 后端 -------------------------------
def rgba(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), int(a))


_cache = {}


def pil_image(data, w, h):
    key = (hashlib.md5(data.encode()).hexdigest(), w, h)
    if key not in _cache:
        im = Image.open(io.BytesIO(base64.b64decode(data))).convert("RGBA")
        _cache[key] = im.resize((int(w * SS), int(h * SS)), Image.LANCZOS)
    return _cache[key]


PIL_ANCHOR = {"start": "ls", "end": "rs", "middle": "ms"}
canvas = Image.new("RGBA", (1280 * SS, 720 * SS), rgba(BG))
draw = ImageDraw.Draw(canvas)
for op in ops:
    k = op[0]
    if k == "rect":
        _, x, y, w, h, fill, al = op
        if al >= 1:
            draw.rectangle([x * SS, y * SS, (x + w) * SS - 1, (y + h) * SS - 1], fill=rgba(fill))
        else:
            # 半透明罩层必须走 alpha_composite：直接 draw.rectangle 会覆盖像素而不是混合
            layer = Image.new("RGBA", (int(w * SS), int(h * SS)), rgba(fill, round(al * 255)))
            canvas.alpha_composite(layer, (int(x * SS), int(y * SS)))
    elif k == "border":
        _, x, y, w, h, col = op
        draw.rectangle([x * SS, y * SS, (x + w) * SS - 1, (y + h) * SS - 1], outline=rgba(col), width=SS)
    elif k == "hline":
        _, x1, y, x2 = op
        draw.line([x1 * SS, y * SS, (x2 - 1) * SS, y * SS], fill=rgba(RULE), width=SS)
    elif k == "vline":
        _, x, y1, y2 = op
        draw.line([x * SS, y1 * SS, x * SS, (y2 - 1) * SS], fill=rgba(RULE), width=SS)
    elif k == "text":
        _, x, y, size, fill, s, a = op
        draw.text((x * SS, y * SS), s, font=_font(size), fill=rgba(fill), anchor=PIL_ANCHOR[a])
    else:
        _, x, y, w, h, data = op
        canvas.alpha_composite(pil_image(data, w, h), (int(x * SS), int(y * SS)))
canvas.convert("RGB").resize((1280, 720), Image.LANCZOS).save(OUT_PNG, "PNG")

# ------------------------------ 打印坐标 -------------------------------
p = print
p(f"== {NAME} ==")
p(f"[nav1]  band {TAB_L}..{TAB_R} y{NAV_Y}..{NAV_Y + NAV_H} | dividers {TAB_DIVIDERS} | "
  f"centers {TAB_CENTERS} | base {TAB_BASE} | selected "
  f"{TAB_L if TAB_SELECTED == 0 else TAB_DIVIDERS[TAB_SELECTED - 1]}.."
  f"{TAB_R if TAB_SELECTED == len(TABS) - 1 else TAB_DIVIDERS[TAB_SELECTED]}")
if VARIANT == "c" or IS_SUPPORT or IS_CHANNEL:
    p(f"[nav2]  row y{SUB_Y}..{SUB_RULE_Y} | cell {SUB_CELL_W} × {len(AFFAIRS)} → "
      f"ends {SAFE_X + SUB_CELL_W * len(AFFAIRS)} | label x "
      f"{[SAFE_X + i * SUB_CELL_W + INSET for i in range(len(AFFAIRS))]} | base {SUB_BASE}")
    p(f"[nav2]  选中状态条 2px 落 {SUB_RULE_Y - 2}..{SUB_RULE_Y} | 频道选中底 {SLOT_GREEN} = SpecMilitaryButton 4% over SpecPanelBg")
    p(f"[title] 26px 页标题 x{PAGE_TITLE_X} base {PAGE_TITLE_BASE}"
      f"（{CHANNELS[CHANNEL_SELECTED]}）| 下沿分界 y{PAGE_TITLE_RULE_Y} | 内容起 {C_CONTENT_TOP}")
    p(f"[rail]  x{RAIL_X}..{RAIL_X + RAIL_W} | edge vline {RAIL_X + RAIL_W} y{CH_TOP - 8}..{PANEL_BOTTOM} "
      f"| rows {CH_H}+{CH_GAP} from {CH_TOP} | bottom {rail_bottom}")
if VARIANT == "a":
    p(f"[rail]  x{RAIL_X}..{RAIL_X + RAIL_W} | affairs rows {A_ROW_H}+{A_ROW_GAP} from {A_RAIL_TOP} "
      f"| channel rows {A_CH_H}+{A_CH_GAP} indent {INSET} | bottom {rail_bottom}")
if IS_SUPPORT or IS_CHANNEL:
    L = sup_layout(BRIEF_DESC if IS_SUPPORT else CH_DATA[VARIANT]["desc"])
    p(f"[content] x{content_x}..{content_x + content_w} y{content_top}..{PANEL_BOTTOM} (h {content_h})")
    p(f"[head]   名称 base {SUP_NAME_BASE} | 简介 base {SUP_DESC_BASE}"
      f"（{len(L['rows'])} 行，行长 {BODY_MAX_W}）| 分界 y{L['div_y']}")
    p(f"[left]   x{SUP_LX}..{SUP_LX + SUP_LW} | 条件区起 y{L['col_y']} | 编群 label {L['cond_label']}"
      f" ctrl {L['cond_label'] + 8}..{L['cond_label'] + 8 + CONTROL_H}"
      f" | 规模 label {L['cond_label'] + 52} ctrl {L['cond_label'] + 60}..{L['cond_label'] + 60 + CONTROL_H}")
    p(f"[left]   状态 label {L['cond_label'] + 104} 值 {L['cond_label'] + 126}")
    p(f"[right]  x{SUP_RX}..{SUP_RX + SUP_RW} | 条件 label {L['cond_label']} 行 "
      f"{[L['cond_row0'] + i * SUP_ROW_H for i in range(4)]}")
    p(f"[action] 分界 y{SUP_ACTION_RULE_Y} | 成本 base {SUP_BTN_Y + SUP_BTN_H / 2 + 5:g} "
      f"| 按钮 {SUP_BTN_X:g},{SUP_BTN_Y}..{SUP_BTN_X + SUP_BTN_W:g},{SUP_BTN_Y + SUP_BTN_H}")
elif VARIANT == "c":
    p(f"[content] 左栏 x{SUP_LX}..{SUP_LX + SUP_LW} | 右栏 x{SUP_RX}..{SUP_RX + SUP_RW}"
      f" | y{content_top}..{PANEL_BOTTOM} (h {content_h})")
    p(f"[overlay] 罩层 {NEAR_BLACK}@0.88 覆盖 0,0..1280,720（下层全部禁交互，I-28）")
    p(f"[overlay] 面板 {OV_X},{OV_Y} {OV_W}×{OV_H} | 标题 26 base {OV_TITLE_BASE}"
      f" | 横线 y{OV_RULE_Y} | 表头 base {OV_HEAD_BASE}"
      f" | 行线 {[OV_ROW_TOP + r * OV_ROW_H for r in range(SUMMARY_ROWS)]}"
      f" | 收口 y{OV_FOOT_RULE_Y} | 内缩 {OV_PAD}")
elif VARIANT != "lock":
    stack_a, rows = blocks(content_w)
    parity, _rows = measure_code_parity(content_w)
    p(f"[content] x{content_x}..{content_x + content_w} (w {content_w}) y{content_top}..{PANEL_BOTTOM} "
      f"(h {content_h})")
    p(f"[brief]  主叠 {drawn}px | 整叠 {sum(h for _, _, h in stack_a)}px | 代码口径 {parity}px "
      f"| 丢弃 {len(dropped)} 块")
    p(f"[text]   desc rows {rows} at body width {min(content_w - 2 * BRIEF_PAD, BODY_MAX_W)}")
else:
    p("[lock]  nav1 disabled | no nav2 | no rail | panel = 访问受限（正文不在本轮范围）")
p(f"[skel]  " + " | ".join(f"{n} {a0}..{a1}({a1 - a0})" for n, a0, a1 in BANDS))
p(f"[footer] line {FOOTER_LINE_Y} text {FOOTER_BASE}")

# ------------------------------ 自检输出 -------------------------------
sizes = sorted({op[3] for op in ops if op[0] == "text"})
tokens = {BG, BAND, PANEL, PANEL_HI, PANEL_HOVER, RULE, TXT, MUTE, COPPER, RECESS,
          WHITE, GREEN, AMBER, DANGER, DISABLED, MARQUEE, SLOT_GREEN, GREEN_T, NEAR_BLACK}
used = {op[5] for op in ops if op[0] == "rect"} | {op[4] for op in ops if op[0] == "text"}
dots = [op[5] for op in ops if op[0] == "text" and "·" in op[5]]
issues = []
# I-03 / I-07：五条带按序排布，带与带之间必须恰好留 8px 画布。带高了会把间隙吃掉、
# 甚至压到邻带上——那种错在图上看起来"只是挤了"，量出来才知道骨架没落地。
for (na, a0, a1), (nb, b0, b1) in zip(BANDS, BANDS[1:]):
    if a1 > b0:
        issues.append(f"骨架重叠 {na} {a0}..{a1} 压到 {nb} {b0}..{b1}（I-03）")
    elif b0 - a1 != 8:
        issues.append(f"骨架间隙 {na}→{nb} = {b0 - a1}px，应为 8（I-07）")

# 26 级：业务页必须有且只有一个页面级标题。页眉压到 40 之后业务页只剩 11/14 两级，
# 没有 26 级就没有落点；反过来两个 26 级又会互相争重音，两个方向都是错。
if VARIANT not in ("lock", "a"):   # lock 自带 26 级封锁标题；a 是留档备选方案，不随现行骨架
    # 页面标题 1 个；c 之外还有覆层标题（模块标题也是 26 级，I-09），故 c 期望 2 个
    n26 = sum(1 for op in ops if op[0] == "text" and op[3] == 26)
    expect = 2 if VARIANT == "c" else 1
    if n26 != expect:
        issues.append(f"26 级标题 {n26} 个，应为 {expect}（I-08 / D-01）")

# 覆层三件事：罩层必须是半透明且先于面板、面板必须在安全区内、标题行必须在面板内
if overlay_mark is not None:
    _scrim = ops[overlay_mark - 1]
    if _scrim[0] != "rect" or _scrim[6] >= 1:
        issues.append("覆层罩层缺失或非半透明（I-28）")
    if not (SAFE_X <= OV_X and OV_X + OV_W <= 1280 - SAFE_X and PANEL_Y <= OV_Y and OV_Y + OV_H <= 696):
        issues.append(f"覆层面板 {OV_X},{OV_Y} {OV_W}×{OV_H} 越出安全区（I-28）")

# 主叠整块丢弃：必须在 [check] 里点名，否则「差 192px」会掩盖「丢了 309px、含唯一按钮」
if dropped:
    issues.append("主叠丢弃 %dpx：%s" % (sum(h for _, _, h in dropped),
                                      "＋".join((l or k) for k, l, _ in dropped)))


# ---------------------- I-34：面差与五色阶梯一律按 ΔL* 判 ----------------------
# 为什么不用 WCAG 比值：真实黑白底上，APCA 对本色板五个面全部返回 Lc=0.00
# （Y<0.022 的 soft-clamp + loClip 0.1），WCAG 比值又把五级台阶压进 1.08–1.52。
# 两把尺子在近黑区都没有分辨力，曾导致为 0.0016 的比值差返工两次。
def _lstar(hx):
    """CIELAB L*（Yn=1）。"""
    r, g, b = (int(hx[i:i + 2], 16) / 255 for i in (1, 3, 5))

    def _lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    y = 0.2126 * _lin(r) + 0.7152 * _lin(g) + 0.0722 * _lin(b)
    f = y ** (1 / 3) if y > 0.008856 else 7.787 * y + 16 / 116
    return 116 * f - 16


_LP = _lstar(PANEL)
for _name, _col, _need, _up in [("canvas", BG, 8.0, False), ("bar", BAND, 4.0, False),
                                ("recess", RECESS, 4.5, False), ("raise", PANEL_HI, 12.0, True)]:
    _d = _lstar(_col) - _LP
    if (_d > 0) != _up or abs(_d) < _need:
        issues.append(f"面差 {_name} ΔL*={_d:+.2f}，要求 {'≥+' if _up else '≤-'}{_need:.1f}（I-34）")

if _lstar(DISABLED) >= _lstar(PANEL_HI):
    issues.append(f"禁用底 ΔL* {_lstar(DISABLED) - _LP:+.2f} 不低于抬升面 "
                  f"{_lstar(PANEL_HI) - _LP:+.2f}（I-34）")

_ORDER = [("元信息", MUTE), ("焦点", COPPER), ("次级动作", GREEN_T), ("失败", DANGER), ("警告", AMBER)]
_vals = [_lstar(c) for _, c in _ORDER]
for (_n1, _), (_n2, _), _v1, _v2 in zip(_ORDER, _ORDER[1:], _vals, _vals[1:]):
    if _v2 - _v1 < 2.5:
        issues.append(f"五色阶梯 {_n1}→{_n2} 仅 {_v2 - _v1:.2f} ΔL*，要求 ≥2.5（I-34）")
if set(sizes) - {11, 14, 26}:
    issues.append(f"字号超出三级 {sizes}")
if used - tokens:
    issues.append(f"未登记色值 {sorted(used - tokens)}")
if "#3a8a7a" in {c.lower() for c in used}:
    issues.append("冷青出现（I-17）")
if dots:
    issues.append(f"`·` 拼接 {dots}")
if VARIANT == "c":
    spans = [(SAFE_X + SUB_CELL_W * (i + .5) - advance(l, 14) / 2,
              SAFE_X + SUB_CELL_W * (i + .5) + advance(l, 14) / 2) for i, l in enumerate(AFFAIRS)]
    for (_, a1), (b0, _) in zip(spans, spans[1:]):
        if a1 + 8 > b0:
            issues.append(f"二级导航标签相撞 {a1:.1f}/{b0:.1f}")
for op in ops:
    # 只查左列里的导航标签（x 在列内、y 在面板内），别的文字不归这一列管
    if op[0] == "text" and op[6] == "start" and op[2] >= PANEL_Y \
            and RAIL_X <= op[1] < RAIL_X + RAIL_W and op[5] in (AFFAIRS + CHANNELS):
        right = op[1] + advance(op[5], op[3])
        if right > RAIL_X + RAIL_W - 4:
            issues.append(f"左列文字越界 {op[5]!r} → {right:.1f}")
def text_extent(op):
    _, x, y, size, fill, s, a = op
    w = advance(s, size)
    if a == "end":
        return (x - w, x, y, size, s)
    if a == "middle":
        return (x - w / 2, x + w / 2, y, size, s)
    return (x, x + w, y, size, s)


# 同一基线上两段文字不得相撞（早期版本的「服务名称/战斗增援」叠字就是这一类）
texts = [(i,) + text_extent(op) for i, op in enumerate(ops) if op[0] == "text" and op[5].strip()]
for i in range(len(texts)):
    for j in range(i + 1, len(texts)):
        ia, a0, a1, ay, asz, as_ = texts[i]
        ib, b0, b1, by, bsz, bs = texts[j]
        # 覆层上下分属两个平面：罩层之下的字被压暗且不可交互，与覆层内的字不构成叠字
        if overlay_mark is not None and (ia < overlay_mark) != (ib < overlay_mark):
            continue
        if abs(ay - by) > max(asz, bsz) * 0.6:
            continue
        if min(a1, b1) - max(a0, b0) > 4:
            issues.append(f"同基线叠字 {as_!r}[{a0:.0f}..{a1:.0f}] / {bs!r}[{b0:.0f}..{b1:.0f}] @y{ay:g}")

p(f"[check] 字号 {sizes} | 色值 {len(used)} 个 | 冷青 0 | `·` 0 | 结果 "
  f"{'通过' if not issues else '不通过: ' + '; '.join(issues)}")
