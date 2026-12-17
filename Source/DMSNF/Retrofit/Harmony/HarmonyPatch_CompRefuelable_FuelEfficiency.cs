using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DMS.NF.Retrofit.Harmony
{
    /// <summary>
    /// 按已安装的 Retrofit 改装，降低一切带 CompRefuelable 建筑的燃料消耗。
    /// 特别是 DMSNF_Retro_HeatFuel_CombustionChamber（燃烧优化系统）。
    /// <para>性能：只对“改装白名单里包含燃料效率 Retrofit”的 ThingDef 进入重路径；
    /// 缓存集合与倍率在启动阶段构建一次，不在每 Tick 的 ConsumeFuel 路径扫描 DefDatabase。</para>
    /// </summary>
    [HarmonyPatch(typeof(CompRefuelable))]
    public static class Patch_CompRefuelable_FuelEfficiency
    {
        private const float DefaultFuelConsumptionFactor = 0.6f;

        // 对应 XML 中定义的燃烧优化系统 RetrofitDef
        private static RetrofitDef fuelEffRetrofitDef = null!;

        // 可能安装“燃烧优化系统”的 ThingDef 集合：显式白名单包含该 Retrofit，或使用 allowAnyRetrofit 的第三方台。
        private static HashSet<ThingDef> fuelEfficiencyDefs = new HashSet<ThingDef>();

        private static float fuelConsumptionFactor = DefaultFuelConsumptionFactor;

        private static bool cachesInitialized;

        /// <summary>
        /// 启动阶段构建缓存；由 HarmonyPatches_Retrofit 的 StaticConstructorOnStartup 路径调用，
        /// 避免首次耗油时扫描 DefDatabase 造成帧抖动。热路径也有一次 lowercase 兜底。
        /// </summary>
        public static void EnsureCaches()
        {
            if (cachesInitialized)
                return;

            cachesInitialized = true;

            fuelEffRetrofitDef = DefDatabase<RetrofitDef>.GetNamedSilentFail("DMSNF_Retro_HeatFuel_CombustionChamber");
            if (fuelEffRetrofitDef == null)
                return;

            var ext = fuelEffRetrofitDef.GetModExtension<ModExtension_FuelEfficiency>();
            if (ext != null && ext.fuelConsumptionFactor > 0f && ext.fuelConsumptionFactor <= 1f)
            {
                fuelConsumptionFactor = ext.fuelConsumptionFactor;
            }

            var set = new HashSet<ThingDef>();
            List<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < allDefs.Count; i++)
            {
                ThingDef def = allDefs[i];
                if (def?.comps == null)
                    continue;

                for (int j = 0; j < def.comps.Count; j++)
                {
                    if (!(def.comps[j] is CompProperties_Retrofittable props))
                        continue;

                    if (props.allowAnyRetrofit
                        || (props.retrofits != null && props.retrofits.Contains(fuelEffRetrofitDef)))
                    {
                        set.Add(def);
                    }

                    break;
                }
            }

            fuelEfficiencyDefs = set;
        }

        private static bool IsFuelEfficiencyCandidateDef(ThingDef def)
        {
            return def != null && fuelEfficiencyDefs.Contains(def);
        }

        [HarmonyPatch("ConsumeFuel")]
        [HarmonyPrefix]
        public static void Prefix(CompRefuelable __instance, ref float amount)
        {
            if (!cachesInitialized)
                EnsureCaches();

            if (fuelEffRetrofitDef == null || amount <= 0f)
            {
                return;
            }

            if (!(__instance.parent is ThingWithComps parent))
            {
                return;
            }

            // 只有改装白名单里包含燃料效率 Retrofit 的 Def 才需要继续检查组件。
            if (!IsFuelEfficiencyCandidateDef(parent.def))
            {
                return;
            }

            // DMS.NF.Retrofit 的可改装组件
            var retrofitComp = parent.GetComp<CompRetrofittable>();
            if (retrofitComp == null)
            {
                return;
            }

            // 仅当该建筑安装了“燃烧优化系统”时，才降低燃料消耗
            if (!retrofitComp.HasRetrofit(fuelEffRetrofitDef))
            {
                return;
            }

            amount *= fuelConsumptionFactor;
        }
    }
}
