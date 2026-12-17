using RimWorld;
using Verse;

namespace DMSNF
{
    public class CompProperties_RailPowerCell : CompProperties
    {
        // 补电的检查间隔（tick）：按"节点速率 × 间隔"一次性补，间隔越小越平滑
        public int checkIntervalTicks = 30;

        public CompProperties_RailPowerCell()
        {
            compClass = typeof(CompRailPowerCell);
        }
    }

    /// <summary>
    /// 轨道机械体的电力（机体侧）：站在充电节点上时停下补电，充满再走。
    ///
    /// 分工：本 comp 只回答"该不该停"和"每一间隔补多少"，寻路的停与走仍由 <see cref="CompRailRider"/> 决定
    /// （它每次要迈步前先问 <see cref="ShouldWaitForCharge"/>）。
    /// 补电速率来自脚下的节点（<see cref="CompRailChargeNode"/>），所以节点是插座、机体是电池。
    ///
    /// 刻意不走原版：原版机械体靠 JobGiver 自己找机械充电站、排 JobDefOf.MechCharge，
    /// 还要过充电站的重量级兼容判定；河姆渡没有 AI，这条回路是节点指令驱动的。
    /// </summary>
    public class CompRailPowerCell : ThingComp
    {
        private bool charging;

        public CompProperties_RailPowerCell Props => (CompProperties_RailPowerCell)props;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            // 原版给机械体补挂电量需求只在"需求表变动"时才会重跑（造出来那一刻、加 hediff、招募……），
            // 读档回来的旧机械体可能就一直没有电量这一项。这里主动催一次：
            // 有 HarmonyPatches_RailMechEnergyNeed 放行，这一跑就会把 Need_MechEnergy 挂上。
            if (parent is Pawn pawn)
            {
                pawn.needs?.AddOrRemoveNeedsAsAppropriate();
            }
        }

        /// <summary>
        /// 要不要停在这一格等补电：脚下是充电节点、节点还在、而且电量没满。
        /// 节点建筑缺失时**不**停——附加层与建筑万一不同步，宁可让它继续走路，也不要把它永远钉在节点上。
        /// </summary>
        public bool ShouldWaitForCharge(Pawn pawn, Map map, IntVec3 cell)
        {
            Need_MechEnergy? need = pawn.needs?.TryGetNeed<Need_MechEnergy>();
            if (need == null || need.CurLevel >= need.MaxLevel)
            {
                return false;
            }

            if (!RailGrid.TryGetAux(map, cell, out RailAuxNode node) || node.Kind != RailAuxKind.Charge)
            {
                return false;
            }

            return CompRailChargeNode.FindAt(map, cell) != null;
        }

        public override void CompTick()
        {
            if (!(parent is Pawn pawn) || !pawn.Spawned || pawn.Dead || pawn.Downed)
            {
                return;
            }

            if (Props.checkIntervalTicks > 1 && !pawn.IsHashIntervalTick(Props.checkIntervalTicks))
            {
                return;
            }

            bool wasCharging = charging;
            charging = false;

            Need_MechEnergy? need = pawn.needs?.TryGetNeed<Need_MechEnergy>();
            if (need == null || need.CurLevel >= need.MaxLevel)
            {
                return;
            }

            CompRailChargeNode? node = CompRailChargeNode.FindAt(pawn.Map, pawn.Position);
            if (node == null)
            {
                return;
            }

            // CurLevel 的 setter 自带 [0, MaxLevel] 夹取，所以这里不会溢出
            need.CurLevel += node.ChargePerTick * Props.checkIntervalTicks;
            charging = true;

            if (!wasCharging)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("开始充电：" + pawn.LabelShortCap + " 在 " + pawn.Position
                    + "（节点 " + node.Props.chargePerDay + "/天，当前 " + need.CurLevelPercentage.ToStringPercent() + "）");
                }
            }
        }

        /// <summary>站在充电节点上时显示充电状态，方便确认"停下来了 / 为什么还在等"。</summary>
        public override string CompInspectStringExtra()
        {
            if (!(parent is Pawn pawn) || !pawn.Spawned)
            {
                return null!;
            }

            if (!RailGrid.TryGetAux(pawn.Map, pawn.Position, out RailAuxNode node) || node.Kind != RailAuxKind.Charge)
            {
                return null!;
            }

            Need_MechEnergy? need = pawn.needs?.TryGetNeed<Need_MechEnergy>();
            if (need == null)
            {
                return null!;
            }

            return charging
                ? "DMSNF_RailPowerCell_Charging".Translate((need.CurLevelPercentage * 100f).ToString("0.#")).ToString()
                : "DMSNF_RailPowerCell_Full".Translate().ToString();
        }
    }
}
