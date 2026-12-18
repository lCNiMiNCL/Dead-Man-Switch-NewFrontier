#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""SpaceProject 文案预览示意图（S1～S10）。

按代码里的真实面板宽度与字号绘制（2× 渲染，换行位置与游戏内 1× 一致），
图上用橙色数字圈标出每个 key 的位置，底部图例给出 key 名。

这些是示意图，不是实机截图。换成实机截图时按同编号替换 preview/*.png 即可，
表格里的「预览图」列不用改。
"""
from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT_DIR = ROOT / "Source/DMSNF/Docs/Copy/preview"

S = 2  # 渲染倍率
FONT_PATH = r"C:\Windows\Fonts\msyh.ttc"
FONT_BOLD = r"C:\Windows\Fonts\msyhbd.ttc"

# 颜色
CANVAS = (247, 245, 240)
WIN = (43, 43, 45)
WIN2 = (52, 52, 55)
BORDER = (116, 104, 84)
TEXT = (233, 227, 212)
MUTED = (150, 147, 140)
DIM = (104, 102, 98)
ACCENT = (212, 176, 108)
RED = (216, 112, 98)
GREEN = (126, 188, 130)
BLUE = (138, 171, 199)
HL = (255, 208, 110)

_font_cache: dict[tuple[int, bool], ImageFont.FreeTypeFont] = {}


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    key = (size, bold)
    if key not in _font_cache:
        f = ImageFont.truetype(FONT_BOLD if bold else FONT_PATH, size * S,
                               index=0)
        _font_cache[key] = f
    return _font_cache[key]


def wrap(draw: ImageDraw.ImageDraw, text: str, f: ImageFont.FreeTypeFont,
         maxw: float) -> list[str]:
    text = text.replace("\\n", "\n")
    out: list[str] = []
    for para in text.split("\n"):
        if not para:
            out.append("")
            continue
        cur = ""
        for ch in para:
            cand = cur + ch
            if cur and draw.textlength(cand, font=f) > maxw:
                out.append(cur)
                cur = ch
            else:
                cur = cand
        out.append(cur)
    return out


class Shot:
    """一张示意图：标题条 + 窗口区域 + 图例。"""

    def __init__(self, code: str, subtitle: str, win_w: float, win_h: float,
                 legend: list[tuple[int, str]], pad_bottom: float = 0.0):
        self.code = code
        self.subtitle = subtitle
        self.w = win_w
        self.h = win_h
        self.legend = legend
        self.extra_h = pad_bottom
        self.head = 26
        legend_h = 0 if not legend else 12 + 15 * ((len(legend) + 1) // 2)
        self.cw = int(max(win_w * S + 40, 560))
        self.ch = int(self.head * S + win_h * S + self.extra_h * S + legend_h + 16 + 8)
        self.img = Image.new("RGB", (self.cw, self.ch), CANVAS)
        self.d = ImageDraw.Draw(self.img)
        self.ox = (self.cw - win_w * S) / 2
        self.oy = self.head * S

    # --- 坐标：外部按 1x 传入 ---
    def px(self, x: float) -> float:
        return self.ox + x * S

    def py(self, y: float) -> float:
        return self.oy + y * S

    def rect(self, x, y, w, h, fill=None, outline=None, width=1):
        box = [self.px(x), self.py(y), self.px(x + w), self.py(y + h)]
        self.d.rectangle(box, fill=fill, outline=outline, width=width)

    def line(self, x1, y1, x2, y2, fill=DIM, width=1):
        self.d.line([self.px(x1), self.py(y1), self.px(x2), self.py(y2)],
                    fill=fill, width=width)

    def text(self, x, y, s, size=11, color=TEXT, bold=False, width=None,
             align="left") -> float:
        f = font(size, bold)
        if width is None:
            self.d.text((self.px(x), self.py(y)), s, font=f, fill=color)
            return size * 1.2
        lines = wrap(self.d, s, f, width * S)
        lh = size * 1.32
        for i, ln in enumerate(lines):
            xx = x
            if align == "center":
                w = self.d.textlength(ln, font=f) / S
                xx = x + (width - w) / 2
            self.d.text((self.px(xx), self.py(y + i * lh)), ln, font=f, fill=color)
        return len(lines) * lh

    def measure(self, s, size=11, width=None, bold=False) -> float:
        f = font(size, bold)
        if width is None:
            return size * 1.2
        return len(wrap(self.d, s, f, width * S)) * size * 1.32

    def badge(self, x, y, num, r=7):
        cx, cy = self.px(x), self.py(y)
        self.d.ellipse([cx - r * S / 2, cy - r * S / 2, cx + r * S / 2, cy + r * S / 2],
                       fill=(226, 138, 40), outline=(255, 255, 255), width=2)
        f = font(8, True)
        tw = self.d.textlength(str(num), font=f)
        self.d.text((cx - tw / 2, cy - 5 * S), str(num), font=f, fill=(255, 255, 255))

    def render(self) -> Path:
        # 标题条
        f1 = font(13, True)
        self.d.text((20, 10), f"{self.code}", font=f1, fill=(30, 30, 30))
        w1 = self.d.textlength(self.code, font=f1)
        self.d.text((20 + w1 + 10, 12), "· " + self.subtitle,
                    font=font(10), fill=(110, 105, 98))
        # 窗口
        self.rect(0, 0, self.w, self.h, fill=WIN, outline=BORDER, width=2)
        self.paint()
        # 图例
        if self.legend:
            y0 = self.py(self.h + self.extra_h) + 14
            half = (len(self.legend) + 1) // 2
            colw = (self.cw - 40) / 2
            for i, (num, text) in enumerate(self.legend):
                cx = 20 + (i // half) * colw
                cy = y0 + (i % half) * 15
                r = 6.5
                self.d.ellipse([cx, cy, cx + r * 2, cy + r * 2], fill=(226, 138, 40))
                f = font(7, True)
                tw = self.d.textlength(str(num), font=f)
                self.d.text((cx + r - tw / 2, cy + 3), str(num), font=f, fill=(255, 255, 255))
                self.d.text((cx + r * 2 + 6, cy + 1), text, font=font(8), fill=(70, 66, 60))
        # 落款
        self.d.text((self.cw - 210, self.ch - 14),
                    "示意图 · 2× 渲染", font=font(7), fill=(150, 145, 138))
        OUT_DIR.mkdir(parents=True, exist_ok=True)
        path = OUT_DIR / f"{self.code}.png"
        self.img.save(path)
        return path

    def paint(self) -> None:  # 由子类覆盖
        raise NotImplementedError


def header_line(shot: Shot, text: str, size=11, color=TEXT, y=10, x=14, width=None):
    return shot.text(x, y, text, size=size, color=color,
                     width=width if width is not None else shot.w - 28)


def tree_placeholder(shot: Shot, x, y, w, h, title="研究树"):
    shot.rect(x, y, w, h, fill=(50, 50, 52))
    shot.text(x + 8, y + 6, title, size=9, color=DIM)
    nodes = [(20, 40, "大气层试验飞行器"), (140, 40, "火箭推进"),
             (60, 100, "亚轨道探空技术"), (180, 100, "轨道运载"),
             (120, 160, "卫星平台")]
    for nx, ny, label in nodes:
        bw, bh = 104, 26
        shot.rect(x + nx, y + ny, bw, bh, fill=(60, 60, 62), outline=DIM)
        shot.text(x + nx + 6, y + ny + 6, label, size=8, color=(190, 186, 176))
    shot.line(x + 72, y + 66, x + 72, y + 100, fill=(80, 78, 74))
    shot.line(x + 192, y + 66, x + 192, y + 100, fill=(80, 78, 74))


# ---------------------------------------------------------------------------
# S1 研究页签
# ---------------------------------------------------------------------------
class S1(Shot):
    def __init__(self, rows):
        super().__init__("S1", "研究页 · 空天计划页签", 900, 520,
                         [(1, "空天计划 (ResearchTabDef.label)"),
                          (2, "新边疆 · 空天计划 (generalTitle)"),
                          (3, "说明段落 (generalDescription，含 \\n\\n)")])
        self.r = rows

    def paint(self):
        # 顶栏页签
        self.rect(0, 0, 900, 34, fill=(36, 36, 38))
        tabs = ["生存", "生产", "空天计划", "异常"]
        x = 14
        for t in tabs:
            tw = 26 + len(t) * 13
            sel = t == "空天计划"
            self.rect(x, 4, tw, 26, fill=(70, 66, 56) if sel else (48, 48, 50),
                      outline=ACCENT if sel else None)
            self.text(x + 10, 10, t, size=11, color=ACCENT if sel else MUTED)
            if sel:
                self.badge(x - 2, 2, 1)
            x += tw + 6
        # 左栏
        self.rect(0, 34, 300, 486, fill=(38, 38, 40))
        self.line(300, 34, 300, 520, fill=DIM)
        self.text(12, 46, "新边疆 · 空天计划", size=15, bold=True, color=TEXT, width=276)
        self.badge(0, 44, 2)
        desc = self.r.get("DMSNF_AerospaceProgramTab.generalDescription", "")
        self.text(12, 84, desc, size=11, color=(206, 200, 188), width=276)
        self.badge(0, 82, 3)
        tree_placeholder(self, 316, 46, 570, 460)


# ---------------------------------------------------------------------------
# S2 研究项目详情
# ---------------------------------------------------------------------------
class S2(Shot):
    def __init__(self, rows):
        super().__init__("S2", "研究页 · 项目详情", 900, 520,
                         [(1, "项目名 (ResearchProjectDef.label)"),
                          (2, "项目说明 (description)"),
                          (3, "航天数据行 (DMSNF_AerospaceDataRequirement)"),
                          (4, "「试验记录」小标题 (……TestRecordsHeader)")])
        self.r = rows

    def paint(self):
        self.rect(0, 0, 900, 34, fill=(36, 36, 38))
        self.rect(14, 4, 110, 26, fill=(70, 66, 56), outline=ACCENT)
        self.text(30, 10, "空天计划", size=11, color=ACCENT)
        self.rect(0, 34, 300, 486, fill=(38, 38, 40))
        self.line(300, 34, 300, 520, fill=DIM)

        self.text(12, 44, "轨道运载", size=15, bold=True, color=TEXT, width=276)
        self.badge(0, 42, 1)
        desc = self.r.get("DMSNF_ASP_OrbitalLaunch.description", "")
        h = self.text(12, 78, desc, size=11, color=(206, 200, 188), width=276)
        self.badge(0, 76, 2)
        y = 78 + h + 6
        self.line(12, y, 288, y, fill=(80, 78, 74))
        y += 8
        self.text(12, y, "航天数据：150 / 150", size=11, color=GREEN)
        self.badge(0, y - 2, 3)
        y += 20
        self.text(12, y, "试验记录", size=11, color=TEXT)
        self.badge(0, y - 2, 4)
        y += 18
        for ok, name in [(True, "探空火箭试射"), (False, "入轨与部署试验"), (False, "交会对接试验")]:
            self.text(16, y, ("✓ " if ok else "○ ") + name, size=11,
                      color=GREEN if ok else RED)
            y += 18
        tree_placeholder(self, 316, 46, 570, 460)


# ---------------------------------------------------------------------------
# S3 门槛未满足
# ---------------------------------------------------------------------------
class S3(Shot):
    def __init__(self, rows):
        super().__init__("S3", "研究页 · 航天门槛未满足", 900, 520,
                         [(1, "红色数据行 (DMSNF_AerospaceDataRequirement)"),
                          (2, "「缺少试验记录：」 (……TestRecordsMissing)"),
                          (3, "锁定按钮文字 (……ResearchLocked)")])
        self.r = rows

    def paint(self):
        self.rect(0, 0, 900, 34, fill=(36, 36, 38))
        self.rect(14, 4, 110, 26, fill=(70, 66, 56), outline=ACCENT)
        self.text(30, 10, "空天计划", size=11, color=ACCENT)
        self.rect(0, 34, 300, 486, fill=(38, 38, 40))
        self.line(300, 34, 300, 520, fill=DIM)

        self.text(12, 44, "重型运载与轨道组装", size=15, bold=True, color=TEXT, width=276)
        desc = self.r.get("DMSNF_ASP_HeavyLiftOrbitalAssembly.description", "")
        h = self.text(12, 78, desc, size=11, color=(206, 200, 188), width=276)
        y = 78 + h + 10
        self.line(12, y, 288, y, fill=(80, 78, 74))
        y += 10
        self.text(12, y, "航天数据：0 / 250", size=11, color=RED)
        self.badge(0, y - 2, 1)
        y += 20
        self.text(12, y, "缺少试验记录：", size=11, color=TEXT)
        self.badge(0, y - 2, 2)
        y += 18
        for name in ["重型发射", "轨道组装试验", "大气再入与热防护试验"]:
            self.text(16, y, "○ " + name, size=11, color=RED)
            y += 18
        # 底部开始按钮被接管
        by = 520 - 100
        self.rect(10, by, 280, 55, fill=(58, 54, 48), outline=BORDER)
        self.text(20, by + 18, "研究条件未满足", size=11, color=(170, 164, 150),
                  width=260, align="center")
        self.badge(6, by + 14, 3)
        tree_placeholder(self, 316, 46, 570, 460)


# ---------------------------------------------------------------------------
# S4 选类型
# ---------------------------------------------------------------------------
class S4(Shot):
    def __init__(self, rows):
        super().__init__("S4", "火箭试车台 · 选择试车类型", 520, 310,
                         [(1, "窗口标题 (……TestStand_Title)"),
                          (2, "活动名 (AerospaceActivityDef.label)"),
                          (3, "副行 (……TestStand_Meta，含全角空格)"),
                          (4, "右侧印章 (……NotResearched)")])
        self.r = rows

    def paint(self):
        self.text(16, 16, "火箭试车台", size=15, bold=True, color=TEXT, width=460)
        self.badge(4, 14, 1)
        acts = ["化学发动机试车", "电推进试车", "热核发动机试车"]
        y = 64
        for i, a in enumerate(acts):
            done = i == 0
            self.rect(16, y, 488, 46, fill=(58, 58, 60) if done else (48, 48, 50),
                      outline=(90, 84, 74))
            if done:
                self.rect(16, y, 3, 46, fill=ACCENT)
            self.text(28, y + 8, a, size=11,
                      color=TEXT if done else MUTED)
            if i == 0:
                self.badge(20, y + 5, 2)
            meta = "火箭推进　工质 200 到 400"
            self.text(28, y + 26, meta, size=9, color=DIM if not done else MUTED)
            if i == 0:
                self.badge(20, y + 24, 3)
            if not done:
                self.text(376, y + 14, "研究未完成", size=9, color=(150, 146, 136))
                if i == 1:
                    self.badge(356, y + 14, 4)
            y += 46


# ---------------------------------------------------------------------------
# S5 设工质
# ---------------------------------------------------------------------------
class S5(Shot):
    def __init__(self, rows):
        super().__init__("S5", "火箭试车台 · 设定工质", 520, 310,
                         [(1, "「工质」标签 (……TestStand_Fuel)"),
                          (2, "装药读数 (……Loaded，纯格式)"),
                          (3, "库存 (……InStock)"),
                          (4, "预期数据标题 (……ExpectedData)"),
                          (5, "三事故名 (Fire / Explosion / Separation)"),
                          (6, "整备 (……Fixture)")])
        self.r = rows

    def paint(self):
        self.text(16, 16, "化学发动机试车", size=15, bold=True, color=TEXT, width=460)
        self.text(16, 44, "工质", size=11, color=MUTED)
        self.badge(10, 42, 1)
        self.text(56, 44, "200 / 400", size=11, color=TEXT)
        self.badge(50, 42, 2)
        self.text(330, 44, "库存化合燃料 1200", size=11, color=MUTED)
        self.badge(324, 42, 3)

        self.rect(16, 64, 488, 14, fill=(30, 30, 32))
        self.rect(16, 64, 244, 14, fill=(120, 96, 60))
        self.rect(16 + 244 - 3, 62, 6, 18, fill=ACCENT)
        for i, pct in enumerate([0.5, 1.0, 1.5, 2.0]):
            x = 16 + 488 * (pct - 0.5) / 1.5
            self.text(x - 10, 82, f"{pct:.2f}", size=8, color=DIM)

        self.text(16, 104, "预计航天数据获得", size=11, color=MUTED)
        self.badge(10, 102, 4)
        self.text(150, 104, "首次 +60 数据　上限 171", size=11, color=TEXT)
        cols = [("火灾", "40%"), ("爆炸", "10%"), ("脱落", "4%")]
        for i, (name, pct) in enumerate(cols):
            x = 16 + i * 160
            self.text(x, 124, name, size=11, color=TEXT)
            self.text(x + 44, 124, pct, size=11, color=RED)
        self.badge(10, 122, 5)

        self.text(16, 152, "整备", size=11, color=MUTED)
        self.badge(10, 150, 6)
        self.text(56, 152, "钢铁 20 / 20　零部件 1 / 1", size=11, color=TEXT)

        self.rect(16, 316 - 46, 96, 30, fill=(58, 54, 48), outline=BORDER)
        self.text(16, 316 - 38, "返回", size=11, color=MUTED, width=96, align="center")
        self.rect(520 - 112, 316 - 46, 96, 30, fill=(96, 78, 46), outline=ACCENT)
        self.text(520 - 112, 316 - 38, "确认", size=11, color=TEXT, width=96, align="center")


# ---------------------------------------------------------------------------
# S6 试车中
# ---------------------------------------------------------------------------
class S6(Shot):
    def __init__(self, rows):
        super().__init__("S6", "火箭试车台 · 试车中 + 操纵台 gizmo", 520, 310,
                         [(1, "进度 (……TestStand_Progress / Remaining)"),
                          (2, "取消试车 (……CancelTest)"),
                          (3, "gizmo 条 (AerospaceConsole_Gizmo / LinkGizmo / StartTest)")],
                         pad_bottom=74)
        self.r = rows

    def paint(self):
        self.text(16, 16, "化学发动机试车", size=15, bold=True, color=TEXT, width=460)
        self.text(16, 62, "进度", size=11, color=MUTED)
        self.text(400, 62, "剩余 2.8 h", size=11, color=MUTED)
        self.badge(10, 60, 1)
        self.rect(16, 84, 488, 16, fill=(30, 30, 32), outline=DIM)
        self.rect(16, 84, 300, 16, fill=(150, 118, 64))
        self.text(16, 112, "工质 200 / 400", size=11, color=MUTED)
        self.rect(16, 316 - 46, 110, 30, fill=(58, 54, 48), outline=BORDER)
        self.text(16, 316 - 38, "取消试车", size=11, color=RED, width=110, align="center")
        self.badge(10, 316 - 40, 2)

        # 窗口外的 gizmo 条
        gy = self.h + 10
        gs = [("空天计划", True), ("连接试车台", True), ("开始试车", False)]
        x = 16
        for name, enabled in gs:
            self.rect(x, gy, 120, 46, fill=(58, 58, 60), outline=BORDER)
            self.text(x, gy + 16, name, size=10, color=TEXT if enabled else DIM,
                      width=120, align="center")
            if name == "空天计划":
                self.badge(x - 4, gy - 4, 3)
            x += 128


# ---------------------------------------------------------------------------
# S7 空天计划窗口
# ---------------------------------------------------------------------------
class S7(Shot):
    def __init__(self, rows):
        super().__init__("S7", "空天计划窗口 · 大型发射台", 520, 420,
                         [(1, "窗口标题 (……Program_Title)"),
                          (2, "统计行 (……Program_Data / Records)"),
                          (3, "「飞行任务」小标题 (OperationsLaunchPad)"),
                          (4, "每条任务下的灰字 (……WaitingPfl)"),
                          (5, "「试验记录」小标题 (RecordsHeader)")])
        self.r = rows

    def paint(self):
        self.text(16, 12, "空天计划 · 大型发射台", size=15, bold=True, color=TEXT, width=460)
        self.badge(10, 10, 1)
        self.text(16, 42, "航天数据：60    试验记录：1 / 3", size=9, color=BLUE)
        self.badge(10, 40, 2)

        self.text(16, 62, "飞行任务", size=9, color=BLUE)
        self.badge(10, 60, 3)
        y = 78
        for name in ["大气层试飞", "探空火箭试射", "入轨与部署试验"]:
            self.rect(16, y, 488, 44, fill=(52, 52, 55), outline=(78, 74, 68))
            self.text(28, y + 7, name, size=11, color=TEXT)
            self.text(28, y + 26, "等待 PFL 发射事件", size=9, color=BLUE)
            if name == "大气层试飞":
                self.badge(20, y + 24, 4)
            y += 46
        self.text(16, y + 6, "试验记录", size=9, color=BLUE)
        self.badge(10, y + 4, 5)
        y += 24
        for ok, name in [(True, "大气层试飞"), (True, "探空火箭试射"), (False, "交会对接试验")]:
            self.rect(18, y + 4, 12, 12, fill=ACCENT if ok else None, outline=DIM)
            self.text(38, y, name, size=10, color=TEXT if ok else DIM)
            y += 20


# ---------------------------------------------------------------------------
# S8 建造菜单 / 详情卡
# ---------------------------------------------------------------------------
class S8(Shot):
    def __init__(self, rows):
        super().__init__("S8", "建造菜单 / 详情卡片", 760, 460,
                         [(1, "建筑或物品名 (ThingDef.label)"),
                          (2, "详情描述 (ThingDef.description)")])
        self.r = rows

    def paint(self):
        self.rect(0, 0, 300, 460, fill=(36, 36, 38))
        self.text(14, 10, "结构　·　太空", size=10, color=ACCENT)
        names = ["火箭试车台", "试车控制台", "发动机残骸",
                 "小型发射台", "大型发射台", "轨道设施控制终端",
                 "质量加速器", "CV-3「信使」级", "CV-1「开拓者」级"]
        for i, n in enumerate(names):
            cx, cy = 16 + (i % 3) * 92, 34 + (i // 3) * 92
            self.rect(cx, cy, 84, 84, fill=(56, 56, 58), outline=(80, 76, 70))
            self.text(cx + 4, cy + 46, n, size=8, color=(200, 195, 184), width=76)
            if i == 0:
                self.badge(cx + 10, cy + 10, 1)
        # 详情卡
        self.rect(320, 20, 420, 420, fill=(44, 44, 46), outline=BORDER)
        self.text(336, 34, "火箭试车台", size=14, bold=True, color=TEXT, width=388)
        self.badge(328, 32, 1)
        desc = self.r.get("DMSNF_EngineTestStand.description", "")
        self.text(336, 66, desc, size=11, color=(206, 200, 188), width=388)
        self.badge(328, 64, 2)
        rows = [("耐久", "300 / 300"), ("建造工作量", "2500"), ("占地", "4 × 4")]
        y = 66 + self.measure(desc, 11, 388) + 14
        for k, v in rows:
            self.text(336, y, k, size=10, color=MUTED)
            self.text(440, y, v, size=10, color=TEXT)
            y += 18


# ---------------------------------------------------------------------------
# S9 工作台配方
# ---------------------------------------------------------------------------
class S9(Shot):
    def __init__(self, rows):
        super().__init__("S9", "工作台 · 载荷配方", 760, 420,
                         [(1, "配方名 (RecipeDef.label)"),
                          (2, "配方说明 (RecipeDef.description，显示在右侧 tooltip)")])
        self.r = rows

    def paint(self):
        self.rect(0, 0, 320, 420, fill=(36, 36, 38))
        self.text(14, 10, "机械加工台　·　制作清单", size=10, color=ACCENT)
        items = ["制造空间目标监视载荷", "制造数据中继载荷", "制造太空站模块载荷"]
        mats = ["60 钢　6 零部件　20 金属陶瓷",
                "50 钢　5 零部件　10 金属陶瓷",
                "400 钢　30 零部件　200 金属陶瓷"]
        y = 36
        for i, n in enumerate(items):
            sel = i == 0
            self.rect(14, y, 292, 46, fill=(62, 58, 50) if sel else (50, 50, 52),
                      outline=ACCENT if sel else None)
            self.text(26, y + 8, n, size=10, color=TEXT if sel else MUTED, width=250)
            self.text(26, y + 26, mats[i], size=8, color=DIM)
            if sel:
                self.badge(18, y + 5, 1)
            y += 52
        # tooltip
        self.rect(340, 30, 400, 300, fill=(40, 40, 42), outline=BORDER)
        self.text(354, 42, "制造空间目标监视载荷", size=12, color=TEXT, width=372)
        desc = self.r.get("DMSNF_Make_SpaceSurveillancePayload.description", "")
        self.text(354, 66, desc, size=10, color=(206, 200, 188), width=372)
        self.badge(346, 64, 2)
        self.text(354, 66 + self.measure(desc, 10, 372) + 12,
                  "需要：机械加工　·　洁净度 ≥ 0.1", size=9, color=MUTED)


# ---------------------------------------------------------------------------
# S10 信件
# ---------------------------------------------------------------------------
class S10(Shot):
    def __init__(self, rows):
        super().__init__("S10", "信件与顶部提示", 760, 240,
                         [(1, "完成信标题 (CompletedLetterLabel)"),
                          (2, "完成信正文 (CompletedLetterText + RecordSuffix)"),
                          (3, "事故信标题 (Notice_AccidentLabel)"),
                          (4, "事故信正文 (Notice_AccidentText)"),
                          (5, "顶部消息条 (Notice_FuelLoaded 等)")])
        self.r = rows

    def paint(self):
        self.rect(16, 8, 340, 44, fill=(52, 50, 44), outline=(96, 88, 72))
        self.text(28, 18, "试车台加注完成：化学发动机试车", size=10, color=TEXT)
        self.badge(20, 14, 5)

        self.rect(16, 66, 356, 150, fill=(40, 40, 42), outline=BORDER)
        self.text(28, 78, "空天试验完成：化学发动机试车", size=11, bold=True, color=TEXT)
        self.badge(20, 76, 1)
        body = "「化学发动机试车」完成，获得 60 航天数据，并取得试验记录。"
        self.text(28, 106, body, size=10, color=(206, 200, 188), width=330)
        self.badge(20, 104, 2)

        self.rect(390, 66, 354, 150, fill=(40, 40, 42), outline=BORDER)
        self.text(402, 78, "试车事故：爆炸", size=11, bold=True, color=RED)
        self.badge(396, 76, 3)
        body2 = "化学发动机试车 在试车中发生爆炸。"
        self.text(402, 106, body2, size=10, color=(206, 200, 188), width=330)
        self.badge(396, 104, 4)


# ---------------------------------------------------------------------------
def render_all(rows: list) -> list[Path]:
    data = {r.key: r.original for r in rows}
    shots = [S1(data), S2(data), S3(data), S4(data), S5(data),
             S6(data), S7(data), S8(data), S9(data), S10(data)]
    return [s.render() for s in shots]


if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).parent))
    import copy_doc
    rws, _ = copy_doc.build_rows()
    for p in render_all(rws):
        print(p)
