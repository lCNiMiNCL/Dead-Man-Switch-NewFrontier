using System.Linq;
using HarmonyLib;
using Verse;

namespace DMS.NF.Retrofit.Harmony
{
    /// <summary>
    /// 为每张地图注入 <see cref="MapComponent_DMSNF"/>。
    /// <see cref="WorkGiver_RetrofitBuilding"/> / <see cref="WorkGiver_RetrofitUninstallBuilding"/> 依赖其 <see cref="MapComponent_DMSNF.PendingInstall"/> / <see cref="MapComponent_DMSNF.PendingUninstall"/> 集合；
    /// 与 <c>MapInject_LaunchBlastFXPatch</c> 相同，不依赖存档 Def，读档后也会补齐。
    /// </summary>
    [HarmonyPatch(typeof(Map), nameof(Map.FinalizeInit))]
    internal static class MapInject_MapComponent_DMSNF
    {
        private static void Postfix(Map __instance)
        {
            if (__instance == null)
                return;
            if (__instance.components.Any(c => c is MapComponent_DMSNF))
                return;

            var component = new MapComponent_DMSNF(__instance);
            __instance.components.Add(component);
            component.RebuildRuntimeCaches();
        }
    }
}
