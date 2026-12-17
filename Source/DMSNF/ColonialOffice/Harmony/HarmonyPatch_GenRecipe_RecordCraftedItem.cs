using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice.Harmony
{
	/// <summary>
	/// Postfix on GenRecipe.PostProcessProduct：每次配方完成时记录制作数（用于 CPCB 资质评定条件）。
	/// 按产物实际堆叠/件数记录（一次配方产多件时，如原版批量医药 x4、CE 弹药/手榴弹一次多件，均按件数累计）。
	/// </summary>
	// 注意：原版 GenRecipe.PostProcessProduct 为 private static 方法，Harmony 需字符串 patch
	//（nameof 无法引用 private 成员，csc 实测报 CS0122 不可访问）。
	[HarmonyPatch(typeof(GenRecipe), "PostProcessProduct")]
	public static class HarmonyPatch_GenRecipe_RecordCraftedItem
	{
		private static void Postfix(Thing product, Pawn worker)
		{
			Faction playerFaction = Faction.OfPlayer;
			if (playerFaction == null || worker?.Faction != playerFaction)
			{
				return;
			}

			if (product?.def == null)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeCraftingHistory history =
				GameComponent_DMSNFColonialOfficeCraftingHistory.TryGet();
			if (history == null)
			{
				return;
			}

			string defName = product.def.defName;
			QualityCategory? quality = null;
			if (product.TryGetQuality(out QualityCategory qc))
			{
				quality = qc;
			}

			int count = Mathf.Max(1, product.stackCount);
			history.RecordCrafted(defName, quality, count);
		}
	}
}
