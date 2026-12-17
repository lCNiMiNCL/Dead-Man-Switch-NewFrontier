using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.QuestGen;
using Verse;
using Label = System.Reflection.Emit.Label;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// Biotech <c>PollutionDump</c>：原版 <see cref="QuestNode_Root_PollutionDump"/> 在 <c>TestRunInt</c>/<c>RunInt</c> 中通过私有 <c>FindAsker()</c> 选取友好高科人类派系领袖；
	/// 殖民办公室要求委托人恒为 <c>DMS_Army</c> 领袖，故将两处对 <c>FindAsker</c> 的调用替换为 <see cref="ResolveDmsArmyLeaderOrNull"/>。
	/// <c>FindAsker</c> 为<strong>实例方法</strong>时 IL 为 <c>ldarg.0</c> + <c>callvirt</c>/<c>call</c>；仅替换 call 而不省略 <c>this</c> 会导致栈失衡与 <c>InvalidProgramException</c>。
	/// </summary>
	internal static class HarmonyPatch_QuestNode_Root_PollutionDump_ForceDmsAsker
	{
		private static readonly MethodInfo VanillaFindAsker = AccessTools.DeclaredMethod(typeof(QuestNode_Root_PollutionDump), "FindAsker");

		private static readonly MethodInfo Replacement = AccessTools.DeclaredMethod(typeof(HarmonyPatch_QuestNode_Root_PollutionDump_ForceDmsAsker), nameof(ResolveDmsArmyLeaderOrNull));

		public static Pawn ResolveDmsArmyLeaderOrNull()
		{
			return ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out Pawn p, out _) ? p : null!;
		}

		private static IEnumerable<CodeInstruction> ReplaceFindAskerCalls(IEnumerable<CodeInstruction> instructions)
		{
			if (VanillaFindAsker == null || Replacement == null)
			{
				foreach (CodeInstruction ci in instructions)
				{
					yield return ci;
				}

				yield break;
			}

			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			int n = list.Count;
			bool[] omit = new bool[n];
			for (int i = 0; i < n; i++)
			{
				CodeInstruction ci = list[i];
				if ((ci.opcode != OpCodes.Call && ci.opcode != OpCodes.Callvirt) || !Equals(ci.operand, VanillaFindAsker))
				{
					continue;
				}

				ci.opcode = OpCodes.Call;
				ci.operand = Replacement;
				if (!VanillaFindAsker.IsStatic && i > 0 && list[i - 1].opcode == OpCodes.Ldarg_0)
				{
					MoveJumpLabelsOnto(list[i - 1], ci);
					omit[i - 1] = true;
				}
			}

			for (int i = 0; i < n; i++)
			{
				if (!omit[i])
				{
					yield return list[i];
				}
			}
		}

		private static void MoveJumpLabelsOnto(CodeInstruction fromLdThis, CodeInstruction ontoCall)
		{
			if (fromLdThis?.labels == null || fromLdThis.labels.Count == 0)
			{
				return;
			}

			if (ontoCall.labels == null)
			{
				ontoCall.labels = new List<Label>();
			}

			ontoCall.labels.AddRange(fromLdThis.labels);
			fromLdThis.labels.Clear();
		}

		[HarmonyPatch(typeof(QuestNode_Root_PollutionDump), "TestRunInt")]
		public static class Patch_TestRunInt
		{
			[HarmonyPrepare]
			private static bool Prepare()
			{
				return VanillaFindAsker != null && Replacement != null && DefDatabase<QuestScriptDef>.GetNamedSilentFail("PollutionDump") != null;
			}

			[HarmonyTranspiler]
			private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
			{
				return ReplaceFindAskerCalls(instructions);
			}
		}

		[HarmonyPatch(typeof(QuestNode_Root_PollutionDump), "RunInt")]
		public static class Patch_RunInt
		{
			[HarmonyPrepare]
			private static bool Prepare()
			{
				return VanillaFindAsker != null && Replacement != null && DefDatabase<QuestScriptDef>.GetNamedSilentFail("PollutionDump") != null;
			}

			[HarmonyTranspiler]
			private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
			{
				return ReplaceFindAskerCalls(instructions);
			}
		}
	}
}
