using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 让原版 Designator_Build 的拖拽铺设对 DMSNF_RailTrack 生效：
    /// 轨道 def 设置 drawStyleCategory = DMSNF_RailLine（只含原版 DrawStyle_Line），
    /// 原版 DesignationDragger 负责拖拽高亮、幽灵、合法性检查、蓝图与撤销。
    /// 这里只补“每格自动朝向”：读取本次拖拽起点与当前鼠标终点，按整体行进方向设置 protected placingRot。
    /// </summary>
    [HarmonyPatch(typeof(Designator_Build), nameof(Designator_Build.DesignateSingleCell))]
    internal static class Patch_Designator_Build_RailTrackAutoRotate
    {
        private static readonly AccessTools.FieldRef<DesignationDragger, IntVec3> StartDragCellRef =
            AccessTools.FieldRefAccess<DesignationDragger, IntVec3>("startDragCell");

        private static ThingDef? railTrackDef;
        private static bool railTrackDefResolved;

        public static void Prefix(Designator_Build __instance, IntVec3 c)
        {
            ThingDef? trackDef = RailTrackDef();
            if (trackDef == null || __instance.PlacingDef != trackDef)
            {
                return;
            }

            DesignationDragger dragger = Find.DesignatorManager.Dragger;
            List<IntVec3> dragCells = dragger.DragCells;
            if (dragCells == null || dragCells.Count < 2)
            {
                return;
            }

            IntVec3 start = StartDragCellRef(dragger);
            IntVec3 end = UI.MouseCell();
            IntVec3 offset = CardinalDirectionOffset(start, end);
            if (offset == default)
            {
                return;
            }

            PlacingRotRef(__instance) = Rot4.FromIntVec3(offset);
        }

        private static readonly AccessTools.FieldRef<Designator_Place, Rot4> PlacingRotRef =
            AccessTools.FieldRefAccess<Designator_Place, Rot4>("placingRot");

        private static IntVec3 CardinalDirectionOffset(IntVec3 start, IntVec3 end)
        {
            int dx = end.x - start.x;
            int dz = end.z - start.z;
            if (dx == 0 && dz == 0)
            {
                return default;
            }

            if (Math.Abs(dx) >= Math.Abs(dz))
            {
                return new IntVec3(dx > 0 ? 1 : -1, 0, 0);
            }

            return new IntVec3(0, 0, dz > 0 ? 1 : -1);
        }

        private static ThingDef? RailTrackDef()
        {
            if (!railTrackDefResolved)
            {
                railTrackDefResolved = true;
                railTrackDef = DefDatabase<ThingDef>.GetNamedSilentFail("DMSNF_RailTrack");
            }

            return railTrackDef;
        }
    }
}
