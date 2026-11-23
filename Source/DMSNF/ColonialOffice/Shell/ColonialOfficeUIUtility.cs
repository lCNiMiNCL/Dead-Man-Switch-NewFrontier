using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ColonialOfficeUIUtility
	{
		/// <summary>画布（最底层，V1.6 冷中性蓝黑）。</summary>
		internal static readonly Color ColWindowBg = HexRgb("#060708");

		internal static readonly Color ColHeaderBg = HexRgb("#111215");
		internal static readonly Color ColSidebarBg = new Color(0.07f, 0.09f, 0.12f, 0.92f);
		internal static readonly Color ColAccentSilver = HexRgb("#EEF1F5");
		internal static readonly Color ColAccentBlue = HexRgb("#878E98");
		internal static readonly Color ColTextBody = HexRgb("#C3C8CF");
		internal static readonly Color ColTextMuted = HexRgb("#889196");
		internal static readonly Color ColBorder = new Color(1f, 1f, 1f, 0.08f);

		// ══ 色板 V1.6「冷中性蓝黑场」（基线卡 §1.3.1）══
		// 所有中性面取同一族冷中性（H≈220、S≤14%），军绿只作唯一强调；
		// 面差按 ΔL* 判（I-34），不得用 WCAG 比值判面差。
		internal static readonly Color SpecBarBg = HexRgb("#111215");

		/// <summary>1px 结构线（I-06 竖线 / 分界）。</summary>
		internal static readonly Color SpecDivider = HexRgb("#2E323A");

		internal static readonly Color SpecPanelBg = HexRgb("#191C21");
		/// <summary>抬升面：选中块、卡片、浮层（ΔL* ≥12）。</summary>
		internal static readonly Color SpecPanelBgHighlight = HexRgb("#33373F");
		/// <summary>悬停底（交互态，不计入 I-34 的「面」）。</summary>
		internal static readonly Color SpecPanelBgHover = HexRgb("#202328");
		/// <summary>4px 竖条标记（导航分隔、右栏刻度）。Plan_N_Final 实测 #3C424C，登记为独立 token。</summary>
		internal static readonly Color SpecMarker = HexRgb("#3C424C");
		internal static readonly Color SpecAccentMilitary = HexRgb("#85B26F");
		internal static readonly Color SpecMilitaryButton = HexRgb("#5A7A4A");
		/// <summary>I-16：hover 不抬亮填充，只加 1px <see cref="SpecMilitaryText"/> 描边。</summary>
		internal static readonly Color SpecMilitaryButtonHover = HexRgb("#5A7A4A");
		internal static readonly Color SpecWarmCopper = HexRgb("#D48C3C");
		internal static readonly Color SpecWarmCopperHover = HexRgb("#E4A060");
		internal static readonly Color SpecColdCyan = HexRgb("#3A8A7A");
		internal static readonly Color SpecColdCyanHover = HexRgb("#4A9A8A");
		internal static readonly Color SpecColdCyanDisabled = new Color(58f / 255f, 138f / 255f, 122f / 255f, 0.35f);
		internal static readonly Color SpecTextTitle = HexRgb("#EEF1F5");

		/// <summary>次级文字 / 元信息（不压 raise：ΔL* 不足）。</summary>
		internal static readonly Color SpecTextMutedBlue = HexRgb("#878E98");

		internal static readonly Color SpecTextBody = HexRgb("#C3C8CF");
		internal static readonly Color SpecNearBlack = HexRgb("#010101");
		internal static readonly Color SpecDisabledBg = HexRgb("#2A2D34");

		/// <summary>跑马灯字色（底栏已按 I-03 V2 移除，保留 token 供后续复用）。</summary>
		internal static readonly Color SpecMarqueeText = HexRgb("#4A4E56");

		internal static readonly Color SpecWarmWhite = HexRgb("#FBF9F7");
		internal static readonly Color SpecOptionHoverBg = HexRgb("#202328");
		internal static readonly Color SpecDanger = HexRgb("#FF8F78");
		internal static readonly Color SpecAmber = HexRgb("#D1B34B");
		internal static readonly Color SpecStatCardBg = HexRgb("#191C21");
		internal static readonly Color SpecStatusGreen = HexRgb("#85B26F");
		internal static readonly Color SpecShareCyan = HexRgb("#D48C3C");
		internal static readonly Color SpecPortraitPanelBg = new Color(28f / 255f, 34f / 255f, 44f / 255f, 0.92f);

		internal static Color SpecAccentCyan => SpecAccentMilitary;

		private static readonly Dictionary<string, float> AnimStates = new Dictionary<string, float>();

		// Parent fades are independent of GUI.color: child widgets may replace that color.
		// Drawing colors contain only their local alpha and are composed exactly once here.
		private static float contentAlpha = 1f;

		internal static ContentAlphaScope PushContentAlpha(float alpha)
		{
			return new ContentAlphaScope(alpha);
		}

		internal readonly struct ContentAlphaScope : System.IDisposable
		{
			private readonly float previousAlpha;
			private readonly Color previousColor;

			internal ContentAlphaScope(float alpha)
			{
				previousAlpha = contentAlpha;
				previousColor = GUI.color;
				contentAlpha *= Mathf.Clamp01(alpha);
				SetGuiColor(Color.white);
			}

			public void Dispose()
			{
				contentAlpha = previousAlpha;
				GUI.color = previousColor;
			}
		}

		internal static GuiColorScope PreserveGuiColor()
		{
			return new GuiColorScope(GUI.color);
		}

		internal readonly struct GuiColorScope : System.IDisposable
		{
			private readonly Color previousColor;

			internal GuiColorScope(Color color)
			{
				previousColor = color;
			}

			public void Dispose()
			{
				GUI.color = previousColor;
			}
		}

		private static Color WithContentAlpha(Color color)
		{
			color.a *= contentAlpha;
			return color;
		}

		internal static void SetGuiColor(Color color)
		{
			// Accept an uncomposed drawing color, never the current GUI.color.
			GUI.color = WithContentAlpha(color);
		}

		internal static void DrawBoxSolid(Rect rect, Color color)
		{
			using var guiColor = PreserveGuiColor();
			Widgets.DrawBoxSolid(rect, WithContentAlpha(color));
		}

		internal static void DrawLine(Vector2 start, Vector2 end, Color color, float width)
		{
			using var guiColor = PreserveGuiColor();
			// The explicit-color DrawTexture overload also multiplies by GUI.color.
			GUI.color = Color.white;
			Widgets.DrawLine(start, end, WithContentAlpha(color), width);
		}

		internal static void DrawDefIcon(Rect rect, ThingDef def, ThingDef? stuff)
		{
			using var guiColor = PreserveGuiColor();
			// DefIcon chooses its own tint; pass the parent fade through its alpha argument.
			GUI.color = Color.white;
			Widgets.DefIcon(rect, def, stuff, alpha: contentAlpha);
		}

		private static Color HexRgb(string hex)
		{
			if (hex.Length >= 7 && hex[0] == '#')
			{
				int r = HexNibble(hex[1]) * 16 + HexNibble(hex[2]);
				int g = HexNibble(hex[3]) * 16 + HexNibble(hex[4]);
				int b = HexNibble(hex[5]) * 16 + HexNibble(hex[6]);
				return new Color(r / 255f, g / 255f, b / 255f, 1f);
			}

			return Color.white;
		}

		private static int HexNibble(char c)
		{
			if (c >= '0' && c <= '9')
			{
				return c - '0';
			}

			if (c >= 'a' && c <= 'f')
			{
				return 10 + (c - 'a');
			}

			if (c >= 'A' && c <= 'F')
			{
				return 10 + (c - 'A');
			}

			return 0;
		}

		internal static Texture2D TryLoadColonialOfficeHeaderIcon()
		{
			return ContentFinder<Texture2D>.Get("UI/DMSNF_ModIcon", false);
		}

		internal static Texture2D TryLoadLinPortrait()
		{
			return ContentFinder<Texture2D>.Get("UI/Lin", false);
		}

		/// <summary>首页主视觉（I-24 第②类，全站唯一图像）。落位 1016×543，1× 贴图。缺失时首页降级为纯面板。</summary>
		internal static Texture2D TryLoadHomeMainVisual()
		{
			return ContentFinder<Texture2D>.Get("UI/ColonialOffice/HomeMainVisual_v4", false);
		}

		internal static Texture2D TryLoadConsultCardIcon(int cardIndex)
		{
			string path;
			switch (cardIndex)
			{
				case 0:
					path = "UI/ColonialOffice/ConsultCard_Qualification";
					break;
				case 1:
					path = "UI/ColonialOffice/ConsultCard_Procurement";
					break;
				default:
					path = "UI/ColonialOffice/ConsultCard_Support";
					break;
			}

			return ContentFinder<Texture2D>.Get(path, false);
		}

		internal static Texture2D TryLoadAboutBlueprint()
		{
			return ContentFinder<Texture2D>.Get("UI/ColonialOffice/AboutBlueprint", false);
		}

		internal static Texture2D TryLoadAboutPageTurnIcon(bool isNext)
		{
			string path = isNext ? "UI/ColonialOffice/PageTurnRight" : "UI/ColonialOffice/PageTurnLeft";
			return ContentFinder<Texture2D>.Get(path, false);
		}

		/// <summary>
		/// 档案翻页键：优先 32×32 贴图（<see cref="TryLoadAboutPageTurnIcon"/>），缺失则 L 形矢量；命中区 24×24 居中于贴图。
		/// </summary>
		internal static bool DrawAboutPageTurnButton(Rect iconRect, bool isNext, bool enabled, string animKey)
		{
			using var guiColor = PreserveGuiColor();
			const float AboutPageTurnHitSize = 24f;
			const float AboutPageTurnLineWidth = 1.5f;
			const float arm = 12f;
			Rect hit = new Rect(
				iconRect.x + (iconRect.width - AboutPageTurnHitSize) * 0.5f,
				iconRect.y + (iconRect.height - AboutPageTurnHitSize) * 0.5f,
				AboutPageTurnHitSize,
				AboutPageTurnHitSize);
			bool hover = enabled && Mouse.IsOver(hit);
			float hoverT = enabled ? GetEaseTowardTarget(animKey ?? "aboutTurn", hover, 0.12f) : 0f;
			Color disabledCol = new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.30f);
			Color enabledBase = new Color(SpecWarmCopper.r, SpecWarmCopper.g, SpecWarmCopper.b, 0.55f);
			Color lineCol = enabled ? Color.Lerp(enabledBase, SpecWarmCopper, hoverT) : disabledCol;
			Texture2D tex = TryLoadAboutPageTurnIcon(isNext);
			if (tex != null)
			{
				SetGuiColor(lineCol);
				GUI.DrawTexture(iconRect, tex, ScaleMode.ScaleToFit);
				SetGuiColor(Color.white);
			}
			else
			{
				Vector2 v = hit.center;
				if (isNext)
				{
					DrawLine(v, new Vector2(v.x + arm, v.y), lineCol, AboutPageTurnLineWidth);
					DrawLine(v, new Vector2(v.x, v.y + arm), lineCol, AboutPageTurnLineWidth);
				}
				else
				{
					DrawLine(new Vector2(v.x - arm, v.y), v, lineCol, AboutPageTurnLineWidth);
					DrawLine(v, new Vector2(v.x, v.y + arm), lineCol, AboutPageTurnLineWidth);
				}
			}

			return enabled && Widgets.ButtonInvisible(hit, false);
		}

		internal static void DrawColoredLabel(Rect r, string text, Color color, GameFont font = GameFont.Small, TextAnchor anchor = TextAnchor.UpperLeft)
		{
			using var guiColor = PreserveGuiColor();
			GameFont prev = Text.Font;
			TextAnchor prevAnchor = Text.Anchor;
			try
			{
				Text.Font = font;
				Text.Anchor = anchor;
				SetGuiColor(color);
				Widgets.Label(r, text);
			}
			finally
			{
				Text.Anchor = prevAnchor;
				Text.Font = prev;
			}
		}

		/// <summary>若 Tiny 下测量宽度过小（疑似缺字形），回退 ASCII；不改变全局字体状态。</summary>
		internal static string SafeSymbol(string unicode, string asciiFallback)
		{
			if (unicode.NullOrEmpty())
			{
				return asciiFallback;
			}

			GameFont prev = Text.Font;
			Text.Font = GameFont.Tiny;
			float w = Text.CalcSize(unicode).x;
			Text.Font = prev;
			if (w < 1f)
			{
				return asciiFallback;
			}

			return unicode;
		}

		internal static void DrawLeftAccentStrip(Rect contentRect, float stripW, Color stripColor, Color fillColor)
		{
			DrawBoxSolid(contentRect, fillColor);
			if (stripW > 0.01f)
			{
				DrawBoxSolid(new Rect(contentRect.x, contentRect.y, stripW, contentRect.height), stripColor);
			}
		}

		internal static bool DrawTextLink(Rect r, string text, Color baseColor, Color hoverColor, GameFont font = GameFont.Small)
		{
			bool hover = Mouse.IsOver(r);
			bool prevWw = Text.WordWrap;
			Text.WordWrap = false;
			DrawColoredLabel(r, text, hover ? hoverColor : baseColor, font, TextAnchor.MiddleLeft);
			Text.WordWrap = prevWw;
			return Widgets.ButtonInvisible(r, false);
		}

		internal static bool DrawMilitaryServiceButton(Rect r, string label, bool enabled, Color? disabledTextColor = null)
		{
			bool hover = enabled && Mouse.IsOver(r);
			Color bg = enabled ? (hover ? SpecMilitaryButtonHover : SpecMilitaryButton) : SpecDisabledBg;
			DrawBoxSolid(r, bg);
			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = GameFont.Small;
			Color textDisabled = disabledTextColor ?? SpecTextMutedBlue;
			DrawColoredLabel(r, label, enabled ? SpecWarmWhite : textDisabled, GameFont.Small, TextAnchor.MiddleCenter);
			Text.Anchor = TextAnchor.UpperLeft;
			return enabled && Widgets.ButtonInvisible(r, false);
		}

		internal static bool DrawDutyOptionButton(Rect r, string label, bool enabled)
		{
			using var guiColor = PreserveGuiColor();
			bool hover = enabled && Mouse.IsOver(r);
			Color bg = enabled ? (hover ? SpecOptionHoverBg : SpecBarBg) : SpecDisabledBg;
			DrawBoxSolid(r, bg);
			if (enabled && hover)
			{
				SetGuiColor(SpecAccentMilitary);
				Widgets.DrawBox(r, 1, null);
				SetGuiColor(Color.white);
			}
			else if (enabled)
			{
				SetGuiColor(SpecDivider);
				Widgets.DrawBox(r, 1, null);
				SetGuiColor(Color.white);
			}

			const float chevronPadL = 6f;
			const float chevronW = 10f;
			GameFont prevF = Text.Font;
			TextAnchor prevA = Text.Anchor;
			Text.Font = GameFont.Tiny;
			Text.Anchor = TextAnchor.MiddleLeft;
			float chevA = enabled && hover ? 1f : 0.45f;
			Color chevCol = new Color(SpecStatusGreen.r, SpecStatusGreen.g, SpecStatusGreen.b, chevA);
			DrawColoredLabel(new Rect(r.x + chevronPadL, r.y, chevronW, r.height), ">", chevCol, GameFont.Tiny, TextAnchor.MiddleLeft);
			Text.Font = GameFont.Small;
			Text.Anchor = TextAnchor.MiddleCenter;
			float labelLeft = r.x + chevronPadL + chevronW;
			DrawColoredLabel(new Rect(labelLeft, r.y, r.xMax - labelLeft - 6f, r.height), label, enabled ? SpecTextTitle : SpecTextMutedBlue, GameFont.Small, TextAnchor.MiddleCenter);
			Text.Anchor = prevA;
			Text.Font = prevF;
			return enabled && Widgets.ButtonInvisible(r, false);
		}

		internal static void DrawChatBubbleStaff(Rect r, string text)
		{
			const float strip = 3f;
			DrawBoxSolid(r, SpecBarBg);
			DrawBoxSolid(new Rect(r.x, r.y, strip, r.height), SpecMilitaryButton);
			Rect textR = new Rect(r.x + strip + 6f, r.y + 6f, r.width - strip - 10f, r.height - 12f);
			DrawColoredLabel(textR, text, SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
		}

		internal static void DrawChatBubblePlayer(Rect r, string text)
		{
			DrawBoxSolid(r, SpecMilitaryButton);
			Rect textR = r.ContractedBy(6f);
			DrawColoredLabel(textR, text, SpecWarmWhite, GameFont.Small, TextAnchor.UpperRight);
		}

		internal static void DrawLightGrid(Rect area, Color lineColor, float step)
		{
			using var guiColor = PreserveGuiColor();
			SetGuiColor(lineColor);
			for (float x = area.x; x < area.xMax; x += step)
			{
				Widgets.DrawLineVertical(x, area.y, area.height);
			}

			for (float y = area.y; y < area.yMax; y += step)
			{
				Widgets.DrawLineHorizontal(area.x, y, area.width);
			}

			SetGuiColor(Color.white);
		}

		internal static void DrawCornerLBrackets(Rect area, Color lineColor, float inset = 6f, float arm = 14f)
		{
			using var guiColor = PreserveGuiColor();
			SetGuiColor(lineColor);
			float x0 = area.x + inset;
			float y0 = area.y + inset;
			float x1 = area.xMax - inset;
			float y1 = area.yMax - inset;
			Widgets.DrawLineHorizontal(x0, y0, arm);
			Widgets.DrawLineVertical(x0, y0, arm);
			Widgets.DrawLineHorizontal(x1 - arm, y0, arm);
			Widgets.DrawLineVertical(x1, y0, arm);
			Widgets.DrawLineHorizontal(x0, y1, arm);
			Widgets.DrawLineVertical(x0, y1 - arm, arm);
			Widgets.DrawLineHorizontal(x1 - arm, y1, arm);
			Widgets.DrawLineVertical(x1, y1 - arm, arm);
			SetGuiColor(Color.white);
		}

		/// <summary>半开放 L 标：仅左上与右下两角（资质许可申请面板等）。不改变 <see cref="DrawCornerLBrackets"/> 四角行为。</summary>
		internal static void DrawCornerLBracketsTLBR(Rect area, Color lineColor, float inset = 6f, float arm = 14f)
		{
			using var guiColor = PreserveGuiColor();
			SetGuiColor(lineColor);
			float x0 = area.x + inset;
			float y0 = area.y + inset;
			float x1 = area.xMax - inset;
			float y1 = area.yMax - inset;
			Widgets.DrawLineHorizontal(x0, y0, arm);
			Widgets.DrawLineVertical(x0, y0, arm);
			Widgets.DrawLineHorizontal(x1 - arm, y1, arm);
			Widgets.DrawLineVertical(x1, y1 - arm, arm);
			SetGuiColor(Color.white);
		}

		internal static void DrawStatMetricCard(Rect r, string label, string value, Color valueColor)
		{
			using var guiColor = PreserveGuiColor();
			DrawBoxSolid(r, SpecStatCardBg);
			SetGuiColor(SpecDivider);
			Widgets.DrawBox(r, 1, null);
			SetGuiColor(Color.white);
			Rect inner = r.ContractedBy(4f);
			Rect top = new Rect(inner.x, inner.y, inner.width, 14f);
			Rect bottom = new Rect(inner.x, inner.y + 16f, inner.width, inner.height - 16f);
			DrawColoredLabel(top, label, SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			DrawColoredLabel(bottom, value, valueColor, GameFont.Medium, TextAnchor.UpperLeft);
			if (Mouse.IsOver(r))
			{
				string tip = label + "\n" + value;
				int tipId = Gen.HashCombineInt(Gen.HashCombineInt(r.GetHashCode(), label.GetHashCode()), value.GetHashCode());
				TooltipHandler.TipRegion(r, new TipSignal(tip, tipId));
			}
		}

		internal static bool DrawSidebarNavButton(Rect r, string label, bool selected, string animKey)
		{
			DrawNavButtonCore(r, label, selected, animKey, GameFont.Small, drawTabBottomAccent: false);
			return Widgets.ButtonInvisible(r, true);
		}

		internal static bool DrawMainNavTab(Rect r, string label, bool selected, string animKey, int tipUniqueId, string tooltip, GameFont labelFont)
		{
			DrawNavButtonCore(r, label, selected, animKey, labelFont, drawTabBottomAccent: true);
			if (!tooltip.NullOrEmpty() && Mouse.IsOver(r))
			{
				TooltipHandler.TipRegion(r, new TipSignal(tooltip, tipUniqueId));
			}

			return Widgets.ButtonInvisible(r, true);
		}

		private static void DrawNavButtonCore(Rect r, string label, bool selected, string animKey, GameFont labelFont, bool drawTabBottomAccent)
		{
			using var guiColor = PreserveGuiColor();
			GameFont prevFont = Text.Font;
			TextAnchor prevAnchor = Text.Anchor;
			bool hover = Mouse.IsOver(r);
			float t = GetAnimAlpha(animKey ?? label, hover);
			Color baseBg = selected ? new Color(0.08f, 0.1f, 0.14f, 1f) : SpecBarBg;
			Color hoverBlend = SpecPanelBgHover;
			Color bg = Color.Lerp(baseBg, hoverBlend, hover ? Mathf.Max(0.25f, t) : 0f);
			DrawBoxSolid(r, bg);
			if (hover && t > 0.01f)
			{
				float glow = Mathf.Lerp(0f, 0.35f, t);
				SetGuiColor(new Color(SpecAccentMilitary.r, SpecAccentMilitary.g, SpecAccentMilitary.b, glow * 0.45f));
				Widgets.DrawBox(r.ExpandedBy(1f), 1, null);
				SetGuiColor(Color.white);
			}

			SetGuiColor(SpecDivider);
			Widgets.DrawBox(r, 1, null);
			if (drawTabBottomAccent && selected)
			{
				SetGuiColor(SpecAccentMilitary);
				DrawBoxSolid(new Rect(r.x, r.yMax - 2f, r.width, 2f), SpecAccentMilitary);
				SetGuiColor(Color.white);
			}

			SetGuiColor(Color.white);
			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = labelFont;
			Color textCol = selected ? SpecTextTitle : Color.Lerp(SpecTextMutedBlue, SpecTextTitle, t * 0.85f);
			SetGuiColor(textCol);
			Widgets.Label(r, label);
			SetGuiColor(Color.white);
			Text.Anchor = prevAnchor;
			Text.Font = prevFont;
		}

		internal static bool DrawActionButton(Rect r, string label, bool enabled, Color? disabledTextColor = null)
		{
			return DrawMilitaryServiceButton(r, label, enabled, disabledTextColor);
		}

		/// <summary>支援服务频道 Tab：透明底、居中 Small、选中底 2px accent。</summary>
		internal static bool DrawSupportChannelTab(Rect r, string label, bool selected, Color accent, string animKey)
		{
			bool hover = Mouse.IsOver(r);
			float t = GetAnimAlpha(animKey ?? label, hover);
			GameFont prevFont = Text.Font;
			TextAnchor prevAnchor = Text.Anchor;
			Text.Font = GameFont.Small;
			Text.Anchor = TextAnchor.MiddleCenter;
			Color textCol = selected ? accent : Color.Lerp(SpecTextMutedBlue, SpecTextTitle, t * 0.85f);
			if (hover && !selected)
			{
				textCol = SpecTextTitle;
			}

			DrawColoredLabel(r, label, textCol, GameFont.Small, TextAnchor.MiddleCenter);
			if (selected)
			{
				DrawBoxSolid(new Rect(r.x, r.yMax - 2f, r.width, 2f), accent);
			}
			else if (hover)
			{
				Color bar = new Color(accent.r, accent.g, accent.b, 0.3f);
				DrawBoxSolid(new Rect(r.x, r.yMax - 2f, r.width, 2f), bar);
			}

			Text.Anchor = prevAnchor;
			Text.Font = prevFont;
			return Widgets.ButtonInvisible(r, false);
		}

		/// <summary>暖铜/军绿/冷青等强调色主按钮。</summary>
		internal static bool DrawTintedActionButton(Rect r, string label, bool enabled, Color normal, Color hover, Color? disabledTextColor = null, Color? disabledBg = null)
		{
			bool isHover = enabled && Mouse.IsOver(r);
			Color bg = enabled ? (isHover ? hover : normal) : (disabledBg ?? SpecDisabledBg);
			DrawBoxSolid(r, bg);
			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = GameFont.Small;
			Color textDisabled = disabledTextColor ?? SpecDisabledBg;
			DrawColoredLabel(r, label, enabled ? SpecWarmWhite : textDisabled, GameFont.Small, TextAnchor.MiddleCenter);
			Text.Anchor = TextAnchor.UpperLeft;
			return enabled && Widgets.ButtonInvisible(r, false);
		}

		internal const float MissionDecorativeDividerPadV = 6f;

		/// <summary>军事简报区块间 60% 宽装饰横线占用高度（上 6 + 线 1 + 下 6）。</summary>
		internal static float MeasureDecorativeDividerHeight()
		{
			return MissionDecorativeDividerPadV + 1f + MissionDecorativeDividerPadV;
		}

		/// <summary>军事简报区块间 60% 宽装饰横线（SpecDivider alpha 0.15）。</summary>
		internal static void AdvanceDecorativeDivider(Rect inner, ref float y)
		{
			y += MissionDecorativeDividerPadV;
			Color divCol = new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.15f);
			float lineW = inner.width * 0.6f;
			float lineX = inner.x + inner.width * 0.2f;
			DrawBoxSolid(new Rect(lineX, y, lineW, 1f), divCol);
			y += 1f + MissionDecorativeDividerPadV;
		}

		/// <summary>左导航底部 1px 横线（SpecDivider alpha 0.2）。</summary>
		internal static void DrawChannelNavBottomDivider(Rect navRect, float y)
		{
			Color lineCol = new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.2f);
			DrawBoxSolid(new Rect(navRect.x, y, navRect.width, 1f), lineCol);
		}

		/// <summary>支援服务左导航项：竖条 0↔4px 过渡 + 文字色同步 0.12s。</summary>
		internal static bool DrawSupportChannelNavItem(Rect r, string label, bool selected, Color accent, string stripAnimKey)
		{
			float stripT = GetEaseTowardTarget(stripAnimKey ?? label, selected, 0.12f);
			if (selected)
			{
				Color selBg = new Color(accent.r, accent.g, accent.b, 0.04f);
				DrawBoxSolid(r, selBg);
			}
			else if (Mouse.IsOver(r))
			{
				Color hoverBg = new Color(accent.r, accent.g, accent.b, 0.05f);
				DrawBoxSolid(r, hoverBg);
			}

			const float stripMaxW = 4f;
			const float stripH = 28f;
			float stripW = stripMaxW * stripT;
			if (stripW > 0.01f)
			{
				float sy = r.y + (r.height - stripH) * 0.5f;
				DrawBoxSolid(new Rect(r.x, sy, stripW, stripH), accent);
			}

			const float textPadL = 12f;
			Color textCol = Color.Lerp(SpecTextMutedBlue, accent, stripT);
			if (!selected && Mouse.IsOver(r))
			{
				textCol = SpecTextTitle;
			}

			GameFont prevFont = Text.Font;
			TextAnchor prevAnchor = Text.Anchor;
			Text.Font = GameFont.Small;
			Text.Anchor = TextAnchor.MiddleLeft;
			DrawColoredLabel(new Rect(r.x + textPadL, r.y, r.width - textPadL - 4f, r.height), label, textCol, GameFont.Small, TextAnchor.MiddleLeft);
			Text.Anchor = prevAnchor;
			Text.Font = prevFont;
			return Widgets.ButtonInvisible(r, false);
		}

		/// <summary>导航栏右缘 1px 微线（SpecDivider alpha 0.15）。</summary>
		internal static void DrawChannelNavEdgeLine(Rect navRect)
		{
			Color lineCol = new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.15f);
			DrawBoxSolid(new Rect(navRect.xMax - 1f, navRect.y, 1f, navRect.height), lineCol);
		}

		internal const float MissionBriefInnerPad = 16f;
		internal const float MissionBriefDescMaxLines = 3f;

		/// <summary>L 角标简报外框；返回内层内容区（已铺底色）。</summary>
		internal static Rect BeginMissionBriefPanel(Rect frame, float innerPad = MissionBriefInnerPad)
		{
			using var guiColor = PreserveGuiColor();
			DrawCornerLBracketsTLBR(frame, SpecDivider, inset: 6f, arm: 12f);
			Rect inner = frame.ContractedBy(innerPad);
			DrawBoxSolid(inner, SpecPanelBg);
			SetGuiColor(SpecDivider);
			Widgets.DrawBox(inner, 1, null);
			SetGuiColor(Color.white);
			return inner;
		}

		internal static float GetLineHeight(GameFont font)
		{
			GameFont pf = Text.Font;
			Text.Font = font;
			float h = Text.LineHeight;
			Text.Font = pf;
			return h;
		}

		internal static void DrawBriefTitleRow(Rect inner, ref float y, string title, float afterGap = 8f)
		{
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), title, SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			y += Text.LineHeight + afterGap;
			Text.Font = pf;
		}

		internal static void DrawBriefTitleCostRow(Rect inner, ref float y, string title, string cost)
		{
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			float titleW = inner.width - 140f;
			DrawColoredLabel(new Rect(inner.x, y, titleW, Text.LineHeight), title, SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			DrawColoredLabel(new Rect(inner.xMax - 136f, y, 136f, Text.LineHeight), cost, SpecAmber, GameFont.Tiny, TextAnchor.MiddleRight);
			Text.Font = pf;
			y += Text.LineHeight + 8f;
		}

		internal static float MeasureBriefDescriptionHeight(string text, float width, GameFont font = GameFont.Tiny)
		{
			if (text.NullOrEmpty())
			{
				return 0f;
			}

			GameFont pf = Text.Font;
			Text.Font = font;
			float lineH = Text.LineHeight;
			float maxH = lineH * MissionBriefDescMaxLines;
			float h = Mathf.Min(Text.CalcHeight(text, width), maxH);
			Text.Font = pf;
			return h;
		}

		internal static float DrawBriefDescription(Rect inner, ref float y, string text, GameFont font = GameFont.Tiny, float afterGap = 8f)
		{
			if (text.NullOrEmpty())
			{
				return 0f;
			}

			GameFont pf = Text.Font;
			Text.Font = font;
			float h = MeasureBriefDescriptionHeight(text, inner.width, font);
			DrawColoredLabel(new Rect(inner.x, y, inner.width, h), text, SpecTextMutedBlue, font, TextAnchor.UpperLeft);
			Text.Font = pf;
			y += h + afterGap;
			return h;
		}

		internal static float MeasureSupportConditionListHeight(IList<ColonialOfficeSupportConditionRow> rows, float width, GameFont headerFont = GameFont.Tiny)
		{
			GameFont pf = Text.Font;
			Text.Font = headerFont;
			float h = Text.LineHeight + 6f;
			Text.Font = GameFont.Tiny;
			if (rows != null)
			{
				h += rows.Count * (Text.LineHeight + 4f);
			}

			Text.Font = pf;
			return h;
		}

		internal static float DrawSupportConditionList(Rect inner, ref float y, IList<ColonialOfficeSupportConditionRow> rows, GameFont headerFont = GameFont.Tiny)
		{
			GameFont pf = Text.Font;
			Text.Font = headerFont;
			DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), "DMSNF_ColonialOffice_Support_Conditions_Header".Translate(), SpecTextMutedBlue, headerFont, TextAnchor.UpperLeft);
			y += Text.LineHeight + 6f;
			Text.Font = GameFont.Tiny;

			if (rows != null)
			{
				for (int i = 0; i < rows.Count; i++)
				{
					DrawSupportConditionLine(new Rect(inner.x, y, inner.width, Text.LineHeight), rows[i]);
					y += Text.LineHeight + 4f;
				}
			}

			Text.Font = pf;
			y += 4f;
			return y;
		}

		internal static void DrawSupportConditionLine(Rect line, ColonialOfficeSupportConditionRow row)
		{
			string mark = row.Passed ? "[√]" : "[✗]";
			Color markCol = row.Passed ? SpecStatusGreen : SpecDanger;
			Color textCol = row.Passed
				? SpecTextMutedBlue
				: (row.UrgentFail ? SpecDanger : SpecAmber);

			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			Vector2 mw = Text.CalcSize(mark);
			DrawColoredLabel(new Rect(line.x, line.y, mw.x + 4f, line.height), mark, markCol, GameFont.Tiny, TextAnchor.MiddleLeft);
			DrawColoredLabel(new Rect(line.x + mw.x + 6f, line.y, line.width - mw.x - 6f, line.height), row.Label, textCol, GameFont.Tiny, TextAnchor.MiddleLeft);
			Text.Font = pf;
		}

		/// <summary>编队选项卡 112×44；返回是否点击切换选中。</summary>
		internal static bool DrawCombatGroupOptionCard(Rect r, string labelLine, string descLine, bool selected, bool enabled, Color accent, string animKey)
		{
			using var guiColor = PreserveGuiColor();
			float selT = GetEaseTowardTarget(animKey ?? "combatGrp", selected, 0.12f);
			bool hover = enabled && Mouse.IsOver(r);

			if (!enabled)
			{
				string tip = "DMSNF_ColonialOffice_Support_CombatGroup_DisabledTip".Translate();
				if (!tip.NullOrEmpty() && Mouse.IsOver(r))
				{
					TooltipHandler.TipRegion(r, tip);
				}
			}

			if (enabled && selected)
			{
				Color fill = new Color(accent.r, accent.g, accent.b, Mathf.Lerp(0.08f, 0.15f, selT));
				DrawBoxSolid(r, fill);
				SetGuiColor(accent);
				Widgets.DrawBox(r, 1, null);
				SetGuiColor(Color.white);
			}
			else if (enabled)
			{
				if (hover)
				{
					DrawBoxSolid(r, SpecPanelBgHighlight);
				}

				Color border = hover ? new Color(accent.r, accent.g, accent.b, 0.7f) : new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.3f);
				SetGuiColor(border);
				Widgets.DrawBox(r, 1, null);
				SetGuiColor(Color.white);
			}
			else
			{
				SetGuiColor(new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.1f));
				Widgets.DrawBox(r, 1, null);
				SetGuiColor(Color.white);
			}

			GameFont pf = Text.Font;
			TextAnchor pa = Text.Anchor;
			Text.Font = GameFont.Tiny;
			float midY = r.y + r.height * 0.5f;
			Color titleCol = enabled ? SpecTextTitle : SpecDisabledBg;
			Color descCol = enabled ? SpecTextMutedBlue : SpecDisabledBg;
			DrawColoredLabel(new Rect(r.x, midY - Text.LineHeight - 1f, r.width, Text.LineHeight), labelLine, titleCol, GameFont.Tiny, TextAnchor.MiddleCenter);
			DrawColoredLabel(new Rect(r.x, midY + 1f, r.width, Text.LineHeight), descLine, descCol, GameFont.Tiny, TextAnchor.MiddleCenter);
			Text.Font = pf;
			Text.Anchor = pa;

			return enabled && Widgets.ButtonInvisible(r, false);
		}

		/// <summary>固定编队卡：虚线框、无悬停高亮。</summary>
		internal static void DrawCombatGroupFixedCard(Rect r, string labelLine, string fixedTag, string tooltip)
		{
			using var guiColor = PreserveGuiColor();
			if (!tooltip.NullOrEmpty())
			{
				TooltipHandler.TipRegion(r, tooltip);
			}

			SetGuiColor(new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.35f));
			DrawDashedLineHorizontal(r.x, r.y, r.width, 3f, 4f);
			DrawDashedLineHorizontal(r.x, r.yMax, r.width, 3f, 4f);
			DrawDashedLineVertical(r.x, r.y, r.height, 3f, 4f);
			DrawDashedLineVertical(r.xMax, r.y, r.height, 3f, 4f);
			SetGuiColor(Color.white);

			GameFont pf = Text.Font;
			TextAnchor pa = Text.Anchor;
			Text.Font = GameFont.Tiny;
			float midY = r.y + r.height * 0.5f;
			DrawColoredLabel(new Rect(r.x, midY - Text.LineHeight - 1f, r.width, Text.LineHeight), labelLine, SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleCenter);
			DrawColoredLabel(new Rect(r.x, midY + 1f, r.width, Text.LineHeight), fixedTag, SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleCenter);
			Text.Font = pf;
			Text.Anchor = pa;
		}

		/// <summary>外部雇佣服务门户行（45px 高，随面板 ×1.25）；返回是否点击并触发 <paramref name="onClick"/>。</summary>
		internal static bool DrawExternalServiceRow(Rect r, string serviceName, string serviceDesc, bool enabled, System.Action onClick)
		{
			bool hover = enabled && Mouse.IsOver(r);
			DrawBoxSolid(r, hover ? SpecPanelBgHighlight : SpecPanelBg);
			Color rowDivCol = new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.08f);
			DrawBoxSolid(new Rect(r.x, r.yMax - 1f, r.width, 1f), rowDivCol);

			const float chevronW = 17.5f;
			const float namePadL = 5f;
			const float nameDescGap = 5f;
			GameFont prevFont = Text.Font;
			Text.Font = GameFont.Small;
			float nameW = Mathf.Min(Text.CalcSize(serviceName).x + 10f, r.width * 0.38f);
			Text.Font = GameFont.Tiny;

			Color nameCol = enabled ? (hover ? SpecStatusGreen : SpecTextTitle) : SpecDisabledBg;
			Color descCol = enabled ? SpecTextMutedBlue : SpecDisabledBg;
			Color chevCol = enabled && hover ? SpecWarmCopper : SpecTextMutedBlue;

			DrawColoredLabel(new Rect(r.x + namePadL, r.y, nameW, r.height), serviceName, nameCol, GameFont.Small, TextAnchor.MiddleLeft);
			float descX = r.x + namePadL + nameW + nameDescGap;
			float descW = r.width - namePadL - nameW - nameDescGap - chevronW - nameDescGap;
			if (descW > 20f)
			{
				DrawColoredLabel(new Rect(descX, r.y, descW, r.height), serviceDesc, descCol, GameFont.Tiny, TextAnchor.MiddleLeft);
			}

			DrawColoredLabel(new Rect(r.xMax - chevronW - 2f, r.y, chevronW, r.height), "›", chevCol, GameFont.Tiny, TextAnchor.MiddleLeft);
			Text.Font = prevFont;

			if (enabled && Widgets.ButtonInvisible(r, false))
			{
				onClick?.Invoke();
				return true;
			}

			return false;
		}

		/// <summary>频道内容区空状态：Small + SpecDisabledBg，无面板。</summary>
		internal static void DrawChannelEmptyState(Rect contentRect, string message)
		{
			if (message.NullOrEmpty())
			{
				return;
			}

			GameFont pf = Text.Font;
			TextAnchor pa = Text.Anchor;
			Text.Font = GameFont.Small;
			Text.Anchor = TextAnchor.MiddleCenter;
			float th = Text.CalcHeight(message, contentRect.width);
			Rect tr = new Rect(contentRect.x, contentRect.y + (contentRect.height - th) * 0.5f, contentRect.width, th);
			DrawColoredLabel(tr, message, SpecDisabledBg, GameFont.Small, TextAnchor.MiddleCenter);
			Text.Anchor = pa;
			Text.Font = pf;
		}

		/// <summary>编队 Segmented：返回新选中索引；<paramref name="forceAllDisabled"/> 时全灰无底色。</summary>
		internal static int DrawSegmentedChoice(Rect row, string[] labels, int selectedIndex, bool[] enabledMask, Color accent, bool forceAllDisabled = false, string rowTooltip = null!)
		{
			using var guiColor = PreserveGuiColor();
			if (labels == null || labels.Length == 0)
			{
				return selectedIndex;
			}

			if (!rowTooltip.NullOrEmpty() && (forceAllDisabled || Mouse.IsOver(row)))
			{
				TooltipHandler.TipRegion(row, rowTooltip);
			}

			float gap = 4f;
			float segW = (row.width - gap * (labels.Length - 1)) / labels.Length;
			float x = row.x;
			int newSel = selectedIndex;
			for (int i = 0; i < labels.Length; i++)
			{
				bool segEnabled = !forceAllDisabled && (enabledMask == null || i >= enabledMask.Length || enabledMask[i]);
				bool sel = i == selectedIndex;
				Rect seg = new Rect(x, row.y, segW, row.height);
				if (segEnabled)
				{
					Color bg = sel ? accent : SpecBarBg;
					DrawBoxSolid(seg, bg);
					SetGuiColor(SpecDivider);
					Widgets.DrawBox(seg, 1, null);
					SetGuiColor(Color.white);
				}

				Color textCol = !segEnabled ? SpecDisabledBg : (sel ? SpecWarmWhite : SpecTextMutedBlue);
				DrawColoredLabel(seg, labels[i], textCol, GameFont.Tiny, TextAnchor.MiddleCenter);
				if (segEnabled && Widgets.ButtonInvisible(seg, false) && i != selectedIndex)
				{
					newSel = i;
				}

				x += segW + gap;
			}

			return newSel;
		}

		/// <summary>军事简报 Segmented：透明底 / 悬停军绿底线 / 选中军绿底。</summary>
		internal static int DrawMissionSegmentedChoice(Rect row, string[] labels, int selectedIndex, bool[] enabledMask, string animKeyPrefix = "milSeg", string[] disabledTooltips = null!)
		{
			using var guiColor = PreserveGuiColor();
			if (labels == null || labels.Length == 0)
			{
				return selectedIndex;
			}

			float gap = 4f;
			float segW = (row.width - gap * (labels.Length - 1)) / labels.Length;
			float x = row.x;
			int newSel = selectedIndex;
			for (int i = 0; i < labels.Length; i++)
			{
				bool segEnabled = enabledMask == null || i >= enabledMask.Length || enabledMask[i];
				bool sel = i == selectedIndex;
				bool hover = segEnabled && Mouse.IsOver(new Rect(x, row.y, segW, row.height));
				Rect seg = new Rect(x, row.y, segW, row.height);

				if (segEnabled && sel)
				{
					DrawBoxSolid(seg, SpecMilitaryButton);
					SetGuiColor(SpecDivider);
					Widgets.DrawBox(seg, 1, null);
					SetGuiColor(Color.white);
				}
				else if (segEnabled && hover)
				{
					float hoverT = GetEaseTowardTarget((animKeyPrefix ?? "milSeg") + "_h" + i, true, 0.12f);
					Color lineCol = new Color(SpecMilitaryButton.r, SpecMilitaryButton.g, SpecMilitaryButton.b, hoverT);
					DrawBoxSolid(new Rect(seg.x, seg.yMax - 1f, seg.width, 1f), lineCol);
				}
				else if (!segEnabled)
				{
					GetEaseTowardTarget((animKeyPrefix ?? "milSeg") + "_h" + i, false, 0.12f);
				}

				Color textCol = !segEnabled ? SpecDisabledBg : (sel ? SpecWarmWhite : (hover ? SpecTextTitle : SpecTextMutedBlue));
				DrawColoredLabel(seg, labels[i], textCol, GameFont.Tiny, TextAnchor.MiddleCenter);
				if (segEnabled && Widgets.ButtonInvisible(seg, false) && i != selectedIndex)
				{
					newSel = i;
				}
				else if (!segEnabled && disabledTooltips != null && i < disabledTooltips.Length && !disabledTooltips[i].NullOrEmpty())
				{
					TooltipHandler.TipRegion(seg, disabledTooltips[i]);
				}

				x += segW + gap;
			}

			return newSel;
		}

		internal static float MeasureThreeColumnTableHeight(int rowCount, GameFont headerFont = GameFont.Tiny, GameFont rowFont = GameFont.Tiny)
		{
			if (rowCount <= 0)
			{
				rowCount = 1;
			}

			GameFont pf = Text.Font;
			Text.Font = headerFont;
			float h = Text.LineHeight + 6f;
			Text.Font = rowFont;
			h += rowCount * (Text.LineHeight + 4f) + 4f;
			Text.Font = pf;
			return h;
		}

		internal static float DrawThreeColumnTable(
			Rect area,
			ref float y,
			string headerName,
			string headerRole,
			string headerCount,
			IList<ColonialOfficeCompositionRow> rows,
			GameFont headerFont = GameFont.Tiny,
			GameFont rowFont = GameFont.Tiny)
		{
			GameFont pf = Text.Font;
			Text.Font = headerFont;
			float colNameW = area.width * 0.35f;
			float colRoleW = area.width * 0.30f;
			float colCountW = area.width - colNameW - colRoleW;

			DrawColoredLabel(new Rect(area.x, y, colNameW, Text.LineHeight), headerName, SpecTextMutedBlue, headerFont, TextAnchor.UpperLeft);
			DrawColoredLabel(new Rect(area.x + colNameW, y, colRoleW, Text.LineHeight), headerRole, SpecTextMutedBlue, headerFont, TextAnchor.UpperLeft);
			DrawColoredLabel(new Rect(area.x + colNameW + colRoleW, y, colCountW, Text.LineHeight), headerCount, SpecTextMutedBlue, headerFont, TextAnchor.UpperLeft);
			y += Text.LineHeight;
			Color divCol = new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.5f);
			DrawBoxSolid(new Rect(area.x, y, area.width, 1f), divCol);
			y += 6f;
			Text.Font = rowFont;

			if (rows != null)
			{
				for (int i = 0; i < rows.Count; i++)
				{
					ColonialOfficeCompositionRow row = rows[i];
					Color roleCol = row.RolePending ? SpecDisabledBg : SpecTextTitle;
					DrawColoredLabel(new Rect(area.x, y, colNameW, Text.LineHeight), row.Name, SpecTextTitle, rowFont, TextAnchor.UpperLeft);
					DrawColoredLabel(new Rect(area.x + colNameW, y, colRoleW, Text.LineHeight), row.Role, roleCol, rowFont, TextAnchor.UpperLeft);
					DrawColoredLabel(new Rect(area.x + colNameW + colRoleW, y, colCountW, Text.LineHeight), row.CountRange, SpecTextTitle, rowFont, TextAnchor.UpperLeft);
					y += Text.LineHeight + 4f;
				}
			}

			Text.Font = pf;
			y += 4f;
			return y;
		}

		internal static float MeasureKeyValueTableHeight(int rowCount)
		{
			if (rowCount <= 0)
			{
				rowCount = 1;
			}

			return rowCount * (Text.LineHeight + 4f) + 4f;
		}

		internal static float DrawKeyValueTable(Rect area, ref float y, IList<ColonialOfficeFireSupportEffectRow> rows)
		{
			if (rows == null || rows.Count == 0)
			{
				return y;
			}

			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			float halfW = area.width * 0.5f;
			float midX = area.x + halfW;
			Color midDivCol = new Color(SpecDivider.r, SpecDivider.g, SpecDivider.b, 0.2f);
			float tableTop = y;
			for (int i = 0; i < rows.Count; i++)
			{
				ColonialOfficeFireSupportEffectRow row = rows[i];
				DrawColoredLabel(new Rect(area.x, y, halfW - 4f, Text.LineHeight), row.Label, SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperRight);
				DrawColoredLabel(new Rect(midX + 4f, y, halfW - 4f, Text.LineHeight), row.Value, SpecTextTitle, GameFont.Tiny, TextAnchor.UpperLeft);
				y += Text.LineHeight + 4f;
			}

			if (y > tableTop)
			{
				DrawBoxSolid(new Rect(midX, tableTop, 1f, y - tableTop), midDivCol);
			}

			Text.Font = pf;
			y += 4f;
			return y;
		}

		/// <summary>频道切换 ease-out：t*(2-t)，用于内容区 alpha/Y。</summary>
		internal static void GetChannelContentAnim(float animStartRealtime, float duration, out float alpha, out float yOffset)
		{
			float t = duration <= 1E-4f ? 1f : Mathf.Clamp01((Time.realtimeSinceStartup - animStartRealtime) / duration);
			t = t * (2f - t);
			alpha = Mathf.Lerp(0.3f, 1f, t);
			yOffset = Mathf.Lerp(6f, 0f, t);
		}

		internal static bool DrawSmallStepButton(Rect r, string glyph, bool enabled)
		{
			using var guiColor = PreserveGuiColor();
			Color bg = enabled ? SpecDivider : SpecDisabledBg;
			if (enabled && Mouse.IsOver(r))
			{
				bg = SpecAccentMilitary;
			}

			DrawBoxSolid(r, bg);
			SetGuiColor(SpecDivider);
			Widgets.DrawBox(r, 1, null);
			SetGuiColor(enabled ? SpecTextTitle : SpecTextMutedBlue);
			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = GameFont.Tiny;
			Widgets.Label(r, glyph);
			Text.Anchor = TextAnchor.UpperLeft;
			SetGuiColor(Color.white);
			return enabled && Widgets.ButtonInvisible(r, true);
		}

		internal static float DangerFlashAlpha()
		{
			return Mathf.PingPong(Time.realtimeSinceStartup, 1f);
		}

		/// <summary>水平虚线：段长 + 间隙；GUI.color 由调用方设置 alpha。</summary>
		internal static void DrawDashedLineHorizontal(float x0, float y, float width, float segmentLen, float gapLen)
		{
			float x = x0;
			float end = x0 + width;
			while (x < end - 0.01f)
			{
				float segEnd = Mathf.Min(x + segmentLen, end);
				Widgets.DrawLineHorizontal(x, y, segEnd - x);
				x = segEnd + gapLen;
			}
		}

		/// <summary>垂直虚线。</summary>
		internal static void DrawDashedLineVertical(float x, float y0, float height, float segmentLen, float gapLen)
		{
			float y = y0;
			float end = y0 + height;
			while (y < end - 0.01f)
			{
				float segEnd = Mathf.Min(y + segmentLen, end);
				Widgets.DrawLineVertical(x, y, segEnd - y);
				y = segEnd + gapLen;
			}
		}

		/// <summary>委托发布按钮：常态军绿，悬停向 <see cref="SpecStatusGreen"/> 插值（约 0.12s ease-out 风格）。</summary>
		internal static bool DrawCommissionPublishButton(Rect r, string label, string animKey)
		{
			float hoverT = GetEaseTowardTarget(animKey ?? "commissionPublish", Mouse.IsOver(r), 0.12f);
			Color bg = Color.Lerp(SpecMilitaryButton, SpecStatusGreen, hoverT);
			DrawBoxSolid(r, bg);
			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = GameFont.Small;
			DrawColoredLabel(r, label, SpecWarmWhite, GameFont.Small, TextAnchor.MiddleCenter);
			Text.Anchor = TextAnchor.UpperLeft;
			return Widgets.ButtonInvisible(r, false);
		}

		internal static float GetEaseTowardTarget(string key, bool targetOn, float approachSeconds)
		{
			if (key == null)
			{
				return 0f;
			}

			if (!AnimStates.TryGetValue(key, out float v))
			{
				v = 0f;
			}

			v = GetEaseTowardTarget(v, targetOn, approachSeconds);
			AnimStates[key] = v;
			return v;
		}

		// Allows page-owned animation state without retaining dynamic keys globally.
		internal static float GetEaseTowardTarget(float current, bool targetOn, float approachSeconds)
		{
			float target = targetOn ? 1f : 0f;
			float rate = approachSeconds <= 1E-4f ? 1f : (1f / approachSeconds);
			return Mathf.Lerp(current, target, Mathf.Clamp01(Time.unscaledDeltaTime * rate));
		}

		private static float GetAnimAlpha(string key, bool hover)
		{
			if (key == null)
			{
				return 0f;
			}

			if (!AnimStates.TryGetValue(key, out float v))
			{
				v = 0f;
			}

			v = Mathf.Lerp(v, hover ? 1f : 0f, Time.unscaledDeltaTime * 5f);
			AnimStates[key] = v;
			return v;
		}
	}
}
