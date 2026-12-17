using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.MechCharger
{
    [StaticConstructorOnStartup]
    public static class HarmonyPatches_MechCharger
    {
        private const string HarmonyId = "DMSNF.MechCharger";
        private const float VanillaChargePerTick = 0.00083333335f;
        private const float FloatEpsilon = 1E-06f;

        internal static readonly AccessTools.FieldRef<Building_MechCharger, float> WasteProducedRef = null!;

        // 原版 Tick 执行前的充电状态记录（Prefix 写入、Postfix 读取），用于实测本 tick 的原版充电增量。
        // 游戏 Tick 在主线程同步执行，Prefix→原方法→Postfix 无交错，单实例静态字段安全。
        private static Building_MechCharger lastPrefixedCharger = null!;

        private static Pawn lastPrefixedMech = null!;

        private static float lastEnergyBefore = float.NaN;

        static HarmonyPatches_MechCharger()
        {
            var harmony = new Harmony(HarmonyId);
            var tickMethod = AccessTools.Method(typeof(Building_MechCharger), "Tick");
            if (tickMethod != null)
            {
                harmony.Patch(tickMethod,
                    prefix: new HarmonyMethod(typeof(HarmonyPatches_MechCharger), nameof(TickPrefix)),
                    postfix: new HarmonyMethod(typeof(HarmonyPatches_MechCharger), nameof(TickPostfix)));
            }
            else
            {
                Log.Warning("[DMSNF] MechCharger tuning: failed to resolve Building_MechCharger.Tick; charge tuning patch skipped.");
            }

            var canChargeMethod = AccessTools.Method(typeof(Building_MechCharger), "CanPawnChargeCurrently");
            if (canChargeMethod != null)
            {
                harmony.Patch(canChargeMethod, postfix: new HarmonyMethod(typeof(HarmonyPatches_MechCharger), nameof(CanPawnChargeCurrentlyPostfix)));
            }
            else
            {
                Log.Warning("[DMSNF] MechCharger tuning: failed to resolve Building_MechCharger.CanPawnChargeCurrently; power buffer gate patch skipped.");
            }

            try
            {
                WasteProducedRef = AccessTools.FieldRefAccess<Building_MechCharger, float>("wasteProduced");
            }
            catch
            {
                WasteProducedRef = null!;
                Log.Warning("[DMSNF] MechCharger tuning: failed to bind wasteProduced field; waste scaling disabled.");
            }
        }

        /// <summary>
        /// 记录原版 Tick 执行前的充电状态，供 <see cref="TickPostfix"/> 计算实测电量增量。
        /// </summary>
        public static void TickPrefix(Building_MechCharger __instance)
        {
            lastPrefixedCharger = __instance;
            Pawn mech = __instance?.CurrentlyChargingMech!;
            lastPrefixedMech = mech!;
            lastEnergyBefore = (mech != null && mech.needs?.energy != null) ? mech.needs.energy.CurLevel : float.NaN;
        }

        public static void CanPawnChargeCurrentlyPostfix(Building_MechCharger __instance, Pawn pawn, ref bool __result)
        {
            if (__instance == null)
            {
                return;
            }

            DMSNF.CompPowerBuffer buffer = __instance.GetComp<DMSNF.CompPowerBuffer>();
            if (buffer == null)
            {
                return;
            }

            if (!buffer.AllowWork)
            {
                __result = false;
                return;
            }

            if (__result || pawn == null || __instance.IsFullOfWaste)
            {
                return;
            }

            Pawn current = __instance.CurrentlyChargingMech;
            __result = current == null || current == pawn;
        }

        public static void TickPostfix(Building_MechCharger __instance)
        {
            if (__instance == null)
            {
                return;
            }

            ModExtension_MechChargerTuning ext = __instance.def.GetModExtension<ModExtension_MechChargerTuning>();
            DMSNF.CompPowerBuffer buffer = __instance.GetComp<DMSNF.CompPowerBuffer>();
            if (ext == null && buffer == null)
            {
                return;
            }

            Pawn mech = __instance.CurrentlyChargingMech;
            if (mech == null)
            {
                return;
            }

            bool hasBuffer = buffer != null;
            bool allowedToCharge = hasBuffer ? buffer!.AllowWork : __instance.IsPowered;

            float chargeFactor = Mathf.Max(0f, ext?.chargeRateFactor ?? 1f);
            float wasteFactor = Mathf.Max(0f, ext?.wasteRateFactor ?? 1f);

            float desiredChargePerTick = allowedToCharge ? VanillaChargePerTick * chargeFactor : 0f;
            // 实测原版本 tick 实际产生的电量增量（Prefix 记录、Postfix 校正），对原版充电逻辑变更自适应，
            // 不再假设「每 tick 恰好充 VanillaChargePerTick」；数据无效（mech 切换/电量不可测）时回退旧假设。
            float actualVanillaCharge;
            if (lastPrefixedCharger == __instance && lastPrefixedMech == mech && !float.IsNaN(lastEnergyBefore))
            {
                actualVanillaCharge = mech.needs.energy.CurLevel - lastEnergyBefore;
            }
            else
            {
                actualVanillaCharge = __instance.IsPowered ? VanillaChargePerTick : 0f;
            }
            float deltaChargePerTick = desiredChargePerTick - actualVanillaCharge;

            if (Mathf.Abs(deltaChargePerTick) > FloatEpsilon)
            {
                float nextEnergy = mech.needs.energy.CurLevel + deltaChargePerTick;
                mech.needs.energy.CurLevel = Mathf.Clamp(nextEnergy, 0f, mech.needs.energy.MaxLevel);
            }

            if (WasteProducedRef == null)
            {
                return;
            }

            float baseWastePerTick = mech.GetStatValue(StatDefOf.WastepacksPerRecharge) * (VanillaChargePerTick / mech.needs.energy.MaxLevel);
            float desiredWastePerTick = allowedToCharge ? baseWastePerTick * chargeFactor * wasteFactor : 0f;
            // 废料保持公式计算（不做前后值实测）：原版在废料满槽且容器为空时会重置归零并生成废料包，
            // 此时前后值差为负且失真，实测会重复生成废料包。
            float vanillaWastePerTick = __instance.IsPowered ? baseWastePerTick : 0f;
            float deltaWastePerTick = desiredWastePerTick - vanillaWastePerTick;

            if (Mathf.Abs(deltaWastePerTick) <= FloatEpsilon)
            {
                return;
            }

            float wasteProducedPerCycle = __instance.Container.Props.stackLimit;
            float wasteProduced = WasteProducedRef(__instance);
            wasteProduced += deltaWastePerTick;
            wasteProduced = Mathf.Clamp(wasteProduced, 0f, wasteProducedPerCycle);

            if (wasteProduced >= wasteProducedPerCycle && !__instance.Container.innerContainer.Any)
            {
                wasteProduced = 0f;
                __instance.GenerateWastePack();
            }

            WasteProducedRef(__instance) = wasteProduced;
        }
    }
}
