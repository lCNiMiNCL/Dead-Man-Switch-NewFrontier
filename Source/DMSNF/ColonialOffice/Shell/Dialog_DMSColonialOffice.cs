using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal sealed class Dialog_DMSColonialOffice : Window
	{
		private const float SafePadH = 32f;
		private const float SafePadV = 24f;
		private const float UrlBarHeight = 26f;
		private const float HeaderHeight = 96f;
		private const float NavHeight = 40f;
		private const float FooterHeight = 24f;
		private const float SectionGap = 8f;
		private const float MainNavPadX = 8f;
		private const float MainNavGap = 8f;
		private const float MarqueeScrollPixelsPerSecond = 20f;
		private const float MarqueeScrollPixelsPerSecondHover = 60f;
		private const int MarqueeTileCount = 3;
		private const float MarqueeTileGapWidthFactor = 1f;
		private const float FaqOpenDuration = 0.3f;
		private const float FaqCloseDuration = 0.2f;
		private const float HomeSlideEnterDuration = 0.3f;
		private const float HomeSlideExitDuration = 0.2f;
		private const float SectionSwitchDuration = 0.18f;
		private const float UrlBarActionGap = 16f;

		private readonly Dictionary<ColonialOfficeSection, IColonialOfficePage> pages = new Dictionary<ColonialOfficeSection, IColonialOfficePage>();
		private readonly Page_Home homePage;
		private readonly Page_ColonialOfficeBlocked blockedPage = new Page_ColonialOfficeBlocked();
		private ColonialOfficeSection currentSection = ColonialOfficeSection.Home;

		internal ColonialOfficeSection CurrentSection => currentSection;
		private TimeSpeed preOpenSpeed = TimeSpeed.Normal;
		private readonly Texture2D headerIcon;
		private float marqueeOffset;
		private float marqueeTextWidth = -1f;
		private string marqueeBuiltText = null!;

		internal ColonialOfficeHomeSubView homeSubViewTarget = ColonialOfficeHomeSubView.Landing;
		internal float homeSlideProgress;
		private float homeSlideAnimStartRealtime;
		private float homeSlideAnimFrom;
		private float homeSlideAnimTo;
		private float homeSlideAnimDuration = HomeSlideEnterDuration;
		internal bool faqModalOpen;
		internal int faqModalIndex;
		private bool faqClosing;
		private float faqOpenStartRealtime;
		private float faqCloseStartRealtime;
		private float faqAlphaAtCloseStart;
		internal readonly List<DutyChatLine> dutyChatLines = new List<DutyChatLine>();
		internal readonly HashSet<int> dutyOptionsUsed = new HashSet<int>();
		private float sectionSwitchAnimStartRealtime;
		private bool sectionSwitchAnimActive;
		private float urlCloseHoverVisual;
		private float urlBackHoverVisual;
		private float urlHomeHoverVisual;
		private readonly List<UrlBarHistoryFrame> urlBarHistory = new List<UrlBarHistoryFrame>();
		private readonly List<Map> playerHomeMapsCache = new List<Map>();
		private int currentColonyIndex;
		private int lastPlayerSettlementMapsFingerprint = int.MinValue;
		private int navMeasureCacheKey = int.MinValue;
		private GameFont cachedNavTabFont = GameFont.Small;
		private int urlBarBtnCacheLangKey = int.MinValue;
		private float cachedUrlBarBackW;
		private float cachedUrlBarHomeW;
		private float cachedUrlBarCloseW;
		private int headerLayoutCacheKey = int.MinValue;
		private float cachedHeaderTitleH;
		private float cachedHeaderContactH;
		private float cachedHeaderStatusH;
		private float cachedHeaderRightBlockW;
		private float cachedHeaderPrefixW;
		private float cachedHeaderNameW;
		private float cachedHeaderSwitchW;
		private float cachedHeaderManageW;
		private readonly ColonialOfficeTextTruncationCache settlementNameCache = new ColonialOfficeTextTruncationCache();

		internal Pawn Negotiator { get; }
		internal Faction ContactFaction { get; }

		internal string CurrentColonySettlementLabel =>
			playerHomeMapsCache.Count > 0 && currentColonyIndex >= 0 && currentColonyIndex < playerHomeMapsCache.Count
				? playerHomeMapsCache[currentColonyIndex].Parent.LabelCap
				: "—";

		internal int PlayerHomeSettlementCount => playerHomeMapsCache.Count;

		/// <summary>与 <c>primaryAuditMapUniqueId</c> 同步的主要定居点地图；无列表时回退 <see cref="Find.CurrentMap"/>。</summary>
		internal Map PrimarySettlementMap =>
			playerHomeMapsCache.Count > 0 && currentColonyIndex >= 0 && currentColonyIndex < playerHomeMapsCache.Count
				? playerHomeMapsCache[currentColonyIndex]
				: Find.CurrentMap;

		public Dialog_DMSColonialOffice(Pawn negotiator, Faction faction)
			: base(null)
		{
			Negotiator = negotiator;
			ContactFaction = faction;
			doCloseX = true;
			forcePause = false;
			absorbInputAroundWindow = false;
			doWindowBackground = false;
			drawShadow = true;
			closeOnClickedOutside = false;
			headerIcon = ColonialOfficeUIUtility.TryLoadColonialOfficeHeaderIcon();
			pages[ColonialOfficeSection.Home] = new Page_Home();
			homePage = (Page_Home)pages[ColonialOfficeSection.Home];
			pages[ColonialOfficeSection.QualificationLicense] = new Page_QualificationNotice();
			pages[ColonialOfficeSection.MaterialAllocation] = new Page_MaterialAllocation();
			pages[ColonialOfficeSection.TaskUndertaking] = new Page_TaskUndertaking();
			pages[ColonialOfficeSection.PeriodicProcurement] = new Page_ProcurementContract();
			pages[ColonialOfficeSection.FleetSupport] = new Page_Cooperation();
		}

		public override Vector2 InitialSize => new Vector2(1280f, 720f);

		protected override float Margin => 0f;

		/// <summary>
		/// 关闭联络终端以便玩家在地图上使用选址 Designator（如物资配给空投）；恢复暂停前速度的逻辑仍在 <see cref="PostClose"/>。
		/// </summary>
		internal void CloseForMapInteraction()
		{
			Close(false);
		}

		internal void OpenDeveloperToolsDialog()
		{
			if (!Prefs.DevMode || ContactFaction == null)
			{
				return;
			}

			Find.WindowStack.Add(new Dialog_DMSColonialOfficeDeveloper(this));
		}

		internal void OpenColonyScopeManagementDialog()
		{
			Find.WindowStack.Add(new Dialog_DMSColonialOfficeColonyScope(this));
		}

		/// <summary>
		/// 关闭殖民办公室并打开原版无线电谈判界面（与 <see cref="Faction.TryOpenComms"/> 内建逻辑一致）。
		/// </summary>
		internal void OpenVanillaCommsNegotiationAndClose()
		{
			if (Negotiator == null || ContactFaction == null)
			{
				return;
			}

			Close(false);
			Dialog_Negotiation dlg = new Dialog_Negotiation(Negotiator, ContactFaction, FactionDialogMaker.FactionDialogFor(Negotiator, ContactFaction), radioMode: true);
			dlg.soundAmbient = SoundDefOf.RadioComms_Ambience;
			Find.WindowStack.Add(dlg);
		}

		internal void RefreshPlayerHomeMapsCache()
		{
			ColonialOfficeColonyScopeUtility.RefreshPlayerSettlementMaps(playerHomeMapsCache);
			lastPlayerSettlementMapsFingerprint = ColonialOfficeColonyScopeUtility.ComputePlayerSettlementMapsFingerprint();
			headerLayoutCacheKey = int.MinValue;
			if (playerHomeMapsCache.Count == 0)
			{
				currentColonyIndex = 0;
				return;
			}

			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			if (scope != null && ColonialOfficeColonyScopeUtility.ResolveMap(scope.PrimaryAuditMapUniqueId) == null)
			{
				scope.SetPrimaryAuditMap(playerHomeMapsCache[0]);
			}

			currentColonyIndex = ColonialOfficeColonyScopeUtility.FindSettlementIndexForPrimary(playerHomeMapsCache);
			currentColonyIndex = Mathf.Clamp(currentColonyIndex, 0, playerHomeMapsCache.Count - 1);
		}

		internal void OpenColonySwitcherFloatMenu()
		{
			if (playerHomeMapsCache.Count <= 1)
			{
				return;
			}

			List<FloatMenuOption> opts = new List<FloatMenuOption>();
			for (int i = 0; i < playerHomeMapsCache.Count; i++)
			{
				int idx = i;
				string label = playerHomeMapsCache[i].Parent.LabelCap;
				opts.Add(new FloatMenuOption(label, delegate
				{
					currentColonyIndex = idx;
					ColonialOfficeColonyScopeUtility.SyncPrimaryFromSettlementIndex(playerHomeMapsCache, idx);
					headerLayoutCacheKey = int.MinValue;
				}));
			}

			Find.WindowStack.Add(new FloatMenu(opts));
		}

		public override void PreOpen()
		{
			base.PreOpen();
			urlBarHistory.Clear();
			sectionSwitchAnimActive = false;
			lastPlayerSettlementMapsFingerprint = int.MinValue;
			navMeasureCacheKey = int.MinValue;
			urlBarBtnCacheLangKey = int.MinValue;
			headerLayoutCacheKey = int.MinValue;
			RefreshPlayerHomeMapsCache();
			GameComponent_DMSNFColonialOfficeProcurementSplit.TryGet()?.RecordOfficeNegotiator(Negotiator);
			RebuildMarqueeText();
			if (Current.ProgramState == ProgramState.Playing && Find.TickManager != null)
			{
				preOpenSpeed = Find.TickManager.CurTimeSpeed;
				Find.TickManager.Pause();
			}
		}

		public override void PostClose()
		{
			base.PostClose();
			homePage.ResetAboutArchive();
			homeSubViewTarget = ColonialOfficeHomeSubView.Landing;
			homeSlideProgress = 0f;
			homeSlideAnimFrom = 0f;
			homeSlideAnimTo = 0f;
			homeSlideAnimStartRealtime = 0f;
			homeSlideAnimDuration = HomeSlideEnterDuration;
			faqModalOpen = false;
			faqModalIndex = 0;
			faqClosing = false;
			faqOpenStartRealtime = 0f;
			faqCloseStartRealtime = 0f;
			faqAlphaAtCloseStart = 0f;
			dutyChatLines.Clear();
			dutyOptionsUsed.Clear();
			marqueeBuiltText = null!;
			marqueeTextWidth = -1f;
			marqueeOffset = 0f;
			sectionSwitchAnimActive = false;
			sectionSwitchAnimStartRealtime = 0f;
			urlBarHistory.Clear();
			urlCloseHoverVisual = 0f;
			urlBackHoverVisual = 0f;
			urlHomeHoverVisual = 0f;
			if (Current.ProgramState == ProgramState.Playing && Find.TickManager != null && Find.TickManager.CurTimeSpeed == TimeSpeed.Paused)
			{
				Find.TickManager.CurTimeSpeed = preOpenSpeed;
			}
		}

		internal void NavigateToSection(ColonialOfficeSection sec, bool recordHistory = true)
		{
			if (recordHistory)
			{
				TryPushHistoryBeforeTransition(UrlBarHistoryFrame.FrameAfterNavigateTo(sec, homeSubViewTarget));
			}

			if (currentSection != sec)
			{
				sectionSwitchAnimStartRealtime = Time.realtimeSinceStartup;
				sectionSwitchAnimActive = true;
			}

			currentSection = sec;
			faqModalOpen = false;
			faqClosing = false;
		}

		internal bool FaqClosing => faqClosing;

		/// <summary>
		/// FAQ 遮罩显示中：顶栏/导航/主内容/跑马灯应禁用 IMGUI 交互，避免穿透点到下层（如咨询卡片）。
		/// </summary>
		internal bool FaqOverlayBlocksHomeChrome => (faqModalOpen || faqClosing) && currentSection == ColonialOfficeSection.Home;

		internal float FaqOpenStartRealtime => faqOpenStartRealtime;

		internal void OpenFaqFromCard(int cardIndex, string faqScrollAnchor = null!)
		{
			faqModalOpen = true;
			faqClosing = false;
			faqModalIndex = cardIndex;
			faqOpenStartRealtime = Time.realtimeSinceStartup;
			homePage.ResetFaqScroll();
			homePage.ApplyFaqScrollAnchorIfAny(faqScrollAnchor);
		}

		internal void BeginFaqClose()
		{
			if (!faqModalOpen && !faqClosing)
			{
				return;
			}

			if (faqClosing)
			{
				return;
			}

			faqClosing = true;
			faqCloseStartRealtime = Time.realtimeSinceStartup;
			faqAlphaAtCloseStart = CurrentFaqOpenEasedAlpha();
		}

		internal void BeginDutyOfficerView()
		{
			TryPushHistoryBeforeTransition(new UrlBarHistoryFrame(ColonialOfficeSection.Home, ColonialOfficeHomeSubView.DutyOfficer));
			faqModalOpen = false;
			faqClosing = false;
			homeSlideAnimFrom = homeSlideProgress;
			homeSlideAnimTo = 1f;
			homeSlideAnimDuration = HomeSlideEnterDuration;
			homeSlideAnimStartRealtime = Time.realtimeSinceStartup;
			homeSubViewTarget = ColonialOfficeHomeSubView.DutyOfficer;
		}

		internal void BeginHomeLandingView()
		{
			TryPushHistoryBeforeTransition(new UrlBarHistoryFrame(ColonialOfficeSection.Home, ColonialOfficeHomeSubView.Landing));
			homeSlideAnimFrom = homeSlideProgress;
			homeSlideAnimTo = 0f;
			homeSlideAnimDuration = HomeSlideExitDuration;
			homeSlideAnimStartRealtime = Time.realtimeSinceStartup;
			homeSubViewTarget = ColonialOfficeHomeSubView.Landing;
		}

		internal void EnsureDutyWelcomeIfNeeded()
		{
			if (dutyChatLines.Count > 0)
			{
				return;
			}

			dutyChatLines.Add(new DutyChatLine(DutyChatSpeaker.Staff, "DMSNF_ColonialOffice_Duty_Welcome"));
		}

		internal void AppendDutyPlayerLine(string msgKey)
		{
			dutyChatLines.Add(new DutyChatLine(DutyChatSpeaker.Player, msgKey));
		}

		internal void AppendDutyStaffLine(string msgKey)
		{
			dutyChatLines.Add(new DutyChatLine(DutyChatSpeaker.Staff, msgKey));
		}

		public override void DoWindowContents(Rect inRect)
		{
			Widgets.DrawBoxSolid(inRect, ColonialOfficeUIUtility.ColWindowBg);
			Rect safe = new Rect(inRect.x + SafePadH, inRect.y + SafePadV, inRect.width - 2f * SafePadH, inRect.height - 2f * SafePadV);
			ColonialOfficeUIUtility.DrawCornerLBrackets(safe, ColonialOfficeUIUtility.SpecDivider);
			float mainH = safe.height - UrlBarHeight - HeaderHeight - NavHeight - FooterHeight - 4f * SectionGap;
			if (mainH < 120f)
			{
				mainH = 120f;
			}

			if (currentSection == ColonialOfficeSection.Home)
			{
				UpdateHomeSlideProgress();
			}

			float y = safe.y;
			bool portalBlocked = ColonialOfficeRelationUtility.IsPortalAccessBlocked();
			DrawUrlBar(new Rect(safe.x, y, safe.width, UrlBarHeight), portalBlocked);
			y += UrlBarHeight + SectionGap;
			bool prevGuiEnabled = GUI.enabled;
			if (FaqOverlayBlocksHomeChrome)
			{
				GUI.enabled = false;
			}

			DrawHeader(new Rect(safe.x, y, safe.width, HeaderHeight), portalBlocked);
			y += HeaderHeight + SectionGap;
			DrawMainNavRow(new Rect(safe.x, y, safe.width, NavHeight), portalBlocked);
			y += NavHeight + SectionGap;
			Rect body = new Rect(safe.x, y, safe.width, mainH);
			if (portalBlocked)
			{
				blockedPage.Draw(body, this);
			}
			else
			{
				DrawMainContent(body);
			}

			DrawFooterMarquee(new Rect(safe.x, safe.yMax - FooterHeight, safe.width, FooterHeight), portalBlocked);
			GUI.enabled = prevGuiEnabled;
			bool faqWantsDraw = !portalBlocked && (faqModalOpen || faqClosing) && currentSection == ColonialOfficeSection.Home;
			if (faqWantsDraw)
			{
				bool closingBeforeTick = faqClosing;
				float visualAlpha = ComputeFaqVisualAlpha();
				if (visualAlpha > 0.001f)
				{
					float openLin = closingBeforeTick && visualAlpha > 0.01f
						? 1f
						: Mathf.Clamp01((Time.realtimeSinceStartup - faqOpenStartRealtime) / FaqOpenDuration);
					float openEase = openLin * (2f - openLin);
					Rect faqOverlay = ComputeFaqChromeOverlayRect(safe);
					homePage.DrawFaqOverlay(faqOverlay, this, visualAlpha, openLin, openEase);
				}
			}
		}

		private static Rect ComputeFaqChromeOverlayRect(Rect safe)
		{
			float y = safe.y + UrlBarHeight + SectionGap;
			float h = safe.height - UrlBarHeight - SectionGap;
			return new Rect(safe.x, y, safe.width, h);
		}

		private float ComputeFaqVisualAlpha()
		{
			float now = Time.realtimeSinceStartup;
			if (faqClosing)
			{
				float tLin = Mathf.Clamp01((now - faqCloseStartRealtime) / FaqCloseDuration);
				if (tLin >= 1f - 1e-5f)
				{
					faqModalOpen = false;
					faqClosing = false;
					return 0f;
				}

				float tEaseIn = tLin * tLin;
				return Mathf.Lerp(faqAlphaAtCloseStart, 0f, tEaseIn);
			}

			if (faqModalOpen)
			{
				float tLin = Mathf.Clamp01((now - faqOpenStartRealtime) / FaqOpenDuration);
				return tLin * (2f - tLin);
			}

			return 0f;
		}

		private float CurrentFaqOpenEasedAlpha()
		{
			float tLin = Mathf.Clamp01((Time.realtimeSinceStartup - faqOpenStartRealtime) / FaqOpenDuration);
			return tLin * (2f - tLin);
		}

		private void UpdateHomeSlideProgress()
		{
			float elapsed = Time.realtimeSinceStartup - homeSlideAnimStartRealtime;
			float dur = Mathf.Max(1e-5f, homeSlideAnimDuration);
			float tLin = Mathf.Clamp01(elapsed / dur);
			float eased = tLin * (2f - tLin);
			homeSlideProgress = Mathf.Lerp(homeSlideAnimFrom, homeSlideAnimTo, eased);
			if (tLin >= 1f - 1e-5f)
			{
				homeSlideProgress = homeSlideAnimTo;
			}
		}

		private readonly struct UrlBarHistoryFrame : IEquatable<UrlBarHistoryFrame>
		{
			internal readonly ColonialOfficeSection Section;
			internal readonly ColonialOfficeHomeSubView HomeSub;

			internal UrlBarHistoryFrame(ColonialOfficeSection section, ColonialOfficeHomeSubView homeSub)
			{
				Section = section;
				HomeSub = homeSub;
			}

			internal static UrlBarHistoryFrame FromCurrent(ColonialOfficeSection sec, ColonialOfficeHomeSubView homeWhenHome)
			{
				if (sec != ColonialOfficeSection.Home)
				{
					return new UrlBarHistoryFrame(sec, ColonialOfficeHomeSubView.Landing);
				}

				return new UrlBarHistoryFrame(sec, homeWhenHome);
			}

			internal static UrlBarHistoryFrame FrameAfterNavigateTo(ColonialOfficeSection sec, ColonialOfficeHomeSubView homeWhenHome)
			{
				if (sec != ColonialOfficeSection.Home)
				{
					return new UrlBarHistoryFrame(sec, ColonialOfficeHomeSubView.Landing);
				}

				return new UrlBarHistoryFrame(sec, homeWhenHome);
			}

			public bool Equals(UrlBarHistoryFrame other) =>
				Section == other.Section && HomeSub == other.HomeSub;

			public override bool Equals(object? obj) => obj is UrlBarHistoryFrame o && Equals(o);

			public override int GetHashCode() => ((int)Section * 397) ^ (int)HomeSub;
		}

		private UrlBarHistoryFrame CurrentFrame() => UrlBarHistoryFrame.FromCurrent(currentSection, homeSubViewTarget);

		private void TryPushHistoryBeforeTransition(UrlBarHistoryFrame nextFrame)
		{
			UrlBarHistoryFrame cur = CurrentFrame();
			if (cur.Equals(nextFrame))
			{
				return;
			}

			urlBarHistory.Add(cur);
		}

		private void ClearUrlBarHistory() => urlBarHistory.Clear();

		private static string SectionToUrlPathSegment(ColonialOfficeSection sec)
		{
			switch (sec)
			{
				case ColonialOfficeSection.Home:
					return "home/";
				case ColonialOfficeSection.QualificationLicense:
					return "qualifications/";
				case ColonialOfficeSection.MaterialAllocation:
					return "materiel/";
				case ColonialOfficeSection.TaskUndertaking:
					return "tasks/";
				case ColonialOfficeSection.PeriodicProcurement:
					return "chartered-procurement/";
				case ColonialOfficeSection.FleetSupport:
					return "support/";
				default:
					return "home/";
			}
		}

		private static string BuildCfColonUrl(ColonialOfficeSection sec) => "cf://colony-office/" + SectionToUrlPathSegment(sec);

		private void ResetHomeToLanding()
		{
			homePage.ResetAboutArchive();
			homeSubViewTarget = ColonialOfficeHomeSubView.Landing;
			homeSlideProgress = 0f;
			homeSlideAnimFrom = 0f;
			homeSlideAnimTo = 0f;
			homeSlideAnimStartRealtime = Time.realtimeSinceStartup;
			homeSlideAnimDuration = HomeSlideEnterDuration;
		}

		private void SnapHomeSlideTo(ColonialOfficeHomeSubView sub)
		{
			float p = sub == ColonialOfficeHomeSubView.DutyOfficer ? 1f : 0f;
			homeSlideProgress = p;
			homeSlideAnimFrom = p;
			homeSlideAnimTo = p;
			homeSlideAnimStartRealtime = Time.realtimeSinceStartup;
			homeSlideAnimDuration = HomeSlideEnterDuration;
		}

		private void ApplyHistoryFrame(UrlBarHistoryFrame f)
		{
			ColonialOfficeSection prev = currentSection;
			faqModalOpen = false;
			faqClosing = false;
			if (f.Section == ColonialOfficeSection.Home)
			{
				if (prev != ColonialOfficeSection.Home)
				{
					sectionSwitchAnimStartRealtime = Time.realtimeSinceStartup;
					sectionSwitchAnimActive = true;
				}

				currentSection = ColonialOfficeSection.Home;
				homeSubViewTarget = f.HomeSub;
				SnapHomeSlideTo(f.HomeSub);
			}
			else
			{
				if (prev != f.Section)
				{
					sectionSwitchAnimStartRealtime = Time.realtimeSinceStartup;
					sectionSwitchAnimActive = true;
				}

				currentSection = f.Section;
			}
		}

		private void EnsurePlayerHomeMapsCacheFresh()
		{
			int fp = ColonialOfficeColonyScopeUtility.ComputePlayerSettlementMapsFingerprint();
			if (fp != lastPlayerSettlementMapsFingerprint)
			{
				RefreshPlayerHomeMapsCache();
			}
		}

		private static int CurrentUiLanguageKey()
		{
			return LanguageDatabase.activeLanguage?.FriendlyNameEnglish?.GetHashCode() ?? 0;
		}

		private void EnsureUrlBarButtonWidthsCached()
		{
			int langKey = CurrentUiLanguageKey();
			if (langKey == urlBarBtnCacheLangKey)
			{
				return;
			}

			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			cachedUrlBarBackW = Text.CalcSize("DMSNF_ColonialOffice_UrlBar_Back".Translate()).x + 16f;
			cachedUrlBarHomeW = Text.CalcSize("DMSNF_ColonialOffice_UrlBar_Home".Translate()).x + 16f;
			cachedUrlBarCloseW = Text.CalcSize("DMSNF_ColonialOffice_UrlBar_Close".Translate()).x + 16f;
			Text.Font = pf;
			urlBarBtnCacheLangKey = langKey;
		}

		private void EnsureHeaderLayoutCached(Rect rect, string titleStr, string contactLine, string statusLine, float titleAvailW)
		{
			string colonyLbl = CurrentColonySettlementLabel;
			bool multi = PlayerHomeSettlementCount >= 2;
			unchecked
			{
				int key = rect.width.GetHashCode();
				key = key * 31 + CurrentUiLanguageKey();
				key = key * 31 + (titleStr?.GetHashCode() ?? 0);
				key = key * 31 + (contactLine?.GetHashCode() ?? 0);
				key = key * 31 + (statusLine?.GetHashCode() ?? 0);
				key = key * 31 + (colonyLbl?.GetHashCode() ?? 0);
				key = key * 31 + (multi ? 1 : 0);
				if (key == headerLayoutCacheKey)
				{
					return;
				}

				GameFont pf = Text.Font;
				Text.Font = GameFont.Medium;
				cachedHeaderTitleH = Text.CalcHeight(titleStr, titleAvailW);
				Text.Font = GameFont.Small;
				cachedHeaderContactH = Text.CalcHeight(contactLine, rect.width);
				Text.Font = GameFont.Tiny;
				cachedHeaderStatusH = Text.CalcHeight(statusLine, rect.width);

				const float headerPrimaryInfoGap = 16f;
				const float headerRightEdgePad = 8f;
				string primaryPrefix = "DMSNF_ColonialOffice_AuditBase_PrimaryLabel".Translate() + "：";
				Text.Font = GameFont.Small;
				cachedHeaderPrefixW = Text.CalcSize(primaryPrefix).x;
				cachedHeaderNameW = Text.CalcSize(colonyLbl).x;
				float row1W = cachedHeaderPrefixW + cachedHeaderNameW;
				if (multi)
				{
					Text.Font = GameFont.Tiny;
					cachedHeaderSwitchW = Text.CalcSize("DMSNF_ColonialOffice_AuditBase_SwitchPrimary".Translate()).x;
					row1W += headerPrimaryInfoGap + cachedHeaderSwitchW;
				}
				else
				{
					cachedHeaderSwitchW = 0f;
				}

				Text.Font = GameFont.Tiny;
				cachedHeaderManageW = Text.CalcSize("DMSNF_ColonialOffice_AuditBase_ManageAnnexHeader".Translate()).x;
				float clampW = rect.width * 0.38f;
				cachedHeaderRightBlockW = Mathf.Min(Mathf.Max(row1W, cachedHeaderManageW) + headerRightEdgePad, clampW);
				Text.Font = pf;
				headerLayoutCacheKey = key;
			}
		}

		private void EnsureMainNavMetricsCached(float innerW, float tabW)
		{
			unchecked
			{
				int key = innerW.GetHashCode();
				key = key * 31 + CurrentUiLanguageKey();
				if (key == navMeasureCacheKey)
				{
					return;
				}

				GameFont prevFont = Text.Font;
				Text.Font = GameFont.Small;
				float maxW = 0f;
				foreach (string navKey in MainNavLabelKeys)
				{
					maxW = Mathf.Max(maxW, Text.CalcSize(navKey.Translate()).x);
				}

				float minCell = maxW + 14f;
				if (minCell > tabW + 0.01f)
				{
					Text.Font = GameFont.Tiny;
					maxW = 0f;
					foreach (string navKey in MainNavLabelKeys)
					{
						maxW = Mathf.Max(maxW, Text.CalcSize(navKey.Translate()).x);
					}

					minCell = maxW + 12f;
				}

				Text.Font = prevFont;
				cachedNavTabFont = minCell > tabW * 0.92f ? GameFont.Tiny : GameFont.Small;
				navMeasureCacheKey = key;
			}
		}

		private void DrawUrlBar(Rect rect, bool portalBlocked)
		{
			Widgets.DrawBoxSolid(rect, ColonialOfficeUIUtility.ColWindowBg);
			GUI.color = ColonialOfficeUIUtility.SpecDivider;
			Widgets.DrawLineHorizontal(rect.x, rect.yMax - 1f, rect.width);
			Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width);
			GUI.color = Color.white;
			GameFont pf = Text.Font;
			TextAnchor pa = Text.Anchor;
			Text.Font = GameFont.Tiny;
			string addr = BuildCfColonUrl(currentSection);
			string backStr = "DMSNF_ColonialOffice_UrlBar_Back".Translate();
			string homeStr = "DMSNF_ColonialOffice_UrlBar_Home".Translate();
			string closeStr = "DMSNF_ColonialOffice_UrlBar_Close".Translate();
			EnsureUrlBarButtonWidthsCached();
			float bw = cachedUrlBarBackW;
			float hw = cachedUrlBarHomeW;
			float cw = cachedUrlBarCloseW;
			float rightBlockW = cw + UrlBarActionGap + hw + UrlBarActionGap + bw;
			const float leftPad = 4f;
			float addrClipW = Mathf.Max(40f, rect.width - rightBlockW - leftPad);
			GUI.BeginGroup(new Rect(rect.x + leftPad, rect.y, addrClipW, rect.height));
			Text.Anchor = TextAnchor.MiddleLeft;
			GUI.color = portalBlocked ? ColonialOfficeUIUtility.SpecDisabledBg : ColonialOfficeUIUtility.SpecTextMutedBlue;
			Widgets.Label(new Rect(0f, 0f, addrClipW + 400f, rect.height), addr);
			GUI.color = Color.white;
			GUI.EndGroup();
			bool canBack = !portalBlocked && urlBarHistory.Count > 0;
			bool canHome = !portalBlocked && (currentSection != ColonialOfficeSection.Home || homeSubViewTarget == ColonialOfficeHomeSubView.DutyOfficer);
			float closeLeft = rect.xMax - 4f - cw;
			Rect closeHit = new Rect(closeLeft, rect.y, cw, rect.height);
			float homeLeft = closeLeft - UrlBarActionGap - hw;
			Rect homeHit = new Rect(homeLeft, rect.y, hw, rect.height);
			float backLeft = homeLeft - UrlBarActionGap - bw;
			Rect backHit = new Rect(backLeft, rect.y, bw, rect.height);
			bool hoverClose = Mouse.IsOver(closeHit);
			urlCloseHoverVisual = Mathf.Lerp(urlCloseHoverVisual, hoverClose ? 1f : 0f, Time.unscaledDeltaTime * 12f);
			Color closeCol = Color.Lerp(ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, urlCloseHoverVisual);
			ColonialOfficeUIUtility.DrawColoredLabel(closeHit, closeStr, closeCol, GameFont.Tiny, TextAnchor.MiddleCenter);
			if (hoverClose)
			{
				TooltipHandler.TipRegion(closeHit, new TipSignal("DMSNF_ColonialOffice_UrlBar_CloseTip".Translate(), 0x434F4C55));
			}

			if (Widgets.ButtonInvisible(closeHit, false))
			{
				Close();
			}

			bool hoverHome = canHome && Mouse.IsOver(homeHit);
			urlHomeHoverVisual = Mathf.Lerp(urlHomeHoverVisual, hoverHome ? 1f : 0f, Time.unscaledDeltaTime * 12f);
			Color homeBase = canHome ? ColonialOfficeUIUtility.SpecTextMutedBlue : ColonialOfficeUIUtility.SpecDisabledBg;
			Color homeCol = canHome
				? Color.Lerp(homeBase, ColonialOfficeUIUtility.SpecStatusGreen, urlHomeHoverVisual)
				: ColonialOfficeUIUtility.SpecDisabledBg;
			ColonialOfficeUIUtility.DrawColoredLabel(homeHit, homeStr, homeCol, GameFont.Tiny, TextAnchor.MiddleCenter);
			if (Mouse.IsOver(homeHit))
			{
				string homeTip = canHome
					? "DMSNF_ColonialOffice_UrlBar_HomeTip".Translate()
					: "DMSNF_ColonialOffice_UrlBar_HomeTipOnHome".Translate();
				TooltipHandler.TipRegion(homeHit, new TipSignal(homeTip, 0x434F4C57));
			}

			if (canHome && Widgets.ButtonInvisible(homeHit, false))
			{
				ClearUrlBarHistory();
				ResetHomeToLanding();
				NavigateToSection(ColonialOfficeSection.Home, recordHistory: false);
			}

			bool hoverBack = canBack && Mouse.IsOver(backHit);
			urlBackHoverVisual = Mathf.Lerp(urlBackHoverVisual, hoverBack ? 1f : 0f, Time.unscaledDeltaTime * 12f);
			Color backBase = canBack ? ColonialOfficeUIUtility.SpecTextMutedBlue : ColonialOfficeUIUtility.SpecDisabledBg;
			Color backCol = canBack
				? Color.Lerp(backBase, ColonialOfficeUIUtility.SpecStatusGreen, urlBackHoverVisual)
				: ColonialOfficeUIUtility.SpecDisabledBg;
			ColonialOfficeUIUtility.DrawColoredLabel(backHit, backStr, backCol, GameFont.Tiny, TextAnchor.MiddleCenter);
			if (canBack)
			{
				if (Mouse.IsOver(backHit))
				{
					TooltipHandler.TipRegion(backHit, new TipSignal("DMSNF_ColonialOffice_UrlBar_BackTip".Translate(), 0x434F4C58));
				}

				if (Widgets.ButtonInvisible(backHit, false))
				{
					int last = urlBarHistory.Count - 1;
					UrlBarHistoryFrame popped = urlBarHistory[last];
					urlBarHistory.RemoveAt(last);
					ApplyHistoryFrame(popped);
				}
			}

			Text.Anchor = pa;
			Text.Font = pf;
		}

		private void DrawHeader(Rect rect, bool portalBlocked)
		{
			EnsurePlayerHomeMapsCacheFresh();

			Widgets.DrawBoxSolid(rect, ColonialOfficeUIUtility.SpecBarBg);
			GUI.color = ColonialOfficeUIUtility.SpecDivider;
			Widgets.DrawLineHorizontal(rect.x, rect.yMax - 1f, rect.width);
			GUI.color = Color.white;

			const float iconSize = 48f;
			const float iconToTitleGap = 10f;
			const float gapLine1To2 = 6f;
			const float gapLine2To3 = 4f;
			const float headerRightEdgePad = 8f;
			const float headerLine2RightMargin = 12f;

			string titleStr = "DMSNF_ColonialOffice_WindowTitle".Translate();
			string fac = ContactFaction?.Name ?? "—";
			string contactLine = "DMSNF_ColonialOffice_Header_ContactLine".Translate(fac);
			string statusLine = "DMSNF_ColonialOffice_Header_StatusLine".Translate();

			float iconLead = headerIcon != null ? iconSize + iconToTitleGap : 0f;
			float titleAvailW = Mathf.Max(40f, rect.width - iconLead);
			EnsureHeaderLayoutCached(rect, titleStr, contactLine, statusLine, titleAvailW);
			float titleH = cachedHeaderTitleH;
			float contactH = cachedHeaderContactH;
			float statusH = cachedHeaderStatusH;

			float row1H = headerIcon != null ? Mathf.Max(iconSize, titleH) : titleH;
			float row2RightH = MeasureHeaderSettlementRightHeight();
			float leftStackBelowTitleH = contactH + gapLine2To3 + statusH;
			float totalContentH = row1H + gapLine1To2 + Mathf.Max(leftStackBelowTitleH, row2RightH);
			float y0 = rect.y + Mathf.Max(0f, (rect.height - totalContentH) * 0.5f);

			if (headerIcon != null)
			{
				float iy = y0 + (row1H - iconSize) * 0.5f;
				GUI.DrawTexture(new Rect(rect.x, iy, iconSize, iconSize), headerIcon, ScaleMode.ScaleToFit);
			}

			float titleX = rect.x + iconLead;
			Rect titleR = new Rect(titleX, y0, rect.xMax - titleX, row1H);
			Rect titleShadow = new Rect(titleR.x + 1f, titleR.y + 1f, titleR.width, titleR.height);
			Color shadowCol = new Color(ColonialOfficeUIUtility.SpecWarmCopper.r, ColonialOfficeUIUtility.SpecWarmCopper.g, ColonialOfficeUIUtility.SpecWarmCopper.b, 0.35f);
			ColonialOfficeUIUtility.DrawColoredLabel(titleShadow, titleStr, shadowCol, GameFont.Medium, TextAnchor.MiddleLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(titleR, titleStr, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.MiddleLeft);

			float y2 = y0 + row1H + gapLine1To2;
			float rightBlockW = cachedHeaderRightBlockW;
			float line2MainW = Mathf.Max(80f, rect.width - rightBlockW - headerLine2RightMargin - rect.x);
			Rect line2Left = new Rect(rect.x, y2, line2MainW, contactH);
			ColonialOfficeUIUtility.DrawColoredLabel(line2Left, contactLine, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.MiddleLeft);
			DrawHeaderSettlementRight(new Rect(rect.xMax - rightBlockW - headerRightEdgePad, y2, rightBlockW, row2RightH), portalBlocked);

			float y3 = y2 + contactH + gapLine2To3;
			Rect line3 = new Rect(rect.x, y3, rect.width, statusH);
			ColonialOfficeUIUtility.DrawColoredLabel(line3, statusLine, ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Tiny, TextAnchor.MiddleLeft);
		}

		private static float HeaderSettlementRightSubRowGap => 2f;

		private float MeasureHeaderSettlementRightHeight()
		{
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			float row1H = Text.LineHeight;
			Text.Font = GameFont.Tiny;
			float row2H = Text.LineHeight;
			Text.Font = pf;
			return row1H + HeaderSettlementRightSubRowGap + row2H;
		}

		private float MeasureHeaderSettlementRightWidth()
		{
			return cachedHeaderRightBlockW;
		}

		private void DrawHeaderSettlementRight(Rect rect, bool portalBlocked)
		{
			const float headerPrimaryInfoGap = 16f;
			string colonyLbl = CurrentColonySettlementLabel;
			bool multi = PlayerHomeSettlementCount >= 2;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			float row1H = Text.LineHeight;
			string primaryPrefix = "DMSNF_ColonialOffice_AuditBase_PrimaryLabel".Translate() + "：";
			float prefixW = cachedHeaderPrefixW;
			string switchLabel = "DMSNF_ColonialOffice_AuditBase_SwitchPrimary".Translate();
			float switchW = multi ? cachedHeaderSwitchW : 0f;
			float switchExtra = multi ? headerPrimaryInfoGap + switchW : 0f;
			// 名字可用宽度以区块左缘为基准：区块宽 − 前缀 − 右侧“变更申报”预留。
			// 测量字体必须与最终绘制字体一致（Small）；此前误用 x0 二次扣减（化简后恒等于 nameW - 32）
			// 且以 Tiny 字体测量，导致截断恒触发、绘制矩形过窄被换行裁剪，殖民地名字无法显示。
			float availableNameW = Mathf.Max(40f, rect.width - prefixW - switchExtra);
			ColonialOfficeTextTruncationCache.Result name = settlementNameCache.Get(colonyLbl, availableNameW);
			string displayNameLbl = name.Label;
			float displayNameW = name.Width;
			bool truncated = name.Truncated;

			// 按截断后的实际内容宽度右对齐锚定，保证 x0 不越过区块左缘。
			float row1BlockW = prefixW + displayNameW + switchExtra;
			float x0 = rect.xMax - row1BlockW;
			float row1Y = rect.y;
			Rect infoHit = new Rect(x0, row1Y, prefixW + displayNameW, row1H);
			TooltipHandler.TipRegion(infoHit, truncated ? colonyLbl : "DMSNF_ColonialOffice_Header_AuditBaseSummary_Tip".Translate());
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x0, row1Y, prefixW, row1H), primaryPrefix, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.MiddleRight);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x0 + prefixW, row1Y, displayNameW, row1H), displayNameLbl, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.MiddleRight);
			if (multi && !portalBlocked)
			{
				Rect switchR = new Rect(x0 + prefixW + displayNameW + headerPrimaryInfoGap, row1Y, switchW, row1H);
				Text.Font = GameFont.Tiny;
				TooltipHandler.TipRegion(switchR, "DMSNF_ColonialOffice_AuditBase_SwitchPrimary_Tip".Translate());
				if (ColonialOfficeUIUtility.DrawTextLink(switchR, switchLabel, ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Tiny))
				{
					OpenColonySwitcherFloatMenu();
				}
			}

			Text.Font = GameFont.Tiny;
			float row2Y = rect.y + row1H + HeaderSettlementRightSubRowGap;
			float row2H = Text.LineHeight;
			string manageLabel = "DMSNF_ColonialOffice_AuditBase_ManageAnnexHeader".Translate();
			float manageW = cachedHeaderManageW;
			float manageX = rect.xMax - manageW;
			Rect manageR = new Rect(manageX, row2Y, manageW, row2H);
			TooltipHandler.TipRegion(manageR, "DMSNF_ColonialOffice_AuditBase_ManageAnnex_Tip".Translate());
			if (!portalBlocked && ColonialOfficeUIUtility.DrawTextLink(manageR, manageLabel, ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Tiny))
			{
				OpenColonyScopeManagementDialog();
			}

			Text.Font = pf;
		}

		private void DrawMainNavRow(Rect rect, bool portalBlocked)
		{
			Widgets.DrawBoxSolid(rect, ColonialOfficeUIUtility.SpecBarBg);
			GUI.color = ColonialOfficeUIUtility.SpecDivider;
			Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width);
			Widgets.DrawLineHorizontal(rect.x, rect.yMax - 1f, rect.width);
			GUI.color = Color.white;
			float innerW = rect.width - 2f * MainNavPadX - 5f * MainNavGap;
			float tabW = innerW / 6f;
			EnsureMainNavMetricsCached(innerW, tabW);
			GameFont tabFont = cachedNavTabFont;
			float x = rect.x + MainNavPadX;
			float tabH = rect.height - 8f;
			float yTab = rect.y + 4f;
			for (int i = 0; i < MainNavLabelKeys.Length; i++)
			{
				ColonialOfficeSection sec = (ColonialOfficeSection)i;
				Rect r = new Rect(x, yTab, tabW, tabH);
				bool selected = currentSection == sec;
				string label = MainNavLabelKeys[i].Translate();
				if (portalBlocked)
				{
					ColonialOfficeUIUtility.DrawColoredLabel(r, label, ColonialOfficeUIUtility.SpecDisabledBg, tabFont, TextAnchor.MiddleCenter);
				}
				else if (ColonialOfficeUIUtility.DrawMainNavTab(r, label, selected, "nav_" + sec, 0, null!, tabFont))
				{
					if (sec != currentSection)
					{
						TryPushHistoryBeforeTransition(UrlBarHistoryFrame.FrameAfterNavigateTo(sec, homeSubViewTarget));
						sectionSwitchAnimStartRealtime = Time.realtimeSinceStartup;
						sectionSwitchAnimActive = true;
						currentSection = sec;
						faqModalOpen = false;
						faqClosing = false;
					}
				}

				x += tabW + MainNavGap;
			}
		}

		private static readonly string[] MainNavLabelKeys =
		{
			"DMSNF_ColonialOffice_Nav_Home",
			"DMSNF_ColonialOffice_Nav_QualificationLicense",
			"DMSNF_ColonialOffice_Nav_MaterialAllocation",
			"DMSNF_ColonialOffice_Nav_TaskUndertaking",
			"DMSNF_ColonialOffice_Nav_PeriodicProcurement",
			"DMSNF_ColonialOffice_Nav_FleetSupport"
		};

		private void DrawMainContent(Rect rect)
		{
			Widgets.DrawBoxSolid(rect, ColonialOfficeUIUtility.ColWindowBg);
			float alpha = 1f;
			float yNudge = 0f;
			if (sectionSwitchAnimActive)
			{
				float elapsed = Time.realtimeSinceStartup - sectionSwitchAnimStartRealtime;
				float tLin = Mathf.Clamp01(elapsed / SectionSwitchDuration);
				float eased = tLin * (2f - tLin);
				alpha = Mathf.Lerp(0.3f, 1f, eased);
				yNudge = Mathf.Lerp(6f, 0f, eased);
				if (tLin >= 1f - 1e-5f)
				{
					sectionSwitchAnimActive = false;
				}
			}

			GUI.BeginGroup(rect);
			try
			{
				using var contentAlpha = ColonialOfficeUIUtility.PushContentAlpha(alpha);
				GUI.BeginGroup(new Rect(0f, yNudge, rect.width, rect.height));
				try
				{
					Rect local = new Rect(0f, 0f, rect.width, rect.height);
					if (pages.TryGetValue(currentSection, out IColonialOfficePage? page))
					{
						page.Draw(local, this);
					}
				}
				finally
				{
					GUI.EndGroup();
				}
			}
			finally
			{
				GUI.EndGroup();
			}
		}

		private void RebuildMarqueeText()
		{
			marqueeBuiltText = ColonialOfficeMarqueeText.BuildMarquee(this);
			marqueeTextWidth = -1f;
			marqueeOffset = 0f;
		}

		private void DrawFooterMarquee(Rect rect, bool portalBlocked)
		{
			Widgets.DrawBoxSolid(rect, ColonialOfficeUIUtility.ColWindowBg);
			GUI.color = ColonialOfficeUIUtility.SpecDivider;
			Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width);
			GUI.color = Color.white;
			if (portalBlocked || !DMSNF_ModSettings.ResolveColonialOfficeMarqueeEnabled())
			{
				return;
			}
			if (marqueeBuiltText.NullOrEmpty())
			{
				RebuildMarqueeText();
			}

			string text = marqueeBuiltText;
			GameFont pf = Text.Font;
			TextAnchor pa = Text.Anchor;
			bool prevWordWrap = Text.WordWrap;
			Text.Font = GameFont.Tiny;
			Text.WordWrap = false;
			if (marqueeTextWidth < 0f)
			{
				marqueeTextWidth = Text.CalcSize(text).x;
			}

			float scrollPps = Mouse.IsOver(rect) ? MarqueeScrollPixelsPerSecondHover : MarqueeScrollPixelsPerSecond;
			marqueeOffset += Time.unscaledDeltaTime * scrollPps;
			float gap = rect.width * MarqueeTileGapWidthFactor;
			float period = marqueeTextWidth + gap;
			if (period > 1f)
			{
				marqueeOffset %= period;
			}

			GUI.BeginClip(rect);
			GUI.color = ColonialOfficeUIUtility.SpecMarqueeText;
			Text.Anchor = TextAnchor.MiddleLeft;
			float x = -marqueeOffset;
			float segW = marqueeTextWidth + 40f;
			for (int i = 0; i < MarqueeTileCount; i++)
			{
				Widgets.Label(new Rect(x, 0f, segW, rect.height), text);
				x += marqueeTextWidth + gap;
			}

			GUI.color = Color.white;
			Text.Anchor = pa;
			Text.Font = pf;
			Text.WordWrap = prevWordWrap;
			GUI.EndClip();
		}
	}

	// Owned by a window/page, with a fixed entry limit; no cross-window static state.
	internal sealed class ColonialOfficeTextTruncationCache
	{
		private const int Capacity = 64;
		private readonly Dictionary<(string Text, float Width, GameFont Font,
			(GUIStyle Style, Font FontAsset, int Size, FontStyle FontStyle, bool RichText, int PadH, int PadV, ImagePosition ImagePosition) Metrics), Result> entries =
			new Dictionary<(string, float, GameFont, (GUIStyle, Font, int, FontStyle, bool, int, int, ImagePosition)), Result>();
		private object language = null!;
		private float uiScale;

		internal readonly struct Result
		{
			internal readonly string Label;
			internal readonly float Width;
			internal readonly bool Truncated;

			internal Result(string label, float width, bool truncated)
			{
				Label = label;
				Width = width;
				Truncated = truncated;
			}
		}

		internal Result Get(string text, float maxWidth)
		{
			if (!ReferenceEquals(language, LanguageDatabase.activeLanguage) || uiScale != Prefs.UIScale)
			{
				entries.Clear();
				language = LanguageDatabase.activeLanguage;
				uiScale = Prefs.UIScale;
			}

			GUIStyle style = Text.CurFontStyle;
			var key = (text, maxWidth, Text.Font,
				(style, style.font, style.fontSize, style.fontStyle, style.richText, style.padding.horizontal, style.padding.vertical, style.imagePosition));
			if (entries.TryGetValue(key, out Result result))
			{
				return result;
			}

			result = Measure(text, Mathf.Max(0f, maxWidth));
			if (entries.Count >= Capacity)
			{
				entries.Clear();
			}

			entries.Add(key, result);
			return result;
		}

		private static Result Measure(string text, float maxWidth)
		{
			float width = Text.CalcSize(text).x;
			if (width <= maxWidth)
			{
				return new Result(text, width, false);
			}

			const string ellipsis = "…";
			float ellipsisWidth = Text.CalcSize(ellipsis).x;
			if (ellipsisWidth > maxWidth)
			{
				return new Result(string.Empty, 0f, true);
			}

			// Record whole text elements and balanced markup boundaries on a cache miss only.
			// Keep the descending search: font kerning/markup need not have monotone widths.
			if (TryGetCuts(text, out List<(int End, string Closings)> cuts))
			{
				for (int i = cuts.Count - 1; i >= 0; i--)
				{
					var cut = cuts[i];
					string candidate = text.Substring(0, cut.End) + cut.Closings + ellipsis;
					float candidateWidth = Text.CalcSize(candidate).x;
					if (candidateWidth <= maxWidth)
					{
						return new Result(candidate, candidateWidth, true);
					}
				}
			}

			return new Result(ellipsis, ellipsisWidth, true);
		}

		private static bool TryGetCuts(string text, out List<(int End, string Closings)> cuts)
		{
			cuts = new List<(int, string)>();
			int[] elements = StringInfo.ParseCombiningCharacters(text);
			var openTags = new List<string>();
			string closings = string.Empty;
			for (int i = 0; i < elements.Length;)
			{
				int start = elements[i];
				if (text[start] == '<' && TryReadTag(text, start, out int end, out string tag, out bool closing, out bool standalone))
				{
					if (closing)
					{
						if (openTags.Count == 0 || !string.Equals(openTags[openTags.Count - 1], tag, StringComparison.OrdinalIgnoreCase))
						{
							return false;
						}

						openTags.RemoveAt(openTags.Count - 1);
					}
					else if (!standalone)
					{
						openTags.Add(tag);
					}

					var suffix = new StringBuilder();
					for (int j = openTags.Count - 1; j >= 0; j--)
					{
						suffix.Append("</").Append(openTags[j]).Append('>');
					}

					closings = suffix.ToString();
					while (i < elements.Length && elements[i] <= end)
					{
						i++;
					}
				}
				else
				{
					int endOfElement = i + 1 < elements.Length ? elements[i + 1] : text.Length;
					cuts.Add((endOfElement, closings));
					i++;
				}
			}

			// Malformed markup is never shortened into another malformed rich-text string.
			return openTags.Count == 0;
		}

		private static bool TryReadTag(string text, int start, out int end, out string tag, out bool closing, out bool standalone)
		{
			end = -1;
			tag = string.Empty;
			closing = start + 1 < text.Length && text[start + 1] == '/';
			standalone = false;
			int nameStart = start + (closing ? 2 : 1);
			int p = nameStart;
			while (p < text.Length && char.IsLetterOrDigit(text[p]))
			{
				p++;
			}

			if (p == nameStart || p >= text.Length || !(text[p] == '>' || text[p] == '=' || text[p] == '/' || char.IsWhiteSpace(text[p])))
			{
				return false;
			}

			tag = text.Substring(nameStart, p - nameStart);
			char quote = '\0';
			for (; p < text.Length; p++)
			{
				char c = text[p];
				if (quote != '\0')
				{
					if (c == quote)
					{
						quote = '\0';
					}
				}
				else if (c == '\'' || c == '"')
				{
					quote = c;
				}
				else if (c == '>')
				{
					end = p;
					standalone = text[p - 1] == '/' || string.Equals(tag, "quad", StringComparison.OrdinalIgnoreCase)
						|| string.Equals(tag, "br", StringComparison.OrdinalIgnoreCase);
					return true;
				}
			}

			return false;
		}
	}
}
