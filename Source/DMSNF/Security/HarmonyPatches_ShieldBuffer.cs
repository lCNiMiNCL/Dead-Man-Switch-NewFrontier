using HarmonyLib;
using RimWorld;

namespace DMSNF
{
    [HarmonyPatch(typeof(CompProjectileInterceptor), nameof(CompProjectileInterceptor.Active), MethodType.Getter)]
    public static class HarmonyPatches_ShieldBuffer_Active
    {
        public static void Postfix(CompProjectileInterceptor __instance, ref bool __result)
        {
            if (!__result)
                return;
            var buf = __instance.parent.GetComp<CompShieldEnergyBuffer>();
            if (buf == null)
                return;
            if (!buf.ShieldFunctionalOn)
                __result = false;
        }
    }
}
