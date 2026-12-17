using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public class CompProperties_RailCommandSource : CompProperties
    {
        // 这台建筑往网格里写什么指令
        public RailCommandKind kind = RailCommandKind.DirectionalRail;

        public CompProperties_RailCommandSource()
        {
            compClass = typeof(CompRailCommandSource);
        }
    }

    /// <summary>
    /// 轨道建筑侧的"指令源"：建筑本身没有功能，只负责在生成时把自己占的格子写进
    /// <see cref="MapComponent_RailCommands"/>、销毁时擦掉。
    /// 机械体不认建筑、只认网格里的指令，所以建筑的增删就是"下命令 / 撤命令"。
    /// 方向的可视化靠贴图：方向轨道用原版小货架的四向贴图（旋转时看得出朝向），
    /// 站点建筑用各自配色的单张贴图。
    /// </summary>
    public class CompRailCommandSource : CompRailGridProjector
    {
        private static readonly IntVec3[] AdjacentOffsets =
        {
            new IntVec3(0, 0, 0),
            new IntVec3(0, 0, 1),
            new IntVec3(0, 0, -1),
            new IntVec3(1, 0, 0),
            new IntVec3(-1, 0, 0)
        };

        private CompProperties_RailCommandSource Props => (CompProperties_RailCommandSource)props;

        public RailCommandKind Kind => Props.kind;

        /// <summary>
        /// 站点只读提示：装货站统计四邻可捡物；干活地板统计相邻工作台/清单/收料仓；卸货站统计相邻收料仓。
        /// 只在检视面板打开时调用，不参与运行期 tick。
        /// </summary>
        public override string CompInspectStringExtra()
        {
            if (!parent.Spawned)
            {
                return null!;
            }

            switch (Props.kind)
            {
                case RailCommandKind.DirectionalRail:
                    return "DMSNF_RailStation_DirectionInspect".Translate(
                        CompRailBranch.DirectionLabel((RailDirection)(parent.Rotation.AsInt & 3))).ToString();
                case RailCommandKind.LoadStation:
                    return "DMSNF_RailStation_LoadBuffer".Translate(CountAdjacentPickupItems()).ToString();
                case RailCommandKind.WorkTile:
                    int benchCount = CountAdjacentBenches(out int withBills, out int withContainers);
                    return "DMSNF_RailStation_WorkInspect".Translate(benchCount, withBills, withContainers).ToString();
                case RailCommandKind.UnloadStation:
                    return "DMSNF_RailStation_UnloadInspect".Translate(CountAdjacentFeedContainers()).ToString();
                default:
                    return null!;
            }
        }

        /// <summary>
        /// 选中站点时高亮其作用范围（本格 + 上下左右四格）。只对选中物体调用，不参与 tick。
        /// </summary>
        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            try
            {
                if (!parent.Spawned || Props.kind == RailCommandKind.DirectionalRail)
                {
                    return;
                }

                List<IntVec3> cells = new List<IntVec3>(AdjacentOffsets.Length);
                for (int i = 0; i < AdjacentOffsets.Length; i++)
                {
                    IntVec3 cell = parent.Position + AdjacentOffsets[i];
                    if (cell.InBounds(parent.Map))
                    {
                        cells.Add(cell);
                    }
                }

                Color color;
                switch (Props.kind)
                {
                    case RailCommandKind.LoadStation:
                        color = new Color(0.9f, 0.85f, 0.3f);
                        break;
                    case RailCommandKind.UnloadStation:
                        color = new Color(0.4f, 0.85f, 0.9f);
                        break;
                    case RailCommandKind.WorkTile:
                        color = new Color(1f, 0.55f, 0.8f);
                        break;
                    case RailCommandKind.ChargeStation:
                        color = new Color(0.45f, 0.9f, 0.55f);
                        break;
                    default:
                        return;
                }

                GenDraw.DrawFieldEdges(cells, color);
            }
            catch (System.Exception ex)
            {
                RailDrawGuard.Report("站点作用范围 Comp_RailCommandSource", parent, ex);
            }
        }

        private int CountAdjacentPickupItems()
        {
            Map map = parent.Map;
            int count = 0;
            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = parent.Position + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (thing.def.category != ThingCategory.Item
                        || !thing.def.EverHaulable
                        || !thing.Spawned
                        || ForbidUtility.IsForbidden(thing, Faction.OfPlayer))
                    {
                        continue;
                    }

                    count += thing.stackCount;
                }
            }

            return count;
        }

        private int CountAdjacentBenches(out int withBills, out int withContainers)
        {
            HashSet<Thing> seen = new HashSet<Thing>();
            int count = 0;
            withBills = 0;
            withContainers = 0;
            Map map = parent.Map;

            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = parent.Position + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (!(thing is IBillGiver giver) || !seen.Add(thing))
                    {
                        continue;
                    }

                    count++;
                    if (giver.BillStack != null && giver.BillStack.Count > 0)
                    {
                        withBills++;
                    }

                    if (CompFeedContainer.FindFor(thing) != null)
                    {
                        withContainers++;
                    }
                }
            }

            return count;
        }

        private int CountAdjacentFeedContainers()
        {
            HashSet<Thing> seen = new HashSet<Thing>();
            int count = 0;
            Map map = parent.Map;

            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = parent.Position + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (!seen.Add(thing))
                    {
                        continue;
                    }

                    if ((thing as ThingWithComps)?.GetComp<CompFeedContainer>() != null)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        protected override void ProjectToGrid()
        {
            WriteCommand();
        }

        protected override void ClearFromGrid(Map? map)
        {
            EraseCommand(map);
        }

        private void WriteCommand()
        {
            if (!parent.Spawned)
            {
                return;
            }

            CellRect rect = GenAdj.OccupiedRect(parent);
            parent.Map.GetComponent<MapComponent_RailCommands>()?.SetRect(rect, BuildCommand().Pack());
            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("写入指令：" + parent.LabelShort + " " + rect.CenterCell + " → " + Props.kind);
            }
        }

        private void EraseCommand(Map? map)
        {
            if (map == null)
            {
                return;
            }

            map.GetComponent<MapComponent_RailCommands>()?.ClearRect(GenAdj.OccupiedRect(parent));
            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("擦除指令：" + parent.LabelShort);
            }
        }

        private RailCommand BuildCommand()
        {
            return RailCommand.ForKind(Props.kind, (RailDirection)(parent.Rotation.AsInt & 3));
        }
    }
}
