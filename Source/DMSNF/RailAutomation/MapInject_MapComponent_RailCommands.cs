using System.Linq;
using HarmonyLib;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 为每张地图注入 <see cref="MapComponent_RailCommands"/>。
    /// - 组件本次才注入（老档/组件丢失/新地图）：按当前 Thing 列表完整重建指令层；
    /// - 组件本来就存在（正常读档）：只做“对照地图校验”，必要时由校验兜底触发重建。
    /// </summary>
    [HarmonyPatch(typeof(Map), nameof(Map.FinalizeInit))]
    internal static class MapInject_MapComponent_RailCommands
    {
        private static void Postfix(Map __instance)
        {
            if (__instance == null)
            {
                return;
            }

            bool injected = false;
            if (!__instance.components.Any(c => c is MapComponent_RailCommands))
            {
                __instance.components.Add(new MapComponent_RailCommands(__instance));
                injected = true;
            }

            MapComponent_RailCommands? component = __instance.GetComponent<MapComponent_RailCommands>();
            if (component == null)
            {
                return;
            }

            if (injected)
            {
                component.RebuildRuntimeCaches();
            }
            else
            {
                component.ValidateAgainstMap();
            }
        }
    }
}
