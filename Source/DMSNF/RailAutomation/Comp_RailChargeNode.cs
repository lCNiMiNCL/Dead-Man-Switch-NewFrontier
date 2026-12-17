using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF
{
    public class CompProperties_RailChargeNode : CompProperties
    {
        // 充电速率（能量点/天）。原版机械充电站是 50/天，这里取同档；XML 可调。
        public float chargePerDay = 50f;

        public CompProperties_RailChargeNode()
        {
            compClass = typeof(CompRailChargeNode);
        }
    }

    /// <summary>
    /// 充电节点（建筑侧）：干两件事——
    /// ①把"这一格是充电节点"写进地图指令网格的附加层（kind = Charge），机械体读到就知道该停下补电；
    /// ②提供充电速率，由机体侧的 <see cref="CompRailPowerCell"/> 按自己的间隔取用。
    ///
    /// 补电本身不在这里做：有电量的是机械体，节点只是一个"插座"。
    /// 我们刻意不走原版那条路（原版是机械体自己找机械充电站、排 JobDefOf.MechCharge，
    /// 还要过机械充电站的重量级/兼容判定）——我们的机械体没有 AI，充电是节点驱动的脚本回路。
    /// </summary>
    public class CompRailChargeNode : CompRailGridProjector
    {
        public CompProperties_RailChargeNode Props => (CompProperties_RailChargeNode)props;

        /// <summary>每个 tick 补多少能量点（按天速率折算，与电量同为"能量点"单位）。</summary>
        public float ChargePerTick => Props.chargePerDay / GenDate.TicksPerDay;

        public override string CompInspectStringExtra()
        {
            return "DMSNF_RailChargeNode_Inspect".Translate(Props.chargePerDay.ToString("0.#")).ToString();
        }

        /// <summary>找出站在这一格上的充电节点（机械体补电时用）。</summary>
        public static CompRailChargeNode? FindAt(Map map, IntVec3 cell)
        {
            if (map == null || !cell.InBounds(map))
            {
                return null;
            }

            List<Thing> things = map.thingGrid.ThingsListAt(cell);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i].Destroyed)
                {
                    continue;
                }

                CompRailChargeNode? node = (things[i] as ThingWithComps)?.GetComp<CompRailChargeNode>();
                if (node != null)
                {
                    return node;
                }
            }

            return null;
        }

        protected override void ProjectToGrid()
        {
            WriteAux();
        }

        protected override void ClearFromGrid(Map? map)
        {
            EraseAux(map);
        }

        private void WriteAux()
        {
            if (!parent.Spawned)
            {
                return;
            }

            // 充电节点不需要参数：附加层里只写"种类"这一个标志，机械体读到了就会停下补电
            RailAuxNode node = default;
            node.Kind = RailAuxKind.Charge;
            parent.Map.GetComponent<MapComponent_RailCommands>()?.SetAux(parent.Position, node);
            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("写入充电节点：" + parent.LabelShort + " " + parent.Position
                + "（" + Props.chargePerDay + "/天）");
            }
        }

        private void EraseAux(Map? map)
        {
            if (map == null)
            {
                return;
            }

            map.GetComponent<MapComponent_RailCommands>()?.ClearAuxRect(GenAdj.OccupiedRect(parent));
            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("擦除充电节点：" + parent.LabelShort);
            }
        }
    }
}
