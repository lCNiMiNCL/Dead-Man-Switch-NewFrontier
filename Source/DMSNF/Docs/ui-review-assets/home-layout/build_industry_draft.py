# -*- coding: utf-8 -*-
"""
产业概况页设计稿生成器 · V23
================================
一份坐标表 → 同时产出 SVG 与 PNG。改内容只改下面的「内容区」，坐标会自动跟随；
不会再出现「文档写 746、图上画 847」这类漂移。

用法：
    python build_industry_draft.py

依赖：Pillow（不需要浏览器、不需要 cairosvg）。
输出：
    ColonialOffice_IntegratedLiaisonPlatform_Industry_V23_Default.svg
    ColonialOffice_IntegratedLiaisonPlatform_Industry_V23_Default.png
"""
import base64
import hashlib
import io
import os
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ICONS = os.path.join(HERE, "icons")

# 变体后缀：留空出当前稿；仅在需要并行对比时传后缀
VARIANT = sys.argv[1].strip() if len(sys.argv) > 1 else ""
VERSION = "V29" + VARIANT
OUT_SVG = os.path.join(HERE, f"ColonialOffice_IntegratedLiaisonPlatform_Industry_{VERSION}_Default.svg")
OUT_PNG = os.path.join(HERE, f"ColonialOffice_IntegratedLiaisonPlatform_Industry_{VERSION}_Default.png")
SS = 2                      # 超采样倍数：2 倍渲染再缩回，文字边缘接近浏览器效果
FONT_PATH = r"C:\Windows\Fonts\msyh.ttc"

# ============================== 内容区（只改这里） ==============================
# (资质名, 代号, 图标文件名或 None, 应缴物品, 数量, 状态, 品质门槛, 状态色键)
ROWS = [
    ("自持经营", "BS", None,                     "无需交付",   None, "已取得", None,             "green"),
    ("加工制造", "MN", "icon_stamped.png",       "冲压零件",   "8",  "已取得", None,             "green"),
    ("特种工程", "SE", "icon_industrial.png",    "零部件",     "10", "未取得", None,             "amber"),
    ("军火制造", "WP", "icon_machinegun.png",    "镇暴轻机枪", "2",  "整改中", "一般品质及以上", "red"),
    ("医疗制药", "PM", "icon_petridish.png",     "培养皿",     "10", "已取得", None,             "green"),
]

HEAD_QUAL = "资质"          # 曾经写「档位」。仓库既有规范词是「资质」（资质评定 / 资质申报 / CPCB-BS 自持经营资质）
HEAD_DUE = "本期应缴"
HEAD_STATE = "状态"
EMPTY_DUE = "无需交付"      # 无应缴物品时本期应缴列的文字

# 结构 2：恒常两条读数（下次巡查 / 有效资质），复查在整改期作为第三行追加在底部。
# 面板高度按内容（D-03），底边钉在表格收口线 528，向上生长。不放任何说明文字。
# I-30：不用「·」拼接两个事实；I-31：读数槽只放决策所需的量
READOUTS = [
    ("下次巡查", "3 年后", 26),
    ("有效资质", "4 / 5", 14),
]
if VARIANT in ("", "t"):
    # 整改期 / 归零窗口：追加复查行；常态（VARIANT=e）不追加
    READOUTS.append(("复查", [("3 天后", "amber")], 14))
if VARIANT == "t":
    READOUTS[2] = ("复查", [("今天", "amber")], 14)
if VARIANT == "e":
    _r = list(ROWS[3]); _r[5] = "已取得"; _r[7] = "green"; ROWS[3] = tuple(_r)

PAGE_TITLE = "产业概况"
COLONY = "晨曦殖民地"
SCOPE_BTN = "基地范围"
TABS = ["主页", PAGE_TITLE, "合作事务"]
BREADCRUMB = "cf://colony-office/industry/"
# 页脚 = 跑马灯，取真实 Keyed 空态文案 Marquee_Idle；本页底栏没有右侧链接
# （DrawFooterMarquee 只画跑马灯；「切换原版通讯」属 Page_Home 底部，不在本页）
FOOTER_LEFT = "区域动态静默中，门户频道待机。"
FOOTER_RIGHT = ""
# ==============================================================================

