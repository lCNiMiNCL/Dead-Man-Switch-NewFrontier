using System;
using HarmonyLib;
using RimWorld;
using RimWorld.QuestGen;
using Verse;
using QuestGenerator = RimWorld.QuestGen.QuestGen;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 仅办公室 Slate 标记的污染倾倒任务使用 DMS 委托人；自然任务保留原版选择逻辑。
	/// 探测与生成上下文由 Harmony Finalizer 在正常返回或异常时恢复，支持嵌套调用。
	/// </summary>
	internal static class HarmonyPatch_QuestNode_Root_PollutionDump_ForceDmsAsker
	{
		[ThreadStatic]
		private static QuestNode_Root_PollutionDump? officeNode;

		private struct ContextState
		{
			internal bool Entered;
			internal QuestNode_Root_PollutionDump? PreviousNode;
		}

		private static void EnterContext(QuestNode_Root_PollutionDump node, Slate slate, out ContextState state)
		{
			state = new ContextState { Entered = true, PreviousNode = officeNode };
			officeNode = ColonialOfficeArmyOfferedVanillaQuestSpawn.IsOfficePollutionDumpSlate(slate) ? node : null;
		}

		private static void RestoreContext(ContextState state)
		{
			// Finalizer 相当于 finally；若本 Prefix 被其他补丁跳过，不覆盖外层上下文。
			if (state.Entered)
			{
				officeNode = state.PreviousNode;
			}
		}

		[HarmonyPatch(typeof(QuestNode_Root_PollutionDump), "TestRunInt")]
		public static class Patch_TestRunInt
		{
			[HarmonyPrefix]
			private static void Prefix(QuestNode_Root_PollutionDump __instance, Slate slate, out ContextState __state)
			{
				EnterContext(__instance, slate, out __state);
			}

			[HarmonyFinalizer]
			private static void Finalizer(ContextState __state)
			{
				RestoreContext(__state);
			}
		}

		[HarmonyPatch(typeof(QuestNode_Root_PollutionDump), "RunInt")]
		public static class Patch_RunInt
		{
			[HarmonyPrefix]
			private static void Prefix(QuestNode_Root_PollutionDump __instance, out ContextState __state)
			{
				EnterContext(__instance, QuestGenerator.slate, out __state);
			}

			[HarmonyFinalizer]
			private static void Finalizer(ContextState __state)
			{
				RestoreContext(__state);
			}
		}

		[HarmonyPatch(typeof(QuestNode_Root_PollutionDump), "FindAsker")]
		public static class Patch_FindAsker
		{
			[HarmonyPrefix]
			private static bool Prefix(QuestNode_Root_PollutionDump __instance, ref Pawn __result)
			{
				if (!ReferenceEquals(officeNode, __instance))
				{
					return true;
				}

				__result = ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderForPollutionDump(out Pawn asker) ? asker : null!;
				return false;
			}
		}

		// 原版 CanRun 缓存仅区分 tick/points；办公室探测不得读写自然任务的缓存。
		[HarmonyPatch(typeof(QuestScriptDef), nameof(QuestScriptDef.CanRun), new Type[] { typeof(Slate), typeof(IIncidentTarget) })]
		public static class Patch_CanRun
		{
			private struct CacheState
			{
				internal bool Entered;
				internal int Tick;
				internal int Points;
				internal bool Result;
			}

			[HarmonyPrefix]
			private static void Prefix(QuestScriptDef __instance, Slate slate, ref int ___lastCheckCanRunTick,
				int ___lastCheckCanRunPoints, bool ___lastCanRunResult, out CacheState __state)
			{
				__state = default;
				if (__instance.defName != ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefPollutionDump
					|| !ColonialOfficeArmyOfferedVanillaQuestSpawn.IsOfficePollutionDumpSlate(slate))
				{
					return;
				}

				__state = new CacheState
				{
					Entered = true,
					Tick = ___lastCheckCanRunTick,
					Points = ___lastCheckCanRunPoints,
					Result = ___lastCanRunResult
				};
				___lastCheckCanRunTick = int.MinValue;
			}

			[HarmonyFinalizer]
			private static void Finalizer(CacheState __state, ref int ___lastCheckCanRunTick,
				ref int ___lastCheckCanRunPoints, ref bool ___lastCanRunResult)
			{
				if (__state.Entered)
				{
					___lastCheckCanRunTick = __state.Tick;
					___lastCheckCanRunPoints = __state.Points;
					___lastCanRunResult = __state.Result;
				}
			}
		}

		[HarmonyPatch(typeof(QuestGenerator), nameof(QuestGenerator.Generate), new Type[] { typeof(QuestScriptDef), typeof(Slate) })]
		public static class Patch_Generate
		{
			[HarmonyPrefix]
			private static bool Prefix(QuestScriptDef root, Slate initialVars, ref Quest __result)
			{
				if (root == null || root.defName != ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefPollutionDump
					|| !ColonialOfficeArmyOfferedVanillaQuestSpawn.IsOfficePollutionDumpSlate(initialVars)
					|| ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderForPollutionDump(out _))
				{
					return true;
				}

				__result = null!;
				return false;
			}
		}
	}
}
