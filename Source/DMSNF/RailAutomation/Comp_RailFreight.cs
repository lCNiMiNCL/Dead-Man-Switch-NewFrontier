using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public class CompProperties_RailFreight : CompProperties
    {
        // 装卸检查间隔（tick）；机械体在一格上大约停留十几 tick，间隔要小于这个数量级
        public int checkIntervalTicks = 5;

        // 总开关（行为本身由脚下的站点地板决定）
        public bool enablePickup = true;

        public bool enableDelivery = true;

        public CompProperties_RailFreight()
        {
            compClass = typeof(CompRailFreight);
        }
    }

    /// <summary>
    /// 轨道机械体的装卸逻辑——**由地板下命令**：
    /// 踩在「装货站」上且手空 → 把自身格与四邻格里的松散可搬运物捡起来；
    /// 踩在「卸货站」上且手上有货 → 把货转进相邻收料仓（CompFeedContainer，按它的进料过滤执行）。
    /// 交接是即时的物品转移，不派任务、不打断寻路，所以踏出站点后不会再去碰任何东西。
    /// 卸进仓之后，由干活地板派出的 JobDriver_DoStagedBill 直接从仓里取料开工。
    /// </summary>
    public class CompRailFreight : ThingComp
    {
        private static readonly IntVec3[] AdjacentOffsets =
        {
            new IntVec3(0, 0, 0),
            new IntVec3(0, 0, 1),
            new IntVec3(0, 0, -1),
            new IntVec3(1, 0, 0),
            new IntVec3(-1, 0, 0)
        };

        private CompProperties_RailFreight Props => (CompProperties_RailFreight)props;

        private string? lastRejectNote;
        private Thing? lastRejectLogged;

        public override void CompTick()
        {
            if (!(parent is Pawn pawn))
            {
                return;
            }

            if (!pawn.Spawned || pawn.Dead || pawn.Downed)
            {
                return;
            }

            if (Props.checkIntervalTicks > 1 && !pawn.IsHashIntervalTick(Props.checkIntervalTicks))
            {
                return;
            }

            Map map = pawn.Map;
            if (!RailGrid.TryGetCommand(map, pawn.Position, out RailCommand command))
            {
                return;
            }

            if (pawn.carryTracker.CarriedThing != null)
            {
                if (Props.enableDelivery && command.unload)
                {
                    TryDeliver(pawn);
                }

                return;
            }

            lastRejectNote = null;
            lastRejectLogged = null;

            if (Props.enablePickup && command.load)
            {
                TryPickup(pawn);
            }
        }

        /// <summary>
        /// 选中机械体时显示"为什么还抱着货"（只在手上确实有货时显示）。
        /// </summary>
        public override string CompInspectStringExtra()
        {
            if (lastRejectNote == null || !(parent is Pawn pawn) || pawn.carryTracker.CarriedThing == null)
            {
                return null!;
            }

            return "DMSNF_RailFreight_Holding".Translate(pawn.carryTracker.CarriedThing.LabelShort, lastRejectNote)
                .ToString();
        }

        /// <summary>
        /// 把手上的货转进相邻工作台的收料容器。交接是即时的，机械体不需要停下来。
        /// </summary>
        private void TryDeliver(Pawn pawn)
        {
            Thing carried = pawn.carryTracker.CarriedThing;
            if (carried == null)
            {
                return;
            }

            Map map = pawn.Map;
            List<CompFeedContainer> candidates = new List<CompFeedContainer>();
            HashSet<CompFeedContainer> seen = new HashSet<CompFeedContainer>();
            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = pawn.Position + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    // 卸货目标只有收料仓（CompFeedContainer）；
                    // 工作台自带的容器不再是卸货目标，避免两套容器混用。
                    CompFeedContainer? feed = (things[j] as ThingWithComps)?.GetComp<CompFeedContainer>();
                    if (feed == null || feed.SpaceLeftFor(carried.def) <= 0 || !seen.Add(feed))
                    {
                        continue;
                    }

                    candidates.Add(feed);
                }
            }

            if (candidates.Count > 0)
            {
                candidates.Sort((a, b) =>
                {
                    int priority = b.unloadPriority.CompareTo(a.unloadPriority);
                    return priority != 0 ? priority : a.parent.thingIDNumber.CompareTo(b.parent.thingIDNumber);
                });

                for (int i = 0; i < candidates.Count; i++)
                {
                    CompFeedContainer feed = candidates[i];
                    Thing target = feed.parent;
                    int count = Mathf.Min(carried.stackCount, feed.SpaceLeftFor(carried.def));
                    if (count <= 0)
                    {
                        continue;
                    }

                    ThingOwner? owner = target.TryGetInnerInteractableThingOwner();
                    if (owner == null)
                    {
                        continue;
                    }

                    if (pawn.carryTracker.innerContainer.TryTransferToContainer(carried, owner, count, true) > 0)
                    {
                        lastRejectNote = null;
                        lastRejectLogged = null;
                        if (RailDebugLog.Enabled)
                        {
                            RailDebugLog.Log("卸货：" + pawn.LabelShortCap + " 把 " + count + " " + carried.def.label
                            + " 倒进 " + target.LabelShort + "（优先级 " + feed.unloadPriority + "）");
                        }
                        return;
                    }
                }
            }

            // 没有仓愿意收（种类被过滤掉，或该种类已达上限）：不就地乱丢——
            // 需要兜底就往线路上再放一个"不过滤"的收料仓。这里只记下原因供检视面板显示。
            lastRejectNote = "DMSNF_RailFreight_Rejected".Translate().ToString();
            if (lastRejectLogged != carried)
            {
                lastRejectLogged = carried;
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("卸不掉：" + pawn.LabelShortCap + " 周围没有仓接收 " + carried.def.label
                    + "（种类被过滤或已满），继续带着走");
                }
            }
        }

        /// <summary>
        /// 捡起相邻格（含自身格）里的松散可搬运物：装货站上"有什么装什么"。
        /// </summary>
        private void TryPickup(Pawn pawn)
        {
            Map map = pawn.Map;
            CompRailLoadFilter? loadFilter = CompRailLoadFilter.FindAt(map, pawn.Position);
            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = pawn.Position + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (thing.def.category != ThingCategory.Item || !thing.def.EverHaulable || !thing.Spawned)
                    {
                        continue;
                    }

                    if (thing.IsForbidden(pawn))
                    {
                        continue;
                    }

                    if (loadFilter != null && !loadFilter.Allows(thing))
                    {
                        continue;
                    }

                    int count = Mathf.Min(thing.stackCount, pawn.carryTracker.AvailableStackSpace(thing.def));
                    if (count <= 0)
                    {
                        return;
                    }

                    // 河姆渡没有 Job；走默认 reserve:true 会拿 null CurJob 去 Reserve，
                    // 触发 "tried to reserve thing ... without a valid job"。这里直接不预约。
                    if (pawn.carryTracker.TryStartCarry(thing, count, false) > 0)
                    {
                        if (RailDebugLog.Enabled)
                        {
                            RailDebugLog.Log("装货：" + pawn.LabelShortCap + " 从 " + cell + " 捡起 "
                            + count + " " + thing.def.label);
                        }
                        return;
                    }
                }
            }
        }
    }
}
