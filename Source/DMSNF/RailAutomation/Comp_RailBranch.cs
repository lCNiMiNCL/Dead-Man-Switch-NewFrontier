using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>道岔的判据种类。</summary>
    public enum RailSwitchCondition : byte
    {
        /// <summary>机体电量（百分比）与设定值比较。</summary>
        MechEnergy = 0,

        /// <summary>一张物品清单与机体手中的货物比较。</summary>
        CarriedItem = 1,

        /// <summary>机体编号与设定值比较。</summary>
        UnitId = 2
    }

    public class CompProperties_RailBranch : CompProperties
    {
        // 这台道岔用哪种判据（三个 def 各一种，XML 里按成员名写）
        public RailSwitchCondition condition = RailSwitchCondition.MechEnergy;

        public CompProperties_RailBranch()
        {
            compClass = typeof(CompRailBranch);
        }
    }

    /// <summary>
    /// 道岔：一个"按判据选出口"的轨道节点。
    ///
    /// **三个出口的方向记在地图指令网格的分岔层里**（<see cref="RailBranch"/>，一格一个 int），
    /// 因为一个指令字节塞不下三个方向；主层那格只带一个分岔标志 + 默认直行。
    /// 本 comp 留一份权威副本并随存档保存（原因见 <see cref="slots"/> 字段的注释），
    /// spawn / 改出口 / 读档时投影回网格。
    /// 判据种类写在这台建筑的 compProps 上（三个 def 各一种），判据参数（阈值 / 清单 / 比较值）存在本 comp 里。
    ///
    /// 机械体踏入分岔格时：先问本 comp 要判据输出（0 / 1 / 2），再按输出号从网格里取该出口的方向；
    /// **出口留空 = 没有这条支线，机械体按进入方向直行通过**（主层指令本来就是 inherit）。
    /// 判定只在"踏入那一格"发生一次，不轮询、不缓存。
    ///
    /// 判据与输出的对应（固定 0 / 1 / 2，见 <see cref="RailSwitchMath"/>）：
    /// 电量与编号——更低 → 0、相等 → 1、更高 → 2；
    /// 手中货物——清单内 → 0、清单外 → 1、空手 → 2。
    /// </summary>
    public class CompRailBranch : CompRailGridProjector
    {
        /// <summary>电量判据的设定值（百分比 0-100）。</summary>
        public float energyThresholdPercent = 30f;

        /// <summary>编号判据的比较值。</summary>
        public int unitIdThreshold;

        /// <summary>货物清单判据的白名单。**空清单 = 什么货物都不算匹配**。</summary>
        public ThingFilter? itemFilter;

        /// <summary>
        /// 三个出口的权威副本。方向确实记在地图指令网格的分岔层里（机械体读的是网格），
        /// 但网格在"对照地图校验"里会被清孤儿格，而校验跑在建筑 spawn 之前——
        /// 主层的指令能从 def/朝向重算，分岔方向是玩家配的、重算不出来，
        /// 所以本 comp 留一份并随存档保存，spawn 时再投影回网格（见 <see cref="WriteBranch"/>）。
        /// </summary>
        private RailBranch slots;

        private CompProperties_RailBranch Props => (CompProperties_RailBranch)props;

        public ThingFilter ItemFilter
        {
            get
            {
                itemFilter ??= new ThingFilter();
                return itemFilter;
            }
        }

        public bool IsEnergyCondition => Props.condition == RailSwitchCondition.MechEnergy;

        public bool IsItemCondition => Props.condition == RailSwitchCondition.CarriedItem;

        public bool IsUnitIdCondition => Props.condition == RailSwitchCondition.UnitId;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref energyThresholdPercent, "energyThresholdPercent", 30f);
            Scribe_Values.Look(ref unitIdThreshold, "unitIdThreshold", 0);
            Scribe_Deep.Look(ref itemFilter, "itemFilter");

            int packedSlots = slots.Packed;
            Scribe_Values.Look(ref packedSlots, "branchSlots", 0);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                slots = RailBranch.FromPacked(packedSlots);
            }

            if (Scribe.mode == LoadSaveMode.PostLoadInit && itemFilter == null)
            {
                itemFilter = new ThingFilter();
            }
        }

        /// <summary>这台道岔当前的三个出口。</summary>
        public RailBranch CurrentBranch()
        {
            return slots;
        }

        /// <summary>改一个出口的方向（null = 留空）：先改权威副本，再投影到地图网格。</summary>
        public void SetSlot(int index, RailDirection? direction)
        {
            slots.SetSlot(index, direction);
            WriteAux();
        }

        /// <summary>
        /// 算这台道岔对某个机体的判据输出（0 / 1 / 2）。纯读，不改状态；
        /// 机械体只在"踏入这一格"时调一次。
        /// </summary>
        public int EvaluateOutput(Pawn pawn)
        {
            if (IsItemCondition)
            {
                Thing? carried = pawn.carryTracker?.CarriedThing;
                bool carrying = carried != null;
                bool matches = carrying && ItemFilter.Allows(carried!);
                return RailSwitchMath.ItemOutput(carrying, matches);
            }

            if (IsUnitIdCondition)
            {
                return RailSwitchMath.CompareOutput(UnitIdOf(pawn), unitIdThreshold);
            }

            return RailSwitchMath.CompareOutput(MechEnergyPercentOf(pawn), energyThresholdPercent);
        }

        /// <summary>
        /// 选中这台道岔时显示判据与三个出口，省得为了看一眼就开窗口。
        /// 按**语义**列（"低于设定值 → 北"），不写"输出 0 / 1 / 2"——那是协议里的内部编号。
        /// </summary>
        public override string CompInspectStringExtra()
        {
            RailBranch branch = CurrentBranch();
            return "DMSNF_RailSwitch_Inspect".Translate(
                ConditionLabel(),
                OutputHint(0), SlotSummary(branch, 0),
                OutputHint(1), SlotSummary(branch, 1),
                OutputHint(2), SlotSummary(branch, 2)).ToString();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_RailSwitch_Gizmo".Translate(),
                defaultDesc = "DMSNF_RailSwitch_GizmoDesc".Translate(ConditionLabel()),
                icon = TexCommand.Install,
                action = () => Find.WindowStack.Add(new Dialog_RailSwitch(this))
            };
        }

        /// <summary>第 index 个出口在这条判据下的含义（"电量更低" / "清单内" / …）。</summary>
        public string OutputHint(int index)
        {
            if (IsItemCondition)
            {
                switch (index)
                {
                    case 0:
                        return "DMSNF_RailSwitch_Out_ItemMatch".Translate().ToString();
                    case 1:
                        return "DMSNF_RailSwitch_Out_ItemOther".Translate().ToString();
                    default:
                        return "DMSNF_RailSwitch_Out_ItemEmpty".Translate().ToString();
                }
            }

            if (IsUnitIdCondition)
            {
                switch (index)
                {
                    case 0:
                        return "DMSNF_RailSwitch_Out_UnitId_Less".Translate().ToString();
                    case 1:
                        return "DMSNF_RailSwitch_Out_UnitId_Equal".Translate().ToString();
                    default:
                        return "DMSNF_RailSwitch_Out_UnitId_Greater".Translate().ToString();
                }
            }

            switch (index)
            {
                case 0:
                    return "DMSNF_RailSwitch_Out_Energy_Low".Translate().ToString();
                case 1:
                    return "DMSNF_RailSwitch_Out_Energy_Equal".Translate().ToString();
                default:
                    return "DMSNF_RailSwitch_Out_Energy_High".Translate().ToString();
            }
        }

        public string ConditionLabel()
        {
            if (IsItemCondition)
            {
                return "DMSNF_RailSwitch_Cond_CarriedItem".Translate().ToString();
            }

            if (IsUnitIdCondition)
            {
                return "DMSNF_RailSwitch_Cond_UnitId".Translate().ToString();
            }

            return "DMSNF_RailSwitch_Cond_MechEnergy".Translate().ToString();
        }

        /// <summary>出口方向的显示名（留空显示"空"）。</summary>
        public static string DirectionLabel(RailDirection? direction)
        {
            if (!direction.HasValue)
            {
                return "DMSNF_RailSwitch_Dir_None".Translate().ToString();
            }

            switch (direction.Value)
            {
                case RailDirection.North:
                    return "DMSNF_RailSwitch_Dir_North".Translate().ToString();
                case RailDirection.East:
                    return "DMSNF_RailSwitch_Dir_East".Translate().ToString();
                case RailDirection.South:
                    return "DMSNF_RailSwitch_Dir_South".Translate().ToString();
                default:
                    return "DMSNF_RailSwitch_Dir_West".Translate().ToString();
            }
        }

        /// <summary>
        /// 选中道岔时画出三个出口方向的短连线；出口留空不画。
        /// </summary>
        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            try
            {
                if (!parent.Spawned)
                {
                    return;
                }

                RailBranch branch = CurrentBranch();
                for (int i = 0; i < RailBranch.SlotCount; i++)
                {
                    RailDirection? direction = branch.Slot(i);
                    if (!direction.HasValue)
                    {
                        continue;
                    }

                    IntVec3 target = parent.Position + direction.Value.ToOffset();
                    if (!target.InBounds(parent.Map))
                    {
                        continue;
                    }

                    SimpleColor color = i switch
                    {
                        0 => SimpleColor.Yellow,
                        1 => SimpleColor.Cyan,
                        _ => SimpleColor.Magenta
                    };

                    GenDraw.DrawLineBetween(
                        parent.Position.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                        target.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                        color);
                }
            }
            catch (System.Exception ex)
            {
                RailDrawGuard.Report("道岔出口 Comp_RailBranch", parent, ex);
            }
        }

        /// <summary>找出站在这一格上的道岔（机械体踏入分岔格时用）。</summary>
        public static CompRailBranch? FindAt(Map map, IntVec3 cell)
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

                CompRailBranch? branch = (things[i] as ThingWithComps)?.GetComp<CompRailBranch>();
                if (branch != null)
                {
                    return branch;
                }
            }

            return null;
        }

        /// <summary>机体电量百分比（0-100）；机体没有电量需求时按 0 算。</summary>
        public static float MechEnergyPercentOf(Pawn pawn)
        {
            Need_MechEnergy? need = pawn.needs?.TryGetNeed<Need_MechEnergy>();
            return need != null ? need.CurLevelPercentage * 100f : 0f;
        }

        private static float UnitIdOf(Pawn pawn)
        {
            return pawn.GetComp<CompRailUnitId>()?.UnitId ?? 0;
        }

        private string SlotSummary(RailBranch branch, int index)
        {
            return DirectionLabel(branch.Slot(index));
        }

        /// <summary>重建地图运行时，把道岔出口重新投影到附加层。</summary>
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

            // 把权威副本投影到网格附加层：建筑落成（新造的是空的，顺手把前任留下的旧数据清掉）、
            // 读档后重新 spawn、跨图搬移、玩家改出口，走的都是这一条路。
            RailAuxNode node = default;
            node.Kind = RailAuxKind.Branch;
            node.Branch = slots;
            parent.Map.GetComponent<MapComponent_RailCommands>()?.SetAux(parent.Position, node);
            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("写入道岔：" + parent.LabelShort + " " + parent.Position
                + " 出口 " + SlotSummary(slots, 0) + "/" + SlotSummary(slots, 1) + "/" + SlotSummary(slots, 2));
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
                RailDebugLog.Log("擦除道岔：" + parent.LabelShort);
            }
        }
    }
}
