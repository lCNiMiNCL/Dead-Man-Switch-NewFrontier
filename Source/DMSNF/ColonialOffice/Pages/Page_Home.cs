using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	[StaticConstructorOnStartup]
	internal sealed class Page_Home : IColonialOfficePage
	{
		static Page_Home()
		{
			fleetEmblemCache = ColonialOfficeUIUtility.TryLoadColonialOfficeHeaderIcon();
			linPortraitCache = ColonialOfficeUIUtility.TryLoadLinPortrait();
			aboutBlueprintCache = ColonialOfficeUIUtility.TryLoadAboutBlueprint();
		}

		private const float FaqPanelMaxW = 1000f;
		private const float FaqPanelMaxH = 560f;
		private const float FaqLeftStripW = 4f;
		private const float FaqTitleZoneH = 48f;
		private const float FaqAnswerIndent = 16f;
		private const float FaqPanelFiberAlpha = 0.06f;

		private const float ShowcaseHeight = 140f;
		private const float ShowcaseCrosshairInset = 16f;
		private const float ShowcaseCrosshairArm = 8f;
		private const float ShowcaseCrosshairAlpha = 0.10f;
		private const float ShowcaseGridAlpha = 0.06f;
		private const float ShowcaseGridStep = 32f;
		private const float ShowcaseTextLineGap = 4f;

		private const float AboutFooterH = 24f;
		private const float AboutPadTop = 12f;
		private const float AboutPageTurnIconSize = 32f;
		private const float AboutPageTurnInset = 4f;
		/// <summary>正文区左右留白：翻页图标区 + 与正文间距 8px。</summary>
		private const float AboutBodySideGap = 8f;
		private static float AboutBodySideGutter => AboutPageTurnInset + AboutPageTurnIconSize + AboutBodySideGap;
		/// <summary>主内容区正文下方额外留白（叠加在测算高度上）。</summary>
		private const float AboutArchiveMainPadBottom = 56f;
		private const float AboutTitleToDecoLineGap = 4f;
		private const float AboutDecoLineH = 1f;
		private const float AboutDecoLineToBodyGap = 8f;
		private const float AboutTitleDecoLineAlpha = 0.18f;
		private const float AboutBodyLineGap = 4f;
		private const float AboutBodyParagraphGap = 12f;
		private const float AboutArchiveMinFullH = 200f;
		private const float AboutArchiveCrosshairInset = 16f;
		private const float AboutArchiveCrosshairArm = 8f;
		private const float AboutArchiveCrosshairAlpha = 0.08f;
		private const float AboutPageFadeDuration = 0.15f;

		private const float CardGap = 16f;
		private const float ConsultTitleH = 28f;
		private const float CardFixedH = 80f;
		private const float CardIconSize = 32f;
		private const float CardIconTop = 14f;
		private const float CardIconTitleGap = 6f;
		/// <summary>LineWidth: 1.5 default; bump to 2f if diagonal aliasing fails in-game.</summary>
		private const float ConsultCardIconLineWidth = 2f;
		private const float DutyBottomStatusH = 22f;
		private const float DutyOptionsH = 40f;
		private const float DutyPortraitCaptionBarH = 24f;
		private const float LandingFooterExtraH = 28f;
		/// <summary>与 <see cref="Widgets.BeginScrollView"/> 内容宽 <c>inner.width - reserve</c> 一致，避免无滚动/有滚动切换时横向跳动。</summary>
		private const float LandingScrollBarReserve = 20f;

		private Vector2 homeScroll;
		private Vector2 faqScroll;
		private Vector2 dutyChatScroll;
		private int faqHeightsCacheKey = int.MinValue;
		private readonly List<float> faqQuestionHeights = new List<float>();
		private readonly List<float> faqAnswerHeights = new List<float>();
		private int dutyChatMeasureKey = int.MinValue;
		private float dutyChatMeasureBubbleW;
		private readonly List<float> dutyChatBubbleHeights = new List<float>();
		private bool aboutExpandedTarget;
		private float aboutExpandVisual;
		private int aboutPageIndex;
		private float aboutPageFadeVisual = 1f;
		private float aboutPageFadeFromRealtime;
		// At most two layouts per window; replace stale entries and release them on reset.
		private readonly AboutPageLayout[] aboutPageLayouts = new AboutPageLayout[2];
		private static Texture2D fleetEmblemCache;
		private static Texture2D linPortraitCache;
		private static Texture2D aboutBlueprintCache;
		private static readonly Texture2D[] consultCardIconCache = new Texture2D[3];

		private readonly struct AboutFontKey : IEquatable<AboutFontKey>
		{
			private readonly (GUIStyle Style, Font Font, int Size, FontStyle FontStyle, bool WordWrap,
				int PaddingHorizontal, int PaddingVertical, ImagePosition ImagePosition) metrics;

			internal AboutFontKey(GUIStyle style)
			{
				metrics = (style, style.font, style.fontSize, style.fontStyle, style.wordWrap,
					style.padding.horizontal, style.padding.vertical, style.imagePosition);
			}

			public bool Equals(AboutFontKey other) => metrics.Equals(other.metrics);
		}

		private readonly struct AboutBodyLine
		{
			internal readonly string Text;
			internal readonly float Y;
			internal readonly float Height;

			internal AboutBodyLine(string text, float y, float height)
			{
				Text = text;
				Y = y;
				Height = height;
			}
		}

		private sealed class AboutPageLayout
		{
			internal string Title = string.Empty;
			internal string Body = string.Empty;
			internal float Width;
			internal object? Language;
			internal float UIScale;
			internal AboutFontKey TitleFont;
			internal AboutFontKey BodyFont;
			internal float TitleHeight;
			internal float TitleLineWidth;
			internal float BodyHeight;
			internal float MainHeight;
			internal readonly List<AboutBodyLine> Lines = new List<AboutBodyLine>();
		}

		private readonly struct FaqQaKeyPair
		{
			internal readonly string Q;
			internal readonly string A;

			internal FaqQaKeyPair(string q, string a)
			{
				Q = q;
				A = a;
			}
		}

		private static readonly FaqQaKeyPair[][] FaqPairsByCard =
		{
			new FaqQaKeyPair[]
			{
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ0_Q1", "DMSNF_ColonialOffice_FAQ0_A1"),
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ0_Q2", "DMSNF_ColonialOffice_FAQ0_A2"),
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ0_Q3", "DMSNF_ColonialOffice_FAQ0_A3")
			},
			new FaqQaKeyPair[]
			{
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ1_Q1", "DMSNF_ColonialOffice_FAQ1_A1"),
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ1_Q2", "DMSNF_ColonialOffice_FAQ1_A2"),
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ1_Q3", "DMSNF_ColonialOffice_FAQ1_A3")
			},
			new FaqQaKeyPair[]
			{
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ2_Q1", "DMSNF_ColonialOffice_FAQ2_A1"),
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ2_Q2", "DMSNF_ColonialOffice_FAQ2_A2"),
				new FaqQaKeyPair("DMSNF_ColonialOffice_FAQ2_Q3", "DMSNF_ColonialOffice_FAQ2_A3")
			}
		};

		public string Title => "DMSNF_ColonialOffice_Nav_Home".Translate();

		public void Draw(Rect inRect, Dialog_DMSColonialOffice host)
		{
			UpdateAboutLerp();
			float p = host.homeSlideProgress;
			bool onDuty = host.homeSubViewTarget == ColonialOfficeHomeSubView.DutyOfficer;
			bool transitioning = p > 0.001f && p < 0.999f;
			if (!transitioning && !onDuty && p < 0.5f)
			{
				DrawPortal(inRect, host);
				return;
			}

			if (!transitioning && onDuty && p > 0.5f)
			{
				DrawDutyFull(inRect, host);
				return;
			}

			GUI.BeginGroup(inRect);
			float w = inRect.width;
			float h = inRect.height;
			GUI.BeginGroup(new Rect(-p * w, 0f, w, h));
			bool prevLandGui = GUI.enabled;
			if (p > 0.001f && p < 0.999f)
			{
				GUI.enabled = false;
			}

			DrawPortal(new Rect(0f, 0f, w, h), host);
			if (p > 0.001f && p < 0.999f)
			{
				GUI.enabled = prevLandGui;
			}

			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, p * 0.15f));
			GUI.EndGroup();
			GUI.BeginGroup(new Rect((1f - p) * w, 0f, w, h));
			DrawDutyFull(new Rect(0f, 0f, w, h), host);
			GUI.EndGroup();
			GUI.EndGroup();
		}

		private void UpdateAboutLerp()
		{
			float target = aboutExpandedTarget ? 1f : 0f;
			aboutExpandVisual = Mathf.MoveTowards(aboutExpandVisual, target, Time.unscaledDeltaTime / 0.2f);
			UpdateAboutPageFade();
		}

		private void UpdateAboutPageFade()
		{
			if (aboutPageFadeVisual >= 1f - 1e-4f)
			{
				aboutPageFadeVisual = 1f;
				return;
			}

			float t = Mathf.Clamp01((Time.realtimeSinceStartup - aboutPageFadeFromRealtime) / AboutPageFadeDuration);
			aboutPageFadeVisual = t * (2f - t);
		}

		internal void ResetAboutArchive()
		{
			aboutExpandedTarget = false;
			aboutPageIndex = 0;
			aboutPageFadeVisual = 1f;
			Array.Clear(aboutPageLayouts, 0, aboutPageLayouts.Length);
		}

		private void GoAboutPage(int newIndex)
		{
			if (newIndex == aboutPageIndex || newIndex < 0 || newIndex > 1)
			{
				return;
			}

			aboutPageIndex = newIndex;
			aboutPageFadeVisual = 0f;
			aboutPageFadeFromRealtime = Time.realtimeSinceStartup;
		}

		private AboutPageLayout GetAboutPageLayout(int pageIndex, float bodyTextW, AboutFontKey titleFont, AboutFontKey bodyFont)
		{
			string titleKey = pageIndex == 0 ? "DMSNF_ColonialOffice_Home_About_Page1_Title" : "DMSNF_ColonialOffice_Home_About_Page2_Title";
			string bodyKey = pageIndex == 0 ? "DMSNF_ColonialOffice_Home_About_Page1_Body" : "DMSNF_ColonialOffice_Home_About_Page2_Body";
			string title = titleKey.Translate();
			string body = bodyKey.Translate();
			AboutPageLayout layout = aboutPageLayouts[pageIndex];
			if (layout != null && layout.Title == title && layout.Body == body && layout.Width == bodyTextW
				&& ReferenceEquals(layout.Language, LanguageDatabase.activeLanguage) && layout.UIScale == Prefs.UIScale
				&& layout.TitleFont.Equals(titleFont) && layout.BodyFont.Equals(bodyFont))
			{
				return layout;
			}

			layout = new AboutPageLayout
			{
				Title = title,
				Body = body,
				Width = bodyTextW,
				Language = LanguageDatabase.activeLanguage,
				UIScale = Prefs.UIScale,
				TitleFont = titleFont,
				BodyFont = bodyFont
			};
			Text.Font = GameFont.Medium;
			layout.TitleHeight = Text.CalcHeight(title, bodyTextW);
			layout.TitleLineWidth = Mathf.Min(bodyTextW, Text.CalcSize(title).x);
			Text.Font = GameFont.Small;
			BuildAboutBodyLayout(layout);
			layout.MainHeight = AboutPadTop + layout.TitleHeight + AboutTitleToDecoLineGap + AboutDecoLineH
				+ AboutDecoLineToBodyGap + layout.BodyHeight + AboutArchiveMainPadBottom;
			aboutPageLayouts[pageIndex] = layout;
			return layout;
		}

		private static void BuildAboutBodyLayout(AboutPageLayout layout)
		{
			if (layout.Body.NullOrEmpty())
			{
				return;
			}

			string[] paragraphs = layout.Body.Split(new[] { "\n\n" }, StringSplitOptions.None);
			float total = 0f;
			bool firstPara = true;
			for (int p = 0; p < paragraphs.Length; p++)
			{
				string para = paragraphs[p];
				if (para.Length == 0)
				{
					continue;
				}

				if (!firstPara)
				{
					total += AboutBodyParagraphGap;
				}

				if (para.IndexOf('\n') < 0)
				{
					float height = Text.CalcHeight(para, layout.Width);
					layout.Lines.Add(new AboutBodyLine(para, total, height));
					total += height;
				}
				else
				{
					string[] lines = para.Split('\n');
					bool firstLine = true;
					for (int i = 0; i < lines.Length; i++)
					{
						string line = lines[i];
						if (line.Length == 0)
						{
							continue;
						}

						if (!firstLine)
						{
							total += AboutBodyLineGap;
						}

						float height = Text.CalcHeight(line, layout.Width);
						layout.Lines.Add(new AboutBodyLine(line, total, height));
						total += height;
						firstLine = false;
					}
				}

				firstPara = false;
			}

			layout.BodyHeight = total;
		}

		private static void DrawAboutArchiveLayout(float bodyTextX, ref float y, AboutPageLayout layout, Color titleCol, Color bodyCol)
		{
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(bodyTextX, y, layout.Width, layout.TitleHeight), layout.Title, titleCol, GameFont.Medium, TextAnchor.UpperLeft);
			y += layout.TitleHeight + AboutTitleToDecoLineGap;
			Color decoCol = new Color(ColonialOfficeUIUtility.SpecWarmCopper.r, ColonialOfficeUIUtility.SpecWarmCopper.g, ColonialOfficeUIUtility.SpecWarmCopper.b, AboutTitleDecoLineAlpha * titleCol.a);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(bodyTextX, y, layout.TitleLineWidth, AboutDecoLineH), decoCol);
			y += AboutDecoLineH + AboutDecoLineToBodyGap;
			for (int i = 0; i < layout.Lines.Count; i++)
			{
				AboutBodyLine line = layout.Lines[i];
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(bodyTextX, y + line.Y, layout.Width, line.Height), line.Text, bodyCol, GameFont.Small, TextAnchor.UpperLeft);
			}

			y += layout.BodyHeight;
		}

		private static void GetAboutBodyTextLayout(float contentW, out float bodyTextX, out float bodyTextW)
		{
			float gutter = AboutBodySideGutter;
			bodyTextX = gutter;
			bodyTextW = Mathf.Max(1f, contentW - gutter * 2f);
		}

		/// <summary>两页 max 测算高度 + 页脚；至少 <see cref="AboutArchiveMinFullH"/>。不封顶，溢出由门面外层 <see cref="homeScroll"/> 滚动。</summary>
		private float ResolveAboutFullHeight(float bodyTextW)
		{
			GameFont pf = Text.Font;
			try
			{
				Text.Font = GameFont.Medium;
				AboutFontKey titleFont = new AboutFontKey(Text.CurFontStyle);
				Text.Font = GameFont.Small;
				AboutFontKey bodyFont = new AboutFontKey(Text.CurFontStyle);
				float aboutMainH = Mathf.Max(GetAboutPageLayout(0, bodyTextW, titleFont, bodyFont).MainHeight,
					GetAboutPageLayout(1, bodyTextW, titleFont, bodyFont).MainHeight);
				return Mathf.Max(AboutFooterH + aboutMainH, AboutArchiveMinFullH);
			}
			finally
			{
				Text.Font = pf;
			}
		}

		private void DrawLandingScrollable(Rect inRect, Dialog_DMSColonialOffice host)
		{
			Rect inner = inRect.ContractedBy(12f);
			float contentW = Mathf.Max(1f, inner.width - LandingScrollBarReserve);
			GetAboutBodyTextLayout(contentW, out float bodyTextX, out float bodyTextW);
			float aboutFullH = aboutExpandVisual > 0f ? ResolveAboutFullHeight(bodyTextW) : 0f;
			float drawAboutFullH = aboutExpandVisual * aboutFullH;

			float showcaseH = ShowcaseHeight;
			float consultTitleH = ConsultTitleH + 8f;
			float cardH = CardFixedH;
			float buttonH = 44f;
			float contentH = showcaseH + drawAboutFullH + consultTitleH + cardH + 16f + buttonH + 8f + LandingFooterExtraH;

			if (contentH <= inner.height + 0.5f)
			{
				float y = inner.y;
				DrawShowcase(new Rect(inner.x, y, contentW, showcaseH), host);
				y += showcaseH;
				if (aboutExpandVisual > 0.01f && aboutFullH > 1f)
				{
					DrawAboutArchive(new Rect(inner.x, y, contentW, drawAboutFullH), aboutExpandVisual, bodyTextX);
					y += drawAboutFullH;
				}

				y += 8f;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, contentW, ConsultTitleH), "DMSNF_ColonialOffice_Home_ConsultTitle".Translate(), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
				y += consultTitleH;
				DrawConsultCards(new Rect(inner.x, y, contentW, cardH), host);
				y += cardH + 16f;
				Rect btn = new Rect(inner.x + (contentW - 360f) * 0.5f, y, 360f, buttonH);
				if (ColonialOfficeUIUtility.DrawMilitaryServiceButton(btn, "DMSNF_ColonialOffice_Home_BtnDutyOfficer".Translate(), true))
				{
					host.BeginDutyOfficerView();
				}

				y += buttonH + 6f;
				DrawLandingFooterRow(new Rect(inner.x, y, contentW, LandingFooterExtraH - 2f), host);
			}
			else
			{
				Widgets.BeginScrollView(inner, ref homeScroll, new Rect(0f, 0f, contentW, contentH + 8f));
				float y = 0f;
				DrawShowcase(new Rect(0f, y, contentW, showcaseH), host);
				y += showcaseH;
				if (aboutExpandVisual > 0.01f && aboutFullH > 1f)
				{
					DrawAboutArchive(new Rect(0f, y, contentW, drawAboutFullH), aboutExpandVisual, bodyTextX);
					y += drawAboutFullH;
				}

				y += 8f;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(0f, y, contentW, ConsultTitleH), "DMSNF_ColonialOffice_Home_ConsultTitle".Translate(), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
				y += consultTitleH;
				DrawConsultCards(new Rect(0f, y, contentW, cardH), host);
				y += cardH + 16f;
				Rect btn = new Rect((contentW - 360f) * 0.5f, y, 360f, buttonH);
				if (ColonialOfficeUIUtility.DrawMilitaryServiceButton(btn, "DMSNF_ColonialOffice_Home_BtnDutyOfficer".Translate(), true))
				{
					host.BeginDutyOfficerView();
				}

				y += buttonH + 6f;
				DrawLandingFooterRow(new Rect(0f, y, contentW, LandingFooterExtraH - 2f), host);

				Widgets.EndScrollView();
			}
		}

		// ══ 门户门面（Plan_N_Final）══
		/// <summary>主视觉落位 1016×543（Home_MainImage_Brief_v4 §1 的落位 rect，1:1.871）。</summary>
		private const float PortalHeroW = 1016f;
		private const float PortalHeroH = 543f;
		/// <summary>右栏三入口顶端偏移（Plan 实测 148 / 348 / 548，面板相对 28 / 228 / 428）。</summary>
		private static readonly float[] PortalRailTops = { 28f, 228f, 428f };
		private const float PortalRailItemH = 36f;
		/// <summary>右栏刻度距面板右缘 36（1212），文字右缘距面板右缘 42（1206）。</summary>
		private const float PortalRailInset = 36f;
		private const float PortalRailTextInset = 42f;
		private const float PortalTextInset = 16f;
		private const float AboutOverlayW = 544f;
		private const float AboutOverlayH = 470f;
		private static Texture2D? homeVisualCache;

		private static void EnsureHomeVisual()
		{
			if (homeVisualCache == null)
			{
				homeVisualCache = ColonialOfficeUIUtility.TryLoadHomeMainVisual();
			}
		}

		/// <summary>
		/// 门面 = 主视觉（全站唯一图像，I-24②）+ 主视觉内左侧压字 + 右栏三入口。
		/// 主视觉不做四边羽化，用 1px <see cref="ColonialOfficeUIUtility.SpecDivider"/> 收口（正对 ΔL* 12–16 的意象职责）。
		/// </summary>
		private void DrawPortal(Rect inRect, Dialog_DMSColonialOffice host)
		{
			Rect hero = new Rect(inRect.x, inRect.y, PortalHeroW, PortalHeroH);
			EnsureHomeVisual();
			if (homeVisualCache != null)
			{
				GUI.DrawTexture(hero, homeVisualCache, ScaleMode.StretchToFill);
			}
			else
			{
				// 贴图缺失时的降级：保持面板底，不画占位字（I-23）。
				ColonialOfficeUIUtility.DrawBoxSolid(hero, ColonialOfficeUIUtility.SpecBarBg);
			}

			using (var guiColor = ColonialOfficeUIUtility.PreserveGuiColor())
			{
				// 收口只画左/下两边：上边由页眉下缘分割线承担，右边由外壳的通高竖线（x=1048）承担，
				// 三处各画一次，避免相邻 1px 叠成 2px。
				ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecMarker);
				Widgets.DrawLineVertical(hero.x, hero.y, hero.height - 1f);
				Widgets.DrawLineHorizontal(hero.x, hero.yMax - 1f, hero.width);
				ColonialOfficeUIUtility.SetGuiColor(Color.white);
			}

			ColonialOfficeUIUtility.DrawColoredLabel(
				new Rect(hero.x + PortalTextInset, hero.y + 62f, hero.width - 2f * PortalTextInset, 40f),
				"DMSNF_ColonialOffice_Home_ShowcaseTitle".Translate(),
				ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(
				new Rect(hero.x + PortalTextInset, hero.y + 100f, hero.width - 2f * PortalTextInset, 24f),
				"DMSNF_ColonialOffice_Home_ShowcaseWelcome".Translate(),
				ColonialOfficeUIUtility.SpecTextBody, GameFont.Small, TextAnchor.UpperLeft);

			DrawPortalRail(inRect, host);
			if (aboutExpandVisual > 0.001f)
			{
				DrawAboutOverlay(inRect, host);
			}
		}

		/// <summary>右栏三入口：26px 右对齐于 x=1230，4px×36 刻度在 x=1236（Plan 实测）。</summary>
		private void DrawPortalRail(Rect inRect, Dialog_DMSColonialOffice host)
		{
			for (int i = 0; i < PortalRailTops.Length; i++)
			{
				string key = i switch
				{
					0 => "DMSNF_ColonialOffice_Home_ConsultTitle",
					1 => "DMSNF_ColonialOffice_Home_RailDuty",
					_ => "DMSNF_ColonialOffice_Home_RailLearnMore"
				};
				float top = inRect.y + PortalRailTops[i];
				bool blocked = host.FaqOverlayBlocksHomeChrome || aboutExpandVisual > 0.5f;
				bool hover = !blocked && Mouse.IsOver(new Rect(inRect.x + PortalHeroW, top, inRect.width - PortalHeroW, PortalRailItemH));
				float hoverT = ColonialOfficeUIUtility.GetEaseTowardTarget("homeRail_" + i, hover, 0.12f);
				ColonialOfficeUIUtility.DrawBoxSolid(
					new Rect(inRect.xMax - PortalRailInset, top, 4f, PortalRailItemH),
					Color.Lerp(ColonialOfficeUIUtility.SpecMarker, ColonialOfficeUIUtility.SpecWarmCopper, hoverT));
				ColonialOfficeUIUtility.DrawColoredLabel(
					new Rect(inRect.x + PortalHeroW, top, inRect.width - PortalHeroW - PortalRailTextInset, 44f),
					key.Translate(),
					Color.Lerp(ColonialOfficeUIUtility.SpecTextBody, ColonialOfficeUIUtility.SpecTextTitle, hoverT),
					GameFont.Medium, TextAnchor.MiddleRight);
				if (blocked || !Widgets.ButtonInvisible(new Rect(inRect.x + PortalHeroW, top, inRect.width - PortalHeroW, PortalRailItemH), false))
				{
					continue;
				}

				switch (i)
				{
					case 0:
						host.OpenFaqFromCard(0);
						break;
					case 1:
						host.BeginDutyOfficerView();
						break;
					default:
						aboutExpandedTarget = !aboutExpandedTarget;
						if (!aboutExpandedTarget)
						{
							aboutPageIndex = 0;
						}

						break;
				}
			}
		}

		/// <summary>「了解更多」= 关于我们两页档案，覆盖层形态（主页不再内联展开）。</summary>
		private void DrawAboutOverlay(Rect area, Dialog_DMSColonialOffice host)
		{
			float alpha = Mathf.Clamp01(aboutExpandVisual);
			Color mask = ColonialOfficeUIUtility.ColWindowBg;
			mask.a = 0.82f * alpha;
			ColonialOfficeUIUtility.DrawBoxSolid(area, mask);
			Rect panel = new Rect(
				area.x + (area.width - AboutOverlayW) * 0.5f,
				area.y + (area.height - AboutOverlayH) * 0.5f,
				AboutOverlayW, AboutOverlayH);
			if (!Mouse.IsOver(panel) && Widgets.ButtonInvisible(area, false))
			{
				aboutExpandedTarget = false;
			}

			ColonialOfficeUIUtility.DrawBoxSolid(panel, ColonialOfficeUIUtility.SpecPanelBg);
			using (var guiColor = ColonialOfficeUIUtility.PreserveGuiColor())
			{
				ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
				Widgets.DrawBox(panel, 1, null);
				ColonialOfficeUIUtility.SetGuiColor(Color.white);
			}

			GameFont pf = Text.Font;
			float ty = 40f;
			try
			{
				Text.Font = GameFont.Medium;
				AboutFontKey titleFont = new AboutFontKey(Text.CurFontStyle);
				Text.Font = GameFont.Small;
				AboutFontKey bodyFont = new AboutFontKey(Text.CurFontStyle);
				const float bodyTextX = 48f;
				const float bodyTextW = 448f;
				AboutPageLayout layout = GetAboutPageLayout(aboutPageIndex, bodyTextW, titleFont, bodyFont);
				GUI.BeginGroup(panel);
				try
				{
					DrawAboutArchiveLayout(bodyTextX, ref ty, layout, ColonialOfficeUIUtility.SpecTextTitle, ColonialOfficeUIUtility.SpecTextBody);
					float turnCy = AboutOverlayH * 0.5f - 16f;
					if (ColonialOfficeUIUtility.DrawAboutPageTurnButton(new Rect(8f, turnCy, 32f, 32f), false, aboutPageIndex > 0, "homeAboutPrev"))
					{
						GoAboutPage(aboutPageIndex - 1);
					}

					if (ColonialOfficeUIUtility.DrawAboutPageTurnButton(new Rect(AboutOverlayW - 40f, turnCy, 32f, 32f), true, aboutPageIndex < 1, "homeAboutNext"))
					{
						GoAboutPage(aboutPageIndex + 1);
					}
				}
				finally
				{
					GUI.EndGroup();
				}

				Rect closeHit = new Rect(panel.xMax - 72f, panel.y + 10f, 56f, 24f);
				if (ColonialOfficeUIUtility.DrawTextLink(closeHit, "DMSNF_ColonialOffice_UrlBar_Close".Translate(), ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Small))
				{
					aboutExpandedTarget = false;
				}

				ColonialOfficeUIUtility.DrawColoredLabel(
					new Rect(panel.x, panel.yMax - 32f, panel.width, 24f),
					(aboutPageIndex + 1) + " / 2",
					ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleCenter);
			}
			finally
			{
				Text.Font = pf;
			}
		}

		private void DrawShowcase(Rect rect, Dialog_DMSColonialOffice host)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			ColonialOfficeUIUtility.DrawBoxSolid(rect, ColonialOfficeUIUtility.SpecPanelBg);
			Color gridCol = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, ShowcaseGridAlpha);
			ColonialOfficeUIUtility.DrawLightGrid(rect, gridCol, ShowcaseGridStep);
			float cx = rect.xMax - ShowcaseCrosshairInset;
			float cy = rect.yMax - ShowcaseCrosshairInset;
			Color crossCol = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, ShowcaseCrosshairAlpha);
			ColonialOfficeUIUtility.SetGuiColor(crossCol);
			Widgets.DrawLineHorizontal(cx - ShowcaseCrosshairArm, cy, ShowcaseCrosshairArm);
			Widgets.DrawLineVertical(cx, cy - ShowcaseCrosshairArm, ShowcaseCrosshairArm);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(rect, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			EnsureFleetEmblem();
			float textX = rect.x + 12f;
			if (fleetEmblemCache != null)
			{
				Rect em = new Rect(textX, rect.y + (rect.height - 64f) * 0.5f, 64f, 64f);
				GUI.DrawTexture(em, fleetEmblemCache, ScaleMode.ScaleToFit);
				textX = em.xMax + 10f;
			}

			string title = "DMSNF_ColonialOffice_Home_ShowcaseTitle".Translate();
			string welcome = "DMSNF_ColonialOffice_Home_ShowcaseWelcome".Translate();
			GameFont pf = Text.Font;
			float textW = rect.xMax - textX - 150f;
			Text.Font = GameFont.Medium;
			float h1 = Text.LineHeight;
			Text.Font = GameFont.Small;
			float h2 = Text.CalcHeight(welcome, textW);
			float blockH = h1 + ShowcaseTextLineGap + h2;
			float blockY = rect.y + (rect.height - blockH) * 0.5f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(textX, blockY, textW, h1), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(textX, blockY + h1 + ShowcaseTextLineGap, textW, h2), welcome, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.UpperLeft);
			Text.Font = pf;
			Rect linkR = new Rect(rect.xMax - 132f, rect.y + (rect.height - 28f) * 0.5f, 120f, 28f);
			if (ColonialOfficeUIUtility.DrawTextLink(linkR, "DMSNF_ColonialOffice_Home_LearnMore".Translate(), ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover))
			{
				aboutExpandedTarget = !aboutExpandedTarget;
				if (!aboutExpandedTarget)
				{
					aboutPageIndex = 0;
				}
			}
		}

		private void DrawAboutArchive(Rect rect, float alphaVis, float bodyTextX)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			if (rect.height < 2f)
			{
				return;
			}

			GUI.BeginGroup(rect);
			float w = rect.width;
			float h = rect.height;
			float alpha = Mathf.Clamp01(alphaVis);
			Rect footer = new Rect(0f, h - AboutFooterH, w, AboutFooterH);
			Rect mainRect = new Rect(0f, 0f, w, h - AboutFooterH);
			ColonialOfficeUIUtility.DrawBoxSolid(mainRect, ColonialOfficeUIUtility.SpecBarBg);
			if (aboutBlueprintCache != null)
			{
				ColonialOfficeUIUtility.SetGuiColor(new Color(1f, 1f, 1f, 0.04f * alpha));
				GUI.DrawTexture(mainRect, aboutBlueprintCache, ScaleMode.StretchToFill);
				ColonialOfficeUIUtility.SetGuiColor(Color.white);
			}

			ColonialOfficeUIUtility.DrawLightGrid(mainRect, new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.05f * alpha), 32f);
			DrawAboutArchiveCornerCrosshairs(mainRect, alpha);
			DrawAboutArchiveStains(mainRect);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(0f, 0f, 2f, mainRect.height), ColonialOfficeUIUtility.SpecStatusGreen);
			float turnCy = mainRect.y + mainRect.height * 0.5f;
			Rect prevIcon = new Rect(mainRect.xMin + AboutPageTurnInset, turnCy - AboutPageTurnIconSize * 0.5f, AboutPageTurnIconSize, AboutPageTurnIconSize);
			Rect nextIcon = new Rect(mainRect.xMax - AboutPageTurnInset - AboutPageTurnIconSize, turnCy - AboutPageTurnIconSize * 0.5f, AboutPageTurnIconSize, AboutPageTurnIconSize);
			if (ColonialOfficeUIUtility.DrawAboutPageTurnButton(prevIcon, false, aboutPageIndex > 0, "homeAboutPrev"))
			{
				GoAboutPage(aboutPageIndex - 1);
			}

			if (ColonialOfficeUIUtility.DrawAboutPageTurnButton(nextIcon, true, aboutPageIndex < 1, "homeAboutNext"))
			{
				GoAboutPage(aboutPageIndex + 1);
			}
			float textAlpha = alpha * aboutPageFadeVisual;
			Color titleCol = new Color(ColonialOfficeUIUtility.SpecTextTitle.r, ColonialOfficeUIUtility.SpecTextTitle.g, ColonialOfficeUIUtility.SpecTextTitle.b, textAlpha);
			Color bodyCol = new Color(ColonialOfficeUIUtility.SpecTextTitle.r, ColonialOfficeUIUtility.SpecTextTitle.g, ColonialOfficeUIUtility.SpecTextTitle.b, textAlpha);
			float ty = AboutPadTop;
			DrawAboutArchiveLayout(bodyTextX, ref ty, aboutPageLayouts[aboutPageIndex], titleCol, bodyCol);

			ColonialOfficeUIUtility.DrawBoxSolid(footer, ColonialOfficeUIUtility.SpecBarBg);
			ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.30f * alpha));
			Widgets.DrawLineHorizontal(footer.x, footer.y, footer.width);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			string pageLabel = (aboutPageIndex + 1) + " / 2";
			Color footerCol = new Color(ColonialOfficeUIUtility.SpecTextMutedBlue.r, ColonialOfficeUIUtility.SpecTextMutedBlue.g, ColonialOfficeUIUtility.SpecTextMutedBlue.b, alpha);
			ColonialOfficeUIUtility.DrawColoredLabel(footer, pageLabel, footerCol, GameFont.Tiny, TextAnchor.MiddleCenter);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			GUI.EndGroup();
		}

		private static void DrawAboutArchiveCornerCrosshairs(Rect mainRect, float alphaVis)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			Color c = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, AboutArchiveCrosshairAlpha * alphaVis);
			ColonialOfficeUIUtility.SetGuiColor(c);
			float x0 = mainRect.x + AboutArchiveCrosshairInset;
			float y0 = mainRect.y + AboutArchiveCrosshairInset;
			float x1 = mainRect.xMax - AboutArchiveCrosshairInset;
			float y1 = mainRect.yMax - AboutArchiveCrosshairInset;
			Widgets.DrawLineHorizontal(x0, y0, AboutArchiveCrosshairArm);
			Widgets.DrawLineVertical(x0, y0, AboutArchiveCrosshairArm);
			Widgets.DrawLineHorizontal(x1 - AboutArchiveCrosshairArm, y0, AboutArchiveCrosshairArm);
			Widgets.DrawLineVertical(x1, y0, AboutArchiveCrosshairArm);
			Widgets.DrawLineHorizontal(x0, y1, AboutArchiveCrosshairArm);
			Widgets.DrawLineVertical(x0, y1 - AboutArchiveCrosshairArm, AboutArchiveCrosshairArm);
			Widgets.DrawLineHorizontal(x1 - AboutArchiveCrosshairArm, y1, AboutArchiveCrosshairArm);
			Widgets.DrawLineVertical(x1, y1 - AboutArchiveCrosshairArm, AboutArchiveCrosshairArm);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
		}

		// 固定比例坐标；验收可微调位置。
		private static void DrawAboutArchiveStains(Rect mainRect)
		{
			Color stain = new Color(ColonialOfficeUIUtility.ColWindowBg.r, ColonialOfficeUIUtility.ColWindowBg.g, ColonialOfficeUIUtility.ColWindowBg.b, 0.03f);
			float mainW = mainRect.width;
			float mainH = mainRect.height;
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(mainRect.x + mainW * 0.15f, mainRect.y + mainH * 0.20f, 120f, 18f), stain);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(mainRect.x + mainW * 0.55f, mainRect.y + mainH * 0.65f, 80f, 14f), stain);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(mainRect.x + mainW * 0.72f, mainRect.y + mainH * 0.38f, 64f, 12f), stain);
		}

		private void DrawConsultCards(Rect rect, Dialog_DMSColonialOffice host)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			float totalGap = 2f * CardGap;
			float cardW = (rect.width - totalGap) / 3f;
			bool faqBlocks = host.FaqOverlayBlocksHomeChrome;
			for (int i = 0; i < 3; i++)
			{
				Rect cr = new Rect(rect.x + i * (cardW + CardGap), rect.y, cardW, rect.height);
				bool hover = !faqBlocks && Mouse.IsOver(cr);
				float stripT = ColonialOfficeUIUtility.GetEaseTowardTarget("homeCardStrip_" + i, hover, 0.12f);
				float stripW = Mathf.Lerp(0f, 4f, stripT);
				Color bg = hover ? ColonialOfficeUIUtility.SpecPanelBgHighlight : ColonialOfficeUIUtility.SpecPanelBg;
				ColonialOfficeUIUtility.DrawBoxSolid(cr, bg);
				ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
				Widgets.DrawBox(cr, 1, null);
				if (stripW > 0.01f)
				{
					ColonialOfficeUIUtility.DrawBoxSolid(new Rect(cr.x, cr.y, stripW, cr.height), ColonialOfficeUIUtility.SpecStatusGreen);
				}

				ColonialOfficeUIUtility.SetGuiColor(Color.white);
				Rect iconRect = new Rect(cr.x + (cr.width - CardIconSize) * 0.5f, cr.y + CardIconTop, CardIconSize, CardIconSize);
				DrawConsultCardIcon(i, iconRect, hover);
				string titleKey = "DMSNF_ColonialOffice_Home_Card" + i + "_Title";
				float titleY = iconRect.yMax + CardIconTitleGap;
				Rect titleR = new Rect(cr.x + 4f, titleY, cr.width - 8f, cr.yMax - titleY);
				ColonialOfficeUIUtility.DrawColoredLabel(titleR, titleKey.Translate(), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.MiddleCenter);
				if (!faqBlocks && Widgets.ButtonInvisible(cr, false))
				{
					string anchor = i == 0 ? "qualification" : (i == 1 ? "procurement" : "support");
					host.OpenFaqFromCard(i, anchor);
				}
			}
		}

		private static void DrawConsultCardIcon(int cardIndex, Rect iconRect, bool hover)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			float hoverT = ColonialOfficeUIUtility.GetEaseTowardTarget("homeCardIcon_" + cardIndex, hover, 0.12f);
			Color lineCol = Color.Lerp(ColonialOfficeUIUtility.SpecTextMutedBlue, ColonialOfficeUIUtility.SpecWarmCopper, hoverT);
			EnsureConsultCardIcon(cardIndex);
			Texture2D tex = consultCardIconCache[cardIndex];
			if (tex != null)
			{
				ColonialOfficeUIUtility.SetGuiColor(lineCol);
				GUI.DrawTexture(iconRect, tex, ScaleMode.ScaleToFit);
				ColonialOfficeUIUtility.SetGuiColor(Color.white);
				return;
			}

			float w = ConsultCardIconLineWidth;
			switch (cardIndex)
			{
				case 0:
					DrawConsultIconHexBadge(iconRect, lineCol, w);
					break;
				case 1:
					DrawConsultIconDocuments(iconRect, lineCol, w);
					break;
				default:
					DrawConsultIconSignal(iconRect, lineCol, w);
					break;
			}
		}

		private static void IconLine(Rect iconRect, Vector2 localA, Vector2 localB, Color color, float width)
		{
			Vector2 offset = new Vector2(iconRect.x, iconRect.y);
			ColonialOfficeUIUtility.DrawLine(offset + localA, offset + localB, color, width);
		}

		private static void DrawConsultIconHexBadge(Rect iconRect, Color color, float w)
		{
			const float cx = 16f;
			const float cy = 16f;
			const float r = 11f;
			Vector2[] v = new Vector2[6];
			for (int i = 0; i < 6; i++)
			{
				float rad = (-90f + i * 60f) * Mathf.Deg2Rad;
				v[i] = new Vector2(cx + r * Mathf.Cos(rad), cy + r * Mathf.Sin(rad));
			}

			for (int i = 0; i < 6; i++)
			{
				IconLine(iconRect, v[i], v[(i + 1) % 6], color, w);
			}

			IconLine(iconRect, new Vector2(10f, 16.5f), new Vector2(14f, 20.5f), color, w);
			IconLine(iconRect, new Vector2(14f, 20.5f), new Vector2(22f, 12.5f), color, w);
		}

		private static void DrawConsultIconDocuments(Rect iconRect, Color color, float w)
		{
			DrawIconRectOutline(iconRect, 7f, 7f, 18f, 16f, color, w);
			DrawIconRectOutline(iconRect, 9f, 5f, 18f, 16f, color, w);
			IconLine(iconRect, new Vector2(12f, 14f), new Vector2(20f, 14f), color, w);
		}

		private static void DrawConsultIconSignal(Rect iconRect, Color color, float w)
		{
			IconLine(iconRect, new Vector2(8f, 24f), new Vector2(24f, 24f), color, w);
			IconLine(iconRect, new Vector2(16f, 24f), new Vector2(16f, 8f), color, w);
			IconLine(iconRect, new Vector2(16f, 8f), new Vector2(10f, 16f), color, w);
			IconLine(iconRect, new Vector2(16f, 8f), new Vector2(22f, 16f), color, w);
			IconLine(iconRect, new Vector2(12.5f, 27.5f), new Vector2(16f, 25.5f), color, w);
			IconLine(iconRect, new Vector2(16f, 25.5f), new Vector2(19.5f, 27.5f), color, w);
			IconLine(iconRect, new Vector2(19.5f, 27.5f), new Vector2(16f, 29.5f), color, w);
			IconLine(iconRect, new Vector2(16f, 29.5f), new Vector2(12.5f, 27.5f), color, w);
		}

		private static void DrawIconRectOutline(Rect iconRect, float x, float y, float width, float height, Color color, float lineW)
		{
			IconLine(iconRect, new Vector2(x, y), new Vector2(x + width, y), color, lineW);
			IconLine(iconRect, new Vector2(x + width, y), new Vector2(x + width, y + height), color, lineW);
			IconLine(iconRect, new Vector2(x + width, y + height), new Vector2(x, y + height), color, lineW);
			IconLine(iconRect, new Vector2(x, y + height), new Vector2(x, y), color, lineW);
		}

		private static void EnsureConsultCardIcon(int cardIndex)
		{
			if (cardIndex < 0 || cardIndex >= consultCardIconCache.Length)
			{
				return;
			}

			if (consultCardIconCache[cardIndex] == null)
			{
				consultCardIconCache[cardIndex] = ColonialOfficeUIUtility.TryLoadConsultCardIcon(cardIndex);
			}
		}

		internal void ResetFaqScroll()
		{
			faqScroll = Vector2.zero;
		}

		internal void ApplyFaqScrollAnchorIfAny(string anchor)
		{
			if (anchor.NullOrEmpty())
			{
				return;
			}

			float y = 0f;
			switch (anchor)
			{
				case "qualification":
					y = 120f;
					break;
				case "procurement":
					y = 260f;
					break;
				case "support":
					y = 400f;
					break;
				case "tasks":
					y = 540f;
					break;
				default:
					return;
			}

			faqScroll.y = y;
		}

		private static void DrawLandingFooterRow(Rect row, Dialog_DMSColonialOffice host)
		{
			float rh = row.height;
			if (Prefs.DevMode)
			{
				// 与「切换原版」并排靠在行右侧（值班官按钮居中，勿按整行对半分——否则开发者会贴在 row.x 最左）。
				string devTxt = "DMSNF_ColonialOffice_DeveloperEntry".Translate();
				string vanTxt = "DMSNF_ColonialOffice_Home_SwitchVanillaComms".Translate();
				GameFont prevF = Text.Font;
				Text.Font = GameFont.Tiny;
				float devTw = Text.CalcSize(devTxt).x;
				float vanTw = Text.CalcSize(vanTxt).x;
				Text.Font = prevF;
				const float linkGap = 14f;
				const float padH = 8f;
				float devW = devTw + padH * 2f;
				float vanW = vanTw + padH * 2f;
				float clusterW = devW + linkGap + vanW;
				float clusterLeft = Mathf.Max(row.x, row.xMax - clusterW);
				Rect devR = new Rect(clusterLeft, row.y, devW, rh);
				Rect vanR = new Rect(clusterLeft + devW + linkGap, row.y, vanW, rh);
				if (ColonialOfficeUIUtility.DrawTextLink(devR, devTxt, ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Tiny))
				{
					host.OpenDeveloperToolsDialog();
				}

				if (ColonialOfficeUIUtility.DrawTextLink(vanR, vanTxt, ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Tiny))
				{
					host.OpenVanillaCommsNegotiationAndClose();
				}

				TooltipHandler.TipRegion(vanR, "DMSNF_ColonialOffice_Home_SwitchVanillaCommsTip".Translate());
				return;
			}

			float vw = Mathf.Min(320f, row.width * 0.62f);
			Rect vanillaOnly = new Rect(row.xMax - vw, row.y, vw, rh);
			if (ColonialOfficeUIUtility.DrawTextLink(vanillaOnly, "DMSNF_ColonialOffice_Home_SwitchVanillaComms".Translate(), ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Tiny))
			{
				host.OpenVanillaCommsNegotiationAndClose();
			}

			TooltipHandler.TipRegion(vanillaOnly, "DMSNF_ColonialOffice_Home_SwitchVanillaCommsTip".Translate());
		}

		internal void DrawFaqOverlay(Rect overlayChromeRect, Dialog_DMSColonialOffice host, float visualAlpha, float openLinear01, float openEased01)
		{
			if (visualAlpha < 0.001f)
			{
				return;
			}

			Color colBase = ColonialOfficeUIUtility.ColWindowBg;
			Color maskCol = new Color(colBase.r, colBase.g, colBase.b, 0.75f * visualAlpha);
			ColonialOfficeUIUtility.DrawBoxSolid(overlayChromeRect, maskCol);
			DrawFaqOverlayVignette(overlayChromeRect, visualAlpha);
			Color bracketColor = ColonialOfficeUIUtility.SpecDivider;
			bracketColor.a *= Mathf.Sqrt(visualAlpha);
			ColonialOfficeUIUtility.DrawCornerLBrackets(overlayChromeRect, bracketColor);
			float pw = Mathf.Min(FaqPanelMaxW, overlayChromeRect.width - 40f);
			float ph = Mathf.Min(FaqPanelMaxH, overlayChromeRect.height - 40f);
			Rect panel = new Rect(overlayChromeRect.x + (overlayChromeRect.width - pw) * 0.5f, overlayChromeRect.y + (overlayChromeRect.height - ph) * 0.5f, pw, ph);
			bool contentInteractive = visualAlpha >= 0.98f && !host.FaqClosing;
			float scalePanel = host.FaqClosing ? 1f : Mathf.Lerp(0.92f, 1f, openEased01);
			Vector2 pivot = new Vector2(panel.x + panel.width * 0.5f, panel.y + panel.height * 0.5f);
			Matrix4x4 prevMatrix = GUI.matrix;
			GUIUtility.ScaleAroundPivot(new Vector2(scalePanel, scalePanel), pivot);
			try
			{
				DrawFaqPanel(panel, host, visualAlpha, openLinear01, openEased01, contentInteractive);
			}
			finally
			{
				GUI.matrix = prevMatrix;
			}
			if (contentInteractive && Event.current.type == EventType.MouseDown && Event.current.button == 0)
			{
				Vector2 m = Event.current.mousePosition;
				if (overlayChromeRect.Contains(m) && !panel.Contains(m))
				{
					host.BeginFaqClose();
					Event.current.Use();
				}
			}
		}

		private void DrawFaqPanel(Rect panel, Dialog_DMSColonialOffice host, float visualAlpha, float openLinear01, float openEased01, bool contentInteractive)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			_ = openLinear01;
			_ = openEased01;
			float sec = host.FaqClosing ? 999f : (Time.realtimeSinceStartup - host.FaqOpenStartRealtime);
			float segStrip = FaqStaggerAlpha(sec, 0.08f, 0.2f);
			float panelBgMul = segStrip * visualAlpha;
			Color panelBg = new Color(ColonialOfficeUIUtility.SpecPanelBg.r, ColonialOfficeUIUtility.SpecPanelBg.g, ColonialOfficeUIUtility.SpecPanelBg.b, panelBgMul);
			ColonialOfficeUIUtility.DrawBoxSolid(panel, panelBg);
			ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, visualAlpha));
			Widgets.DrawBox(panel, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			Rect strip = new Rect(panel.x, panel.y, FaqLeftStripW, panel.height);
			Color mb = ColonialOfficeUIUtility.SpecMilitaryButton;
			Color stripCol = new Color(mb.r, mb.g, mb.b, segStrip * visualAlpha);
			ColonialOfficeUIUtility.DrawBoxSolid(strip, stripCol);
			Rect body = new Rect(panel.x + FaqLeftStripW, panel.y, panel.width - FaqLeftStripW, panel.height);
			DrawFaqPanelFiberTexture(body, panelBgMul);
			DrawFaqPanelCopperCorners(panel, visualAlpha);
			float segTitleT = FaqStaggerAlpha(sec, 0.12f, 0.15f);
			float titleAlphaMul = segTitleT * visualAlpha;
			float yTitleOff = host.FaqClosing ? 0f : Mathf.Lerp(4f, 0f, segTitleT);
			Rect closeR = new Rect(body.xMax - 42f, body.y + 8f + yTitleOff, 32f, 28f);
			bool prevGui = GUI.enabled;
			GUI.enabled = contentInteractive;
			if (ColonialOfficeUIUtility.DrawTextLink(closeR, "[×]", FadeColor(ColonialOfficeUIUtility.SpecWarmCopper, titleAlphaMul), FadeColor(ColonialOfficeUIUtility.SpecWarmCopperHover, titleAlphaMul)))
			{
				host.BeginFaqClose();
			}

			string categoryTitle = ("DMSNF_ColonialOffice_Home_Card" + host.faqModalIndex + "_Title").Translate();
			string faqHead = "DMSNF_ColonialOffice_Home_FaqHeader".Translate(categoryTitle);
			string archiveRef = "DMSNF_ColonialOffice_Home_FaqArchiveRef".Translate((host.faqModalIndex + 1).ToString("00"));
			GameFont titleFontPrev = Text.Font;
			Text.Font = GameFont.Tiny;
			float archiveW = Text.CalcSize(archiveRef).x;
			Text.Font = titleFontPrev;
			Rect titleRow = new Rect(body.x + 12f, body.y + 6f + yTitleOff, body.width - 56f, FaqTitleZoneH - 12f);
			Rect archiveR = new Rect(titleRow.xMax - archiveW, titleRow.y, archiveW, titleRow.height);
			Rect titleArea = new Rect(titleRow.x, titleRow.y, Mathf.Max(1f, titleRow.width - archiveW - 8f), titleRow.height);
			Color titleCol = FadeColor(ColonialOfficeUIUtility.SpecTextTitle, titleAlphaMul);
			ColonialOfficeUIUtility.DrawColoredLabel(titleArea, faqHead, titleCol, GameFont.Medium, TextAnchor.MiddleLeft);
			Color archiveCol = FadeColor(ColonialOfficeUIUtility.SpecDivider, titleAlphaMul);
			ColonialOfficeUIUtility.DrawColoredLabel(archiveR, archiveRef, archiveCol, GameFont.Tiny, TextAnchor.MiddleRight);
			Rect scrollOuter = new Rect(body.x + 10f, body.y + FaqTitleZoneH, body.width - 20f, body.height - FaqTitleZoneH - 10f);
			float segScroll = FaqStaggerAlpha(sec, 0.16f, 0.12f);
			DrawFaqInnerMilCorners(scrollOuter.ContractedBy(1f), visualAlpha * segScroll);
			float linkH = 28f;
			FaqQaKeyPair[] pairs = FaqPairsByCard[host.faqModalIndex];
			float yMeasure = 0f;
			GameFont pf = Text.Font;
			float wv = scrollOuter.width - 28f;
			float viewInnerW = scrollOuter.width - 20f;
			EnsureFaqHeightsCached(host.faqModalIndex, wv);
			Text.Font = GameFont.Small;
			for (int i = 0; i < pairs.Length; i++)
			{
				float hq = faqQuestionHeights[i];
				float ha = faqAnswerHeights[i];
				yMeasure += hq + 8f + ha + 10f;
				if (i < pairs.Length - 1)
				{
					yMeasure += 10f;
				}
			}

			yMeasure += linkH + 12f;
			Text.Font = pf;
			Widgets.BeginScrollView(scrollOuter, ref faqScroll, new Rect(0f, 0f, viewInnerW, Mathf.Max(scrollOuter.height, yMeasure)));
			float cy = 0f;
			Text.Font = GameFont.Small;
			for (int i = 0; i < pairs.Length; i++)
			{
				float segRow = FaqStaggerAlpha(sec, 0.16f + i * 0.04f, 0.12f);
				float rowMul = Mathf.Min(segRow, segScroll) * visualAlpha;
				float yRowOff = host.FaqClosing ? 0f : Mathf.Lerp(4f, 0f, segRow);
				string q = pairs[i].Q.Translate();
				string a = pairs[i].A.Translate();
				float qTextW = wv;
				float hq = faqQuestionHeights[i];
				Rect qR = new Rect(6f, cy + yRowOff, qTextW, hq);
				ColonialOfficeUIUtility.DrawColoredLabel(qR, q, FadeColor(ColonialOfficeUIUtility.SpecTextTitle, rowMul), GameFont.Small, TextAnchor.UpperLeft);
				GameFont qFontPrev = Text.Font;
				Text.Font = GameFont.Small;
				float qLineW = Mathf.Min(qR.width, Text.CalcSize(q).x + 2f);
				Text.Font = qFontPrev;
				float decoY = qR.yMax - 1f;
				ColonialOfficeUIUtility.DrawBoxSolid(new Rect(qR.x, decoY, qLineW, 1f), new Color(ColonialOfficeUIUtility.SpecWarmCopper.r, ColonialOfficeUIUtility.SpecWarmCopper.g, ColonialOfficeUIUtility.SpecWarmCopper.b, 0.22f * rowMul));
				ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecWarmCopper.r, ColonialOfficeUIUtility.SpecWarmCopper.g, ColonialOfficeUIUtility.SpecWarmCopper.b, 0.10f * rowMul));
				ColonialOfficeUIUtility.DrawDashedLineHorizontal(qR.x, decoY + 2f, qLineW, 1f, 3f);
				ColonialOfficeUIUtility.SetGuiColor(Color.white);
				cy += hq + 8f;
				float ha = faqAnswerHeights[i];
				Rect aR = new Rect(6f + FaqAnswerIndent, cy + yRowOff, wv - FaqAnswerIndent, ha);
				float answerLineX = aR.x - 8f;
				ColonialOfficeUIUtility.DrawBoxSolid(new Rect(answerLineX, aR.y, 1f, ha), new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.20f * rowMul));
				ColonialOfficeUIUtility.DrawColoredLabel(aR, a, FadeColor(ColonialOfficeUIUtility.SpecTextMutedBlue, rowMul), GameFont.Small, TextAnchor.UpperLeft);
				cy += ha + 10f;
				if (i < pairs.Length - 1)
				{
					float divW = viewInnerW * 0.78f;
					float divX = viewInnerW * 0.12f;
					float divAlpha = 0.45f * rowMul;
					Color divCol = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, divAlpha);
					ColonialOfficeUIUtility.DrawBoxSolid(new Rect(divX, cy + 4f + yRowOff, divW, 1f), divCol);
					cy += 10f;
				}
			}

			Text.Font = pf;
			float segLink = FaqStaggerAlpha(sec, 0.28f, 0.12f);
			float linkMul = segLink * visualAlpha;
			float yLinkOff = host.FaqClosing ? 0f : Mathf.Lerp(4f, 0f, segLink);
			string linkLabel = "DMSNF_ColonialOffice_Home_FaqLink".Translate();
			Rect linkR = new Rect(6f, cy + 4f + yLinkOff, viewInnerW - 12f, linkH);
			Color g0 = FadeColor(ColonialOfficeUIUtility.SpecMilitaryButton, linkMul);
			Color g1 = FadeColor(ColonialOfficeUIUtility.SpecMilitaryButtonHover, linkMul);
			if (ColonialOfficeUIUtility.DrawTextLink(linkR, linkLabel, g0, g1))
			{
				host.NavigateToSection(FaqLinkSection(host.faqModalIndex));
			}

			Widgets.EndScrollView();
			GUI.enabled = prevGui;
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
		}

		private static void DrawFaqPanelFiberTexture(Rect body, float panelBgMul)
		{
			// 档案纸颗粒感；普通 sRGB 屏不可见时可提至 0.10f
			Color fiberCol = new Color(
				ColonialOfficeUIUtility.SpecDivider.r,
				ColonialOfficeUIUtility.SpecDivider.g,
				ColonialOfficeUIUtility.SpecDivider.b,
				FaqPanelFiberAlpha * panelBgMul);
			GUI.BeginGroup(body);
			for (float y = 0f; y < body.height; y += 4f)
			{
				ColonialOfficeUIUtility.DrawBoxSolid(new Rect(0f, y, body.width, 1f), fiberCol);
			}

			GUI.EndGroup();
		}

		private static float FaqStaggerAlpha(float secFromOpen, float delay, float duration)
		{
			if (secFromOpen < delay)
			{
				return 0f;
			}

			return Mathf.Clamp01((secFromOpen - delay) / Mathf.Max(1e-5f, duration));
		}

		private static void DrawFaqOverlayVignette(Rect overlay, float visualAlpha)
		{
			if (visualAlpha < 0.01f)
			{
				return;
			}

			float a = 0.12f * visualAlpha;
			float s = Mathf.Min(140f, overlay.width * 0.22f, overlay.height * 0.22f);
			Color c = new Color(0f, 0f, 0f, a);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(overlay.x, overlay.y, s, s), c);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(overlay.xMax - s, overlay.y, s, s), c);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(overlay.x, overlay.yMax - s, s, s), c);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(overlay.xMax - s, overlay.yMax - s, s, s), c);
		}

		private static Color FadeColor(Color c, float mul)
		{
			return new Color(c.r, c.g, c.b, c.a * mul);
		}

		private static void DrawFaqPanelCopperCorners(Rect panel, float visualAlpha)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			const float arm = 10f;
			const float inset = 5f;
			Color c = new Color(ColonialOfficeUIUtility.SpecWarmCopper.r, ColonialOfficeUIUtility.SpecWarmCopper.g, ColonialOfficeUIUtility.SpecWarmCopper.b, visualAlpha);
			ColonialOfficeUIUtility.SetGuiColor(c);
			float x0 = panel.x + inset;
			float y0 = panel.y + inset;
			Widgets.DrawLineHorizontal(x0, y0, arm);
			Widgets.DrawLineVertical(x0, y0, arm);
			float x1 = panel.xMax - inset;
			float y1 = panel.yMax - inset;
			Widgets.DrawLineHorizontal(x1 - arm, y1, arm);
			Widgets.DrawLineVertical(x1, y1 - arm, arm);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
		}

		private static void DrawFaqInnerMilCorners(Rect contentFrame, float visualAlpha)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			const float arm = 7f;
			const float inset = 3f;
			Color c = new Color(ColonialOfficeUIUtility.SpecAccentMilitary.r, ColonialOfficeUIUtility.SpecAccentMilitary.g, ColonialOfficeUIUtility.SpecAccentMilitary.b, 0.55f * visualAlpha);
			ColonialOfficeUIUtility.SetGuiColor(c);
			float x0 = contentFrame.x + inset;
			float y0 = contentFrame.y + inset;
			float x1 = contentFrame.xMax - inset;
			float y1 = contentFrame.yMax - inset;
			Widgets.DrawLineHorizontal(x0, y0, arm);
			Widgets.DrawLineVertical(x0, y0, arm);
			Widgets.DrawLineHorizontal(x1 - arm, y0, arm);
			Widgets.DrawLineVertical(x1, y0, arm);
			Widgets.DrawLineHorizontal(x0, y1, arm);
			Widgets.DrawLineVertical(x0, y1 - arm, arm);
			Widgets.DrawLineHorizontal(x1 - arm, y1, arm);
			Widgets.DrawLineVertical(x1, y1 - arm, arm);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
		}

		private static ColonialOfficeSection FaqLinkSection(int cardIndex)
		{
			switch (cardIndex)
			{
				case 0:
					return ColonialOfficeSection.QualificationLicense;
				case 1:
					return ColonialOfficeSection.PeriodicProcurement;
				default:
					return ColonialOfficeSection.FleetSupport;
			}
		}

		private void DrawDutyFull(Rect inRect, Dialog_DMSColonialOffice host)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			host.EnsureDutyWelcomeIfNeeded();
			EnsureLinPortrait();
			float w = inRect.width;
			float h = inRect.height;
			float chatW = Mathf.Floor((w - 24f) * (840f / 1184f));
			float portW = w - 24f - chatW;
			Rect backR = new Rect(inRect.x + 8f, inRect.y + 4f, 200f, 22f);
			if (ColonialOfficeUIUtility.DrawTextLink(backR, "DMSNF_ColonialOffice_Duty_BackLink".Translate(), ColonialOfficeUIUtility.SpecMilitaryButton, ColonialOfficeUIUtility.SpecMilitaryButtonHover))
			{
				host.BeginHomeLandingView();
			}

			float topPad = 30f;
			Rect chatCol = new Rect(inRect.x, inRect.y + topPad, chatW, h - topPad - DutyBottomStatusH);
			Rect portCol = new Rect(inRect.x + chatW + 24f, inRect.y + topPad, portW, h - topPad - DutyBottomStatusH);
			ColonialOfficeUIUtility.DrawBoxSolid(chatCol, ColonialOfficeUIUtility.SpecPanelBg);
			ColonialOfficeUIUtility.DrawLightGrid(chatCol, new Color(1f, 1f, 1f, 0.04f), 24f);
			float optReserve = DutyOptionsH + 10f;
			Rect chatScrollOuter = new Rect(chatCol.x + 4f, chatCol.y + 4f, chatCol.width - 8f, chatCol.height - optReserve);
			float bubbleWMeasure = chatScrollOuter.width - 28f;
			float chatContentH = MeasureDutyChatHeight(host, bubbleWMeasure);
			Widgets.BeginScrollView(chatScrollOuter, ref dutyChatScroll, new Rect(0f, 0f, chatScrollOuter.width - 20f, Mathf.Max(chatScrollOuter.height, chatContentH)));
			float cy = 0f;
			for (int i = 0; i < host.dutyChatLines.Count; i++)
			{
				DutyChatLine line = host.dutyChatLines[i];
				string msg = line.MsgKey.Translate();
				float bubbleW = chatScrollOuter.width - 28f;
				float bh = dutyChatBubbleHeights[i];
				if (line.Speaker == DutyChatSpeaker.Staff)
				{
					Rect br = new Rect(4f, cy, bubbleW * 0.92f, bh);
					ColonialOfficeUIUtility.DrawChatBubbleStaff(br, msg);
					cy += bh + 8f;
				}
				else
				{
					float left = bubbleW * 0.08f + 8f;
					Rect br = new Rect(left, cy, bubbleW * 0.92f, bh);
					ColonialOfficeUIUtility.DrawChatBubblePlayer(br, msg);
					cy += bh + 8f;
				}
			}

			Widgets.EndScrollView();
			Rect optRow = new Rect(chatCol.x + 6f, chatCol.yMax - DutyOptionsH - 4f, chatCol.width - 12f, DutyOptionsH);
			DrawDutyOptions(optRow, host);
			ColonialOfficeUIUtility.DrawBoxSolid(portCol, ColonialOfficeUIUtility.SpecPortraitPanelBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(portCol, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			const float copperInset = 6f;
			const float copperH = 2f;
			const float copperGapAbove = 4f;
			float copperY = portCol.yMax - 14f;
			float captionBarBottom = copperY - copperGapAbove;
			float captionBarTop = captionBarBottom - DutyPortraitCaptionBarH;
			if (linPortraitCache != null)
			{
				Rect pr = portCol.ContractedBy(10f);
				GUI.DrawTexture(pr, linPortraitCache, ScaleMode.ScaleToFit);
			}

			Color barBg = ColonialOfficeUIUtility.ColWindowBg;
			barBg.a = 0.5f;
			Rect captionBar = new Rect(portCol.x + copperInset, captionBarTop, portCol.width - copperInset * 2f, DutyPortraitCaptionBarH);
			ColonialOfficeUIUtility.DrawBoxSolid(captionBar, barBg);
			ColonialOfficeUIUtility.DrawColoredLabel(captionBar, "DMSNF_ColonialOffice_Duty_PortraitCaption".Translate(), Color.white, GameFont.Tiny, TextAnchor.MiddleCenter);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecWarmCopper);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(portCol.x + copperInset, copperY, portCol.width - copperInset * 2f, copperH), ColonialOfficeUIUtility.SpecWarmCopper);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inRect.x + 8f, inRect.yMax - DutyBottomStatusH, inRect.width - 16f, DutyBottomStatusH), "DMSNF_ColonialOffice_Duty_BottomStatus".Translate(), ColonialOfficeUIUtility.SpecMarqueeText, GameFont.Tiny, TextAnchor.MiddleLeft);
		}

		private void EnsureFaqHeightsCached(int cardIndex, float wv)
		{
			unchecked
			{
				int key = cardIndex * 31 + wv.GetHashCode();
				key = key * 31 + (LanguageDatabase.activeLanguage?.FriendlyNameEnglish?.GetHashCode() ?? 0);
				FaqQaKeyPair[] pairs = FaqPairsByCard[cardIndex];
				if (key == faqHeightsCacheKey && faqQuestionHeights.Count == pairs.Length)
				{
					return;
				}

				faqQuestionHeights.Clear();
				faqAnswerHeights.Clear();
				GameFont pf = Text.Font;
				Text.Font = GameFont.Small;
				for (int i = 0; i < pairs.Length; i++)
				{
					string q = pairs[i].Q.Translate();
					string a = pairs[i].A.Translate();
					faqQuestionHeights.Add(Text.CalcHeight(q, wv));
					faqAnswerHeights.Add(Text.CalcHeight(a, wv - FaqAnswerIndent));
				}

				Text.Font = pf;
				faqHeightsCacheKey = key;
			}
		}

		private float MeasureDutyChatHeight(Dialog_DMSColonialOffice host, float bubbleW)
		{
			int key = ComputeDutyChatMeasureKey(host, bubbleW);
			if (key == dutyChatMeasureKey && Mathf.Approximately(dutyChatMeasureBubbleW, bubbleW) && dutyChatBubbleHeights.Count == host.dutyChatLines.Count)
			{
				float cy = 0f;
				for (int i = 0; i < dutyChatBubbleHeights.Count; i++)
				{
					cy += dutyChatBubbleHeights[i] + 8f;
				}

				return cy;
			}

			dutyChatBubbleHeights.Clear();
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			float innerW = bubbleW * 0.92f - 16f;
			float cy2 = 0f;
			for (int i = 0; i < host.dutyChatLines.Count; i++)
			{
				string msg = host.dutyChatLines[i].MsgKey.Translate();
				float th = Text.CalcHeight(msg, innerW) + 12f;
				float bh = Mathf.Max(40f, th);
				dutyChatBubbleHeights.Add(bh);
				cy2 += bh + 8f;
			}

			Text.Font = pf;
			dutyChatMeasureKey = key;
			dutyChatMeasureBubbleW = bubbleW;
			return cy2;
		}

		private static int ComputeDutyChatMeasureKey(Dialog_DMSColonialOffice host, float bubbleW)
		{
			unchecked
			{
				int fp = host.dutyChatLines.Count;
				fp = fp * 31 + bubbleW.GetHashCode();
				for (int i = 0; i < host.dutyChatLines.Count; i++)
				{
					fp = fp * 31 + host.dutyChatLines[i].MsgKey.GetHashCode();
				}

				return fp;
			}
		}

		private void DrawDutyOptions(Rect optRow, Dialog_DMSColonialOffice host)
		{
			int[] ids = { 0, 1, 2, 3 };
			float gap = 8f;
			int active = 0;
			for (int i = 0; i < ids.Length; i++)
			{
				if (!host.dutyOptionsUsed.Contains(ids[i]))
				{
					active++;
				}
			}

			if (active == 0)
			{
				return;
			}

			float cell = (optRow.width - (active - 1) * gap) / active;
			float x = optRow.x;
			for (int i = 0; i < ids.Length; i++)
			{
				int id = ids[i];
				if (host.dutyOptionsUsed.Contains(id))
				{
					continue;
				}

				string lbl = ("DMSNF_ColonialOffice_Duty_Opt" + id + "_Label").Translate();
				Rect r = new Rect(x, optRow.y, cell, optRow.height);
				if (ColonialOfficeUIUtility.DrawDutyOptionButton(r, lbl, true))
				{
					host.AppendDutyPlayerLine("DMSNF_ColonialOffice_Duty_Opt" + id + "_PlayerBubble");
					host.AppendDutyStaffLine("DMSNF_ColonialOffice_Duty_Opt" + id + "_Reply");
					host.dutyOptionsUsed.Add(id);
				}

				x += cell + gap;
			}
		}

		private static void EnsureFleetEmblem()
		{
			if (fleetEmblemCache == null)
			{
				fleetEmblemCache = ColonialOfficeUIUtility.TryLoadColonialOfficeHeaderIcon();
			}
		}

		private static void EnsureLinPortrait()
		{
			if (linPortraitCache == null)
			{
				linPortraitCache = ColonialOfficeUIUtility.TryLoadLinPortrait();
			}
		}
	}
}
