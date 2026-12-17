using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal enum CommissionKind
	{
		Document,
		BanditCamp,
		/// <summary>旧存档可能残留；加载时剔除。</summary>
		Promotion,
		RoyalArmyOffered,
		/// <summary>Biotech：<c>PollutionDump</c>（有毒垃圾包空投）。</summary>
		PollutionDump
	}

	/// <summary>
	/// 委托板单条记录：可序列化参数；任务 Slate 在发布时由 <see cref="CommissionBoard"/> 重建。
	/// 列表与详情文案统一为 <see cref="CommissionEntryDisplayKeys"/>（按 <c>QuestScriptDef.defName</c> 分 Key，与文书/匪营相同）。
	/// </summary>
	internal sealed class CommissionEntry : IExposable
	{
		internal int UniqueId;

		internal string ScriptDefName = null!;

		internal CommissionKind Kind;

		internal float ThreatPoints;

		internal int Seed;

		/// <summary>刷新时的完整星球格（含层）；无则 Invalid。</summary>
		internal PlanetTile MapTile = PlanetTile.Invalid;

		/// <summary>探测所用地图的唯一 ID；旧记录缺失时保持 -1，不凭旧 tile 推断地图。</summary>
		internal int MapUniqueId = -1;

		internal Pawn PromotionTitleHolder = null!;

		public void ExposeData()
		{
			Scribe_Values.Look(ref UniqueId, "uid", 0);
			Scribe_Values.Look(ref ScriptDefName!, "script", null);
			Scribe_Values.Look(ref Kind, "kind", CommissionKind.Document);
			Scribe_Values.Look(ref ThreatPoints, "pts", 0f);
			Scribe_Values.Look(ref Seed, "seed", 0);
			Scribe_Values.Look(ref MapTile, "tile", PlanetTile.Invalid);
			Scribe_Values.Look(ref MapUniqueId, "mapUniqueId", -1);
			Scribe_References.Look(ref PromotionTitleHolder, "promoPawn");
		}

		internal int StableDraftHash()
		{
			return Gen.HashCombineInt(Seed, Gen.HashCombineInt(UniqueId, Mathf.RoundToInt(ThreatPoints)));
		}

		internal string DraftOrderHex6()
		{
			int h = StableDraftHash();
			return (h & 0xFFFFFF).ToString("X6");
		}

		internal static string KeyedRowTitle(string defName)
		{
			return CommissionEntryDisplayKeys.RowTitle(defName).Translate().Resolve();
		}

		internal static string KeyedRowType(string defName)
		{
			return CommissionEntryDisplayKeys.RowType(defName).Translate().Resolve();
		}

		internal static string KeyedRowDifficulty(string defName, float points)
		{
			return CommissionEntryDisplayKeys.RowDifficulty(defName).Translate(points.ToString("F0")).Resolve();
		}

		internal static string KeyedSummaryBody(string defName, float points)
		{
			return CommissionEntryDisplayKeys.SummaryBody(defName).Translate(points.ToString("F0")).Resolve();
		}

		internal static string KeyedEstReward(string defName, float points)
		{
			return CommissionEntryDisplayKeys.EstReward(defName).Translate(points.ToString("F0")).Resolve();
		}
	}
}