# ------------------------------- 色板 ---------------------------------
BG, BAND, PANEL, SIDEBAR_BG = "#0D1018", "#1C222C", "#151A22", "#1A1F28"
RULE = "#2E343D"
TXT, MUTE, COPPER = "#E6ECF2", "#889196", "#D48C3C"
MARQUEE = "#4E5868"          # SpecMarqueeText：跑马灯专用，比元信息灰更暗
COLORS = {"green": "#6B8E5A", "amber": "#F4A261", "red": "#E76F51"}
BTN, BTN_TXT = "#5A7A4A", "#FAF7F2"

# ------------------------------- 几何 ---------------------------------
PANEL_X, PANEL_Y, PANEL_W, PANEL_H = 32, 210, 1216, 454
TITLE_RULE_Y = 260
HEAD_BASE_Y, HEAD_RULE_Y = 296, 308
ROW_H = 44                                  # 基线卡 D-10：数据表行高 44
ROW_BASE0 = HEAD_RULE_Y + ROW_H // 2 + 5    # 335；行带内文字光学居中（44/2 + 5）
BOTTOM_RULE_Y = HEAD_RULE_Y + ROW_H * len(ROWS)   # 528 = 表底收口线
TABLE_R = 746                               # 表格右界=第 8 列边界；746→848 是第 8 列（102px）
# 左对齐列一律落在「列边界 + 16」（D-10）：32+16=48、134+16=150、236+16=252
COL_QUAL, COL_CODE, COL_ICON, COL_ITEM = 48, 150, 252, 292
COL_DUE_HEAD = COL_ICON                     # 应缴表头对齐列内容起点（贴图）
COL_QTY, COL_STATE = 660, 730
SB_X, SB_Y, SB_W = 848, 296, 400
SB_L, SB_R = SB_X + 16, SB_X + SB_W - 16      # 内边距 16 = 列边界 + 16，与表格同一内缩语言
# 右栏高度：292 = 悬在表格下方 60px（底 588）；232 = 与表格同底（底 528）
SB_H = 232                                  # 与表格同底（296+232=528）
ICON = 32


def b64(path):
    with open(path, "rb") as f:
        return base64.b64encode(f.read()).decode()


ICONS = {name: b64(os.path.join(ICONS, name))
         for name in ("icon_stamped.png", "icon_industrial.png", "icon_machinegun.png",
                      "icon_petridish.png", "logo.png")}

# ---------------------------- 绘图指令表 -------------------------------
ops = []


def rect(x, y, w, h, fill):
    ops.append(("rect", x, y, w, h, fill))


def line(x1, y1, x2, y2):
    ops.append(("line", x1, y1, x2, y2))


def text(x, y, size, fill, s, anchor="start"):
    ops.append(("text", x, y, size, fill, s, anchor))


def image(x, y, w, h, b64data):
    ops.append(("img", x, y, w, h, b64data))


COLOR_KEYS = {"text": TXT, "muted": MUTE, "copper": COPPER,
              "green": COLORS["green"], "amber": COLORS["amber"], "red": COLORS["red"],
              "danger": COLORS["red"]}

_measure = {}


def advance(s, size):
    """与 PNG 后端同一字体同一字号的排字宽度（设计坐标）。"""
    if size not in _measure:
        _measure[size] = ImageFont.truetype(FONT_PATH, size * SS)
    return _measure[size].getlength(s) / SS


def text_runs(x, y, size, segments):
    """同一条基线上的多色分段。段为 (文字, 颜色键)；颜色键 None 表示只占位不绘制。"""
    cursor = x
    for s, key in segments:
        if key is not None and s.strip():
            text(cursor, y, size, COLOR_KEYS[key], s)
        cursor += advance(s, size)


# 顶部条
rect(0, 0, 1280, 720, BG)
rect(32, 24, 1216, 26, BG)
line(32, 24, 1248, 24)
line(32, 50, 1248, 50)
text(40, 42, 11, MUTE, BREADCRUMB)
text(1168, 42, 11, MUTE, "上一页", "end")
text(1206, 42, 11, MUTE, "主页", "end")
text(1244, 42, 11, COPPER, "关闭", "end")

# 页头
rect(32, 58, 1216, 96, BAND)
line(32, 154, 1248, 154)
image(48, 82, 48, 48, ICONS["logo.png"])
text(108, 116, 26, TXT, "殖民办公室一体化联络平台")
text(1096, 111, 14, TXT, COLONY, "end")
rect(1120, 94, 120, 24, BTN)
text(1180, 111, 14, BTN_TXT, SCOPE_BTN, "middle")

