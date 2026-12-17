using HarmonyLib;
using RimWorld;
using Verse;
using System.Linq;
using System.Reflection;

namespace DMSNF
{
    [StaticConstructorOnStartup]
    public static class AutoMiner
    {
        private const string HarmonyId = "DMSNF.AutoMiner";

        static AutoMiner()
        {
            // 全程序集唯一 PatchAll 入口：勿在其它 StaticConstructorOnStartup 中再对 ExecutingAssembly PatchAll，否则 Transpiler 会重复叠加（InvalidProgramException）。
            var harmony = new Harmony(HarmonyId);
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            var method = AccessTools.Method(typeof(CompDeepDrill), nameof(CompDeepDrill.CanDrillNow));
            var info = Harmony.GetPatchInfo(method);
            if (info?.Postfixes == null ||
                !info.Postfixes.Any(p => p.owner == HarmonyId))
            {
                Log.Warning(
                    "[DMSNF] CompDeepDrill.CanDrillNow postfix not found; possible Harmony patch conflict; AutoMiner fuel checks may be wrong.");
            }
        }
    }

    [HarmonyPatch(typeof(CompDeepDrill), nameof(CompDeepDrill.CanDrillNow))]
    public static class Patch_CompDeepDrill_CanDrillNow
    {
        public static void Postfix(ref bool __result, CompDeepDrill __instance)
        {
            if (!__result) return;

            CompAutoMiner autoMiner = __instance.parent.GetComp<CompAutoMiner>();
            if (autoMiner == null) return;

            CompRefuelable fuel = __instance.parent.GetComp<CompRefuelable>();
            if (fuel != null && !fuel.HasFuel)
            {
                __result = false;
                return;
            }

            CompPowerBuffer buffer = __instance.parent.GetComp<CompPowerBuffer>();
            if (buffer != null && !buffer.AllowWork)
                __result = false;
        }
    }
}
