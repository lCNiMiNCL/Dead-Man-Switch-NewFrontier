using HarmonyLib;

namespace DMSNF
{
    /// <summary>
    /// 钻探完成前彻底封锁产出组件的 CompTick，从而“钻探期无法产出燃料”。
    /// 没有挂 CompDrillingCommission 的建筑不受影响。
    /// 由 AutoMiner 的 PatchAll 统一注册。
    /// </summary>
    [HarmonyPatch(typeof(CompFuelAndPowerSpawner),
        nameof(CompFuelAndPowerSpawner.CompTick))]
    public static class Patch_FuelSpawner_RespectCommission
    {
        [HarmonyPrefix]
        public static bool Prefix(CompFuelAndPowerSpawner __instance)
        {
            CompDrillingCommission? comp = __instance.parent?.GetComp<CompDrillingCommission>();
            return comp == null || comp.IsComplete;
        }
    }
}