# 标签行（三个等分）
rect(32, 162, 1216, 40, BAND)
line(32, 162, 1248, 162)
line(32, 202, 1248, 202)
rect(436, 162, 408, 40, SIDEBAR_BG)
rect(436, 200, 408, 2, COPPER)
line(436, 170, 436, 194)
line(844, 170, 844, 194)
for cx, label, active in ((234, TABS[0], False), (640, TABS[1], True), (1046, TABS[2], False)):
    text(cx, 187, 14, TXT if active else MUTE, label, "middle")

# 页面面板 + 标题
rect(PANEL_X, PANEL_Y, PANEL_W, PANEL_H, PANEL)
text(48, 244, 26, TXT, PAGE_TITLE)
line(32, TITLE_RULE_Y, 1248, TITLE_RULE_Y)

# 表头
text(COL_QUAL, HEAD_BASE_Y, 11, MUTE, HEAD_QUAL)
text(COL_DUE_HEAD, HEAD_BASE_Y, 11, MUTE, HEAD_DUE)
text(COL_STATE, HEAD_BASE_Y, 11, MUTE, HEAD_STATE, "end")
line(32, HEAD_RULE_Y, TABLE_R, HEAD_RULE_Y)

# 数据行
for i, (name, code, icon, item, qty, state, quality, color) in enumerate(ROWS):
    band_top = HEAD_RULE_Y + ROW_H * i
    base = ROW_BASE0 + ROW_H * i
    text(COL_QUAL, base, 14, TXT, name)
    text(COL_CODE, base, 11, MUTE, code)
    if icon is None:
        text(COL_ITEM, base, 14, MUTE, EMPTY_DUE)
    else:
        image(COL_ICON, band_top + (ROW_H - ICON) // 2, ICON, ICON, ICONS[icon])
        text(COL_ITEM, base, 14, TXT, item)
        if quality:
            # 品质门槛紧跟物品名，间距 12
            text(COL_ITEM + advance(item, 14) + 12, base, 11, MUTE, quality)
        # 数量用中性银白（与物品名同色）：彩色额度全部留给状态列，见交接文档 §4.7
        text(COL_QTY, base, 14, TXT, qty, "end")
    text(COL_STATE, base, 14, COLORS[color], state, "end")
    line(32, band_top + ROW_H, TABLE_R, band_top + ROW_H)

# 右侧栏（结构 2）：高度按内容（D-03），底边钉在表格收口线 528，向上生长
_SB_PAD, _SB_GAP = 24, 22


def _lv(size):
    return 38 if size >= 20 else 24


_SB_H = (2 * _SB_PAD
         + sum(_lv(sz) + (20 if i < len(READOUTS) - 1 else 0)
               for i, (_, _, sz) in enumerate(READOUTS))
         + _SB_GAP * (len(READOUTS) - 1))
_sb_top = BOTTOM_RULE_Y - _SB_H
rect(SB_X, _sb_top, SB_W, _SB_H, SIDEBAR_BG)
_y = _sb_top + _SB_PAD
for idx, (label, value, size) in enumerate(READOUTS):
    ly = _y
    vy = ly + _lv(size)
    text(SB_L, ly, 11, MUTE, label)
    if isinstance(value, str):
        text(SB_L, vy, size, TXT, value)
    else:
        text_runs(SB_L, vy, size, value)
    if idx < len(READOUTS) - 1:
        line(SB_L, vy + 20, SB_R, vy + 20)   # 行间分隔线；最后一行不收线（I-20）
        _y = vy + 20 + _SB_GAP

# 页脚（"关掉跑马灯"= 不画带子也不画线；几何完全不动，见 §4.7）
if VARIANT != "f":
    rect(32, 672, 1216, 24, BG)
    line(32, 672, 1248, 672)
    text(48, 688, 11, MARQUEE, FOOTER_LEFT)
    if FOOTER_RIGHT:
        text(1240, 688, 11, MUTE, FOOTER_RIGHT, "end")

# ------------------------------ SVG 后端 -------------------------------
def esc(s):
    return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def svg_text_anchor(a):
    return ' text-anchor="end"' if a == "end" else (' text-anchor="middle"' if a == "middle" else "")


out = ['<?xml version="1.0" encoding="UTF-8"?>',
       '<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="720" viewBox="0 0 1280 720" '
       'role="img" aria-labelledby="title desc">',
       f'  <title id="title">殖民办公室一体化联络平台 · {PAGE_TITLE} {VERSION}</title>',
       f'  <desc id="desc">1280×720 {PAGE_TITLE} {VERSION}。表头「{HEAD_QUAL}/{HEAD_DUE}/{HEAD_STATE}」；'
       f'行高 {ROW_H}（D-10），分隔线 {HEAD_RULE_Y}+{ROW_H}i，表底收口线 {BOTTOM_RULE_Y}；表格线止于 {TABLE_R}，'
       f'右侧 {SB_W}px 巡检读数栏；应缴一资质一品，数量为单次交付量。'
       f'本文件由 build_industry_draft.py 生成，勿手改。</desc>',
       '  <defs><style>text { font-family: "Microsoft YaHei", "Segoe UI", Arial, sans-serif; }</style></defs>']
for op in ops:
    if op[0] == "rect":
        _, x, y, w, h, fill = op
        out.append(f'  <rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}"/>')
    elif op[0] == "line":
        _, x1, y1, x2, y2 = op
        out.append(f'  <line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{RULE}" stroke-width="1" '
                   'shape-rendering="crispEdges"/>')
    elif op[0] == "text":
        _, x, y, size, fill, s, anchor = op
        out.append(f'  <text x="{x}" y="{y}" font-size="{size}" fill="{fill}"'
                   f'{svg_text_anchor(anchor)}>{esc(s)}</text>')
    else:
        _, x, y, w, h, data = op
        out.append(f'  <image x="{x}" y="{y}" width="{w}" height="{h}" href="data:image/png;base64,{data}"/>')
out.append('</svg>')
with open(OUT_SVG, "w", encoding="utf-8") as f:
    f.write("\n".join(out) + "\n")

# ------------------------------ PNG 后端 -------------------------------
_fonts = {}


def font(size):
    if size not in _fonts:
        _fonts[size] = ImageFont.truetype(FONT_PATH, size * SS)
    return _fonts[size]


def rgba(hexs):
    h = hexs.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


_img_cache = {}


def pil_image(data, w, h):
    key = (hashlib.md5(data.encode()).hexdigest(), w, h)
    if key not in _img_cache:
        im = Image.open(io.BytesIO(base64.b64decode(data))).convert("RGBA")
        _img_cache[key] = im.resize((w * SS, h * SS), Image.LANCZOS)
    return _img_cache[key]


PIL_ANCHOR = {"start": "ls", "end": "rs", "middle": "ms"}
canvas = Image.new("RGBA", (1280 * SS, 720 * SS), rgba(BG))
draw = ImageDraw.Draw(canvas)
for op in ops:
    if op[0] == "rect":
        _, x, y, w, h, fill = op
        draw.rectangle([x * SS, y * SS, (x + w) * SS - 1, (y + h) * SS - 1], fill=rgba(fill))
    elif op[0] == "line":
        _, x1, y1, x2, y2 = op
        draw.line([x1 * SS, y1 * SS, (x2 - 1) * SS, y1 * SS], fill=rgba(RULE), width=SS)
    elif op[0] == "text":
        _, x, y, size, fill, s, anchor = op
        draw.text((x * SS, y * SS), s, font=font(size), fill=rgba(fill), anchor=PIL_ANCHOR[anchor])
    else:
        _, x, y, w, h, data = op
        canvas.alpha_composite(pil_image(data, w, h), (x * SS, y * SS))
canvas.convert("RGB").resize((1280, 720), Image.LANCZOS).save(OUT_PNG, "PNG")

print(f"{os.path.basename(OUT_SVG)}\n{os.path.basename(OUT_PNG)}")
print("行基线 :", [ROW_BASE0 + ROW_H * i for i in range(len(ROWS))])
print("分隔线 :", [HEAD_RULE_Y + ROW_H * (i + 1) for i in range(len(ROWS))])
print("表头线 :", HEAD_RULE_Y, " 收口线 :", BOTTOM_RULE_Y, " 表格右界 :", TABLE_R)
print("右栏   :", SB_X, SB_Y, f"{SB_W}×{SB_H}")
