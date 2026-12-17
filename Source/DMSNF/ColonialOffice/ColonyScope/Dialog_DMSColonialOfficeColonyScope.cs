using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 勾选纳入评定范围的附属定居点（口袋图/地下室等）。主要定居点在顶栏「变更申报」处变更申报。
	/// </summary>
	internal sealed class Dialog_DMSColonialOfficeColonyScope : Window
	{
		private readonly Dialog_DMSColonialOffice host;

		private Vector2 scrollPos;

		private readonly List<Map> annexCandidates = new List<Map>();
		private readonly List<Map> candidateMapsSnapshot = new List<Map>();
		private readonly List<int> annexIdsSnapshot = new List<int>();
		private Game candidateGame = null!;
		private Map candidatePrimary = null!;
		private int candidatePrimaryId = -1;
		private float nextCandidateRefreshTime;

		private const float CandidateRefreshInterval = 0.5f;

		private const float RowH = 28f;

		private const float Pad = 12f;

		public Dialog_DMSColonialOfficeColonyScope(Dialog_DMSColonialOffice host)
			: base(null)
		{
			this.host = host;
			doCloseX = true;
			forcePause = true;
			absorbInputAroundWindow = true;
			closeOnClickedOutside = true;
			RefreshCandidates();
		}

		public override Vector2 InitialSize => new Vector2(480f, 520f);

		private void RefreshCandidates()
		{
			host?.RefreshPlayerHomeMapsCache();
			Map primary = host?.PrimarySettlementMap!;
			ColonialOfficeColonyScopeUtility.CollectAnnexCandidates(primary!, annexCandidates);
			candidateGame = Current.Game;
			candidatePrimary = primary;
			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			candidatePrimaryId = scope?.PrimaryAuditMapUniqueId ?? -1;
			candidateMapsSnapshot.Clear();
			if (Find.Maps != null)
			{
				candidateMapsSnapshot.AddRange(Find.Maps);
			}

			annexIdsSnapshot.Clear();
			if (scope != null)
			{
				annexIdsSnapshot.AddRange(scope.AnnexMapUniqueIds);
			}

			nextCandidateRefreshTime = Time.realtimeSinceStartup + CandidateRefreshInterval;
		}

		private void EnsureCandidatesFresh()
		{
			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			// Map/selection changes refresh immediately; presence, ownership and labels are
			// polled in real time because this window pauses game ticks.
			if (candidateGame != Current.Game
				|| candidatePrimary != host?.PrimarySettlementMap
				|| candidatePrimaryId != (scope?.PrimaryAuditMapUniqueId ?? -1)
				|| !MatchesSnapshot(Find.Maps, candidateMapsSnapshot)
				|| !MatchesSnapshot(scope?.AnnexMapUniqueIds!, annexIdsSnapshot)
				|| Time.realtimeSinceStartup >= nextCandidateRefreshTime)
			{
				RefreshCandidates();
			}
		}

		private static bool MatchesSnapshot<T>(IReadOnlyList<T> current, List<T> snapshot)
		{
			if ((current?.Count ?? 0) != snapshot.Count)
			{
				return false;
			}

			for (int i = 0; i < snapshot.Count; i++)
			{
				if (!EqualityComparer<T>.Default.Equals(current![i], snapshot[i]))
				{
					return false;
				}
			}

			return true;
		}

		public override void DoWindowContents(Rect inRect)
		{
			GameFont saved = Text.Font;
			Rect inner = inRect.ContractedBy(Pad);
			Text.Font = GameFont.Medium;
			string title = "DMSNF_ColonialOffice_AnnexMaps_Title".Translate();
			float titleH = Text.CalcHeight(title, inner.width);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, inner.y, inner.width, titleH), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			float y = inner.y + titleH + 8f;
			Text.Font = GameFont.Tiny;
			string hint = "DMSNF_ColonialOffice_AnnexMaps_Hint".Translate();
			float hintH = Text.CalcHeight(hint, inner.width);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, hintH), hint, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += hintH + 10f;
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, 18f), "DMSNF_ColonialOffice_AnnexMaps_ListHeader".Translate(), ColonialOfficeUIUtility.SpecDivider, GameFont.Tiny, TextAnchor.MiddleLeft);
			y += 22f;
			float scrollTop = y;
			Rect scrollOuter = new Rect(inner.x, scrollTop, inner.width, inner.yMax - scrollTop);
			EnsureCandidatesFresh();
			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			float contentH = Mathf.Max(80f, annexCandidates.Count * (RowH + 4f) + 8f);
			Rect view = new Rect(0f, 0f, scrollOuter.width - 16f, contentH);
			float cy = 4f;
			Widgets.BeginScrollView(scrollOuter, ref scrollPos, view);
			if (annexCandidates.Count == 0)
			{
				Text.Font = GameFont.Small;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(4f, cy, view.width - 8f, 40f), "DMSNF_ColonialOffice_AnnexMaps_Empty".Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.UpperLeft);
			}
			else if (scope == null)
			{
				Text.Font = GameFont.Small;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(4f, cy, view.width - 8f, 40f), "DMSNF_ColonialOffice_Qualification_NoGameState".Translate(), ColonialOfficeUIUtility.SpecAmber, GameFont.Small, TextAnchor.UpperLeft);
			}
			else
			{
				for (int i = 0; i < annexCandidates.Count; i++)
				{
					Map map = annexCandidates[i];
					Rect row = new Rect(0f, cy, view.width, RowH);
					bool on = scope.IsAnnexIncluded(map.uniqueID);
					Widgets.DrawHighlightIfMouseover(row);
					Widgets.Checkbox(new Vector2(row.x + 4f, row.y + (RowH - 24f) * 0.5f), ref on, 24f, false, true, null, null);
					if (on != scope.IsAnnexIncluded(map.uniqueID))
					{
						scope.SetAnnexIncluded(map.uniqueID, on);
					}

					string lbl = ColonialOfficeColonyScopeUtility.MapScopeLabel(map);
					if (ColonialOfficeColonyScopeUtility.IsPocketStyleMap(map))
					{
						lbl += " (" + "DMSNF_ColonialOffice_AnnexMaps_PocketTag".Translate() + ")";
					}

					Text.Font = GameFont.Small;
					ColonialOfficeUIUtility.DrawColoredLabel(new Rect(row.x + 34f, row.y, row.width - 38f, RowH), lbl, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.MiddleLeft);
					cy += RowH + 4f;
				}
			}

			Widgets.EndScrollView();
			Text.Font = saved;
		}
	}
}
