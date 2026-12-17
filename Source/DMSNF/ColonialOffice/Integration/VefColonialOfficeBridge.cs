using System;
using System.Collections;
using System.Reflection;
using RimWorld.Planet;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class VefColonialOfficeBridge
	{
		private const string VefPackageId = "oskarpotocki.vanillafactionsexpanded.core";
		private const string HireableInitType = "VEF.Planet.HireableSystemStaticInitialization";
		private const string DialogHireType = "VEF.Planet.Dialog_Hire";
		private const string DialogContractType = "VEF.Planet.Dialog_ContractInfo";
		private const string HireableType = "VEF.Planet.Hireable";
		private const string HiringContractTrackerType = "VEF.Planet.HiringContractTracker";

		internal static bool IsVefCoreActive()
		{
			return ModsConfig.IsActive(VefPackageId);
		}

		/// <summary>雇佣入口反射与 DMS_Army Hireable 均可用。</summary>
		internal static bool IsHireServiceAvailable()
		{
			if (!IsVefCoreActive())
			{
				return false;
			}

			if (GenTypes.GetTypeInAnyAssembly(DialogHireType) == null)
			{
				return false;
			}

			return TryFindDmsArmyHireable(out _);
		}

		/// <summary>合同管理入口反射可用（不要求已有在雇单位）。</summary>
		internal static bool IsManageContractsServiceAvailable()
		{
			if (!IsVefCoreActive())
			{
				return false;
			}

			return GenTypes.GetTypeInAnyAssembly(DialogContractType) != null
				&& GenTypes.GetTypeInAnyAssembly(HiringContractTrackerType) != null;
		}

		internal static bool TryFindDmsArmyHireable(out object hireable)
		{
			hireable = null!;
			if (!IsVefCoreActive())
			{
				return false;
			}

			Type initType = GenTypes.GetTypeInAnyAssembly(HireableInitType);
			if (initType == null)
			{
				return false;
			}

			FieldInfo? hireablesField = initType.GetField("Hireables", BindingFlags.Public | BindingFlags.Static);
			if (!(hireablesField?.GetValue(null) is IList list))
			{
				return false;
			}

			for (int i = 0; i < list.Count; i++)
			{
				object? h = list[i];
				if (h == null || h.GetType().FullName != HireableType)
				{
					continue;
				}

				if (h is IEnumerable enumerable)
				{
					foreach (object item in enumerable)
					{
						if (item is Def def && def.defName == DMSArmyFactionUtil.DmsArmyDefName)
						{
							hireable = h;
							return true;
						}
					}
				}
			}

			return false;
		}

		internal static bool TryOpenDialogHire(Pawn negotiator)
		{
			if (!TryFindDmsArmyHireable(out object hireable))
			{
				return false;
			}

			Type dialogType = GenTypes.GetTypeInAnyAssembly(DialogHireType);
			if (dialogType == null)
			{
				return false;
			}

			try
			{
				object? window = Activator.CreateInstance(dialogType, negotiator, hireable);
				if (window is Window w)
				{
					Find.WindowStack.Add(w);
					return true;
				}
			}
			catch (Exception ex)
			{
				Log.Warning("[DMSNF] ColonialOffice: failed to open VEF Dialog_Hire via reflection: " + ex);
			}

			return false;
		}

		internal static bool TryOpenDialogContractInfo()
		{
			Type trackerType = GenTypes.GetTypeInAnyAssembly(HiringContractTrackerType);
			if (trackerType == null || Find.World == null)
			{
				return false;
			}

			WorldComponent tracker = Find.World.GetComponent(trackerType);
			if (tracker == null)
			{
				return false;
			}

			FieldInfo? pawnsField = trackerType.GetField("pawns", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (pawnsField?.GetValue(tracker) is IList pawns && pawns.Count == 0)
			{
				return false;
			}

			Type dialogType = GenTypes.GetTypeInAnyAssembly(DialogContractType);
			if (dialogType == null)
			{
				return false;
			}

			try
			{
				object? window = Activator.CreateInstance(dialogType, tracker);
				if (window is Window w)
				{
					Find.WindowStack.Add(w);
					return true;
				}
			}
			catch (Exception ex)
			{
				Log.Warning("[DMSNF] ColonialOffice: failed to open VEF Dialog_ContractInfo via reflection: " + ex);
			}

			return false;
		}

		internal static bool HasActiveHiredPawns()
		{
			Type trackerType = GenTypes.GetTypeInAnyAssembly(HiringContractTrackerType);
			if (trackerType == null || Find.World == null)
			{
				return false;
			}

			WorldComponent tracker = Find.World.GetComponent(trackerType);
			if (tracker == null)
			{
				return false;
			}

			FieldInfo? pawnsField = trackerType.GetField("pawns", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (pawnsField?.GetValue(tracker) is IList pawns)
			{
				return pawns.Count > 0;
			}

			return false;
		}
	}
}
