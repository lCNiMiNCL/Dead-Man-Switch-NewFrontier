using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class CommsTargetsFilter
	{
		private const string VefHireableType = "VEF.Planet.Hireable";
		private const string VefContractTrackerType = "VEF.Planet.HiringContractTracker";

		// 反射缓存：类型与字段解析一次，避免通讯列表每次刷新对每个目标重复 GetField。
		private static readonly Type ContractTrackerType = AccessTools.TypeByName(VefContractTrackerType);
		private static readonly FieldInfo ContractTrackerFactionField = AccessTools.Field(ContractTrackerType, "factionDef");
		private static readonly FieldInfo ContractTrackerHireableField = AccessTools.Field(ContractTrackerType, "hireable");

		internal static IEnumerable<ICommunicable> FilterForDmsArmyHireDuplicates(IEnumerable<ICommunicable> source)
		{
			if (source == null)
			{
				yield break;
			}

			foreach (ICommunicable comm in source)
			{
				if (ShouldRemoveFromCommsList(comm))
				{
					continue;
				}

				yield return comm;
			}
		}

		private static bool ShouldRemoveFromCommsList(ICommunicable comm)
		{
			if (comm == null)
			{
				return false;
			}

			Type t = comm.GetType();
			string? full = t.FullName;
			if (full == VefHireableType && HireableContainsDefName(comm, DMSArmyFactionUtil.DmsArmyDefName))
			{
				return true;
			}

			if (full == VefContractTrackerType && ContractTrackerIsForDefName(comm, DMSArmyFactionUtil.DmsArmyDefName))
			{
				return true;
			}

			return false;
		}

		private static bool HireableContainsDefName(object hireable, string defName)
		{
			if (!(hireable is IEnumerable enumerable))
			{
				return false;
			}

			foreach (object item in enumerable)
			{
				if (item is Def def && def.defName == defName)
				{
					return true;
				}
			}

			return false;
		}

		private static bool ContractTrackerIsForDefName(object tracker, string defName)
		{
			// 类型/字段解析失败（如 VEF 未安装或字段改名）时保持「不过滤」语义。
			if (ContractTrackerType == null || ContractTrackerFactionField == null || ContractTrackerHireableField == null)
			{
				return false;
			}

			if (ContractTrackerFactionField.GetValue(tracker) is Def def && def.defName == defName)
			{
				return true;
			}

			object? hireable = ContractTrackerHireableField.GetValue(tracker);
			if (hireable != null && HireableContainsDefName(hireable, defName))
			{
				return true;
			}

			return false;
		}
	}
}
