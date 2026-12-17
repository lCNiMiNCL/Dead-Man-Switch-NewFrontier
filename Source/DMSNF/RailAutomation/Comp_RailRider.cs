using Verse;
using Verse.AI;

namespace DMSNF
{
    public class CompProperties_RailRider : CompProperties
    {
        // 下发路径后多少 tick 内没有离开当前格，视为被挡住（留出异步寻路的宽限）
        public int blockedGraceTicks = 120;

        // 判定被挡住后，退避多少 tick 再重试，避免每 tick 重复寻路
        public int blockedRetryTicks = 60;

        public CompProperties_RailRider()
        {
            compClass = typeof(CompRailRider);
        }
    }

    /// <summary>
    /// 阉割AI机械体的轨道带动逻辑：脚下是轨道就朝轨道方向走一格，到站后再走下一格。
    /// 四种方向轨道各自规定方向；装货站/卸货站/干活地板这类站点用 inheritDirection，
    /// 沿用进入这一格之前的行进方向，直行通过、不改变走向。
    /// 道岔（分岔节点）额外按判据输出（0/1/2）选一个出口，出口留空则同样直行。
    /// 充电节点上电量没满就原地停下（补电交给 CompRailPowerCell），充满再继续走。
    /// 机械体自身没有任何 JobGiver，也不领工单；一旦有任务在身（干活地板派的工作、玩家手动指令）
    /// 就让位给任务，不再被轨道推着走。离开轨道则原地不动。
    /// </summary>
    public class CompRailRider : ThingComp
    {
        private bool issuedPath;
        private IntVec3 lastPathIssuedFrom;
        private int lastPathIssuedTick;
        private int nextAttemptTick;

        private bool hasLastDirection;
        private RailDirection lastDirection;

        // 基站部署后，河姆渡会出生在停靠格上；必须等它自己离开这一格，才允许自动入库，
        // 否则下一 tick 就会被基站立刻收回去。
        private bool autoDockBlocked;
        private IntVec3 autoDockBlockCell = IntVec3.Invalid;

        public bool HasLastDirection => hasLastDirection;

        public RailDirection LastDirection => lastDirection;

        /// <summary>设置当前朝向，供基站部署 / 非站点格重新进入轨道时使用。</summary>
        public void SetLastDirection(RailDirection direction)
        {
            lastDirection = direction;
            hasLastDirection = true;
        }

        /// <summary>从基站部署回停靠格后恢复运行状态，避免沿用入库前的寻路缓存。</summary>
        public void NotifyDeployed(RailDirection direction, IntVec3 deployCell)
        {
            SetLastDirection(direction);
            issuedPath = false;
            lastPathIssuedFrom = IntVec3.Invalid;
            lastPathIssuedTick = 0;
            nextAttemptTick = 0;
            autoDockBlocked = true;
            autoDockBlockCell = deployCell;
            if (parent is Pawn pawn)
            {
                pawn.pather?.StopDead();
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref hasLastDirection, "railHasLastDirection", false);

            // 用 int 存，避免 Scribe_Values 对枚举的兼容差异；
            // 旧字段缺失时按 North 填，和 hasLastDirection=false 一起表示“暂无方向”。
            int direction = (int)lastDirection;
            Scribe_Values.Look(ref direction, "railLastDirection", (int)RailDirection.North);
            lastDirection = (RailDirection)(direction & 3);

            Scribe_Values.Look(ref autoDockBlocked, "railAutoDockBlocked", false);
            Scribe_Values.Look(ref autoDockBlockCell, "railAutoDockBlockCell", IntVec3.Invalid);
        }

        private CompProperties_RailRider Props => (CompProperties_RailRider)props;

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

            // 有任务在身（正在干活/玩家手动指令）时不插手，任务结束后轨道再接手
            if (pawn.jobs != null && pawn.jobs.curJob != null)
            {
                return;
            }

            // 正在走路就等它走完当前这一格
            if (pawn.pather.Moving)
            {
                return;
            }

            // 部署后必须离开出生格才恢复自动入库，否则基站会在下一 tick 把它立刻收回。
            if (autoDockBlocked && pawn.Position != autoDockBlockCell)
            {
                autoDockBlocked = false;
            }

            // 归属河姆渡到达基站停靠格：无任务时自动入库。放在寻路前，避免它又沿轨道走掉。
            if (!autoDockBlocked
                && pawn.GetComp<CompRailUnitId>() is { } unitId
                && unitId.TryAutoDock(pawn))
            {
                issuedPath = false;
                return;
            }

            int ticksGame = Find.TickManager.TicksGame;
            if (ticksGame < nextAttemptTick)
            {
                return;
            }

            Map map = pawn.Map;
            if (!RailGrid.TryGetCommand(map, pawn.Position, out RailCommand command))
            {
                issuedPath = false;
                return;
            }

            // 充电节点：电量没满就停在这一格等补电（补电由 CompRailPowerCell 做）。
            // 充满了之后 ShouldWaitForCharge 自己变成 false，下一 tick 就继续沿轨道走，不需要谁去"放行"。
            if (command.aux && PowerCell != null && PowerCell.ShouldWaitForCharge(pawn, map, pawn.Position))
            {
                issuedPath = false;
                return;
            }

            bool inherit = command.inheritDirection;
            RailDirection ownDirection = command.direction;

            // 分岔节点（道岔）：先问格子上这台道岔"判据输出是几"，再按输出号取该出口的方向。
            // 出口留空、或者这一格压根没有道岔，就照直走——分岔节点自己的指令本来就是 inherit。
            if (command.aux && TryResolveBranch(pawn, map, pawn.Position, out RailDirection branchDirection))
            {
                inherit = false;
                ownDirection = branchDirection;
            }

            RailDirection direction;
            if (inherit)
            {
                // 站点不定义方向：沿用上一格的行进方向；没有来源（例如被开发者模式直接放在站点上）就原地不动
                if (!hasLastDirection)
                {
                    issuedPath = false;
                    return;
                }

                direction = lastDirection;
            }
            else
            {
                direction = ownDirection;
                lastDirection = direction;
                hasLastDirection = true;
            }

            IntVec3 next = pawn.Position + direction.ToOffset();
            if (!next.InBounds(map))
            {
                return;
            }

            // 上一次下发路径后一直没离开原格，说明前方被挡或不可达，退避一段时间再试
            if (issuedPath && lastPathIssuedFrom == pawn.Position
                && ticksGame - lastPathIssuedTick < Props.blockedGraceTicks)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("卡住：" + pawn.LabelShortCap + " 在 " + pawn.Position
                    + " 想往 " + direction + " 走但没动，退避 " + Props.blockedRetryTicks + " tick");
                }
                nextAttemptTick = ticksGame + Props.blockedRetryTicks;
                return;
            }

            issuedPath = true;
            lastPathIssuedFrom = pawn.Position;
            lastPathIssuedTick = ticksGame;
            pawn.pather.StartPath(next, PathEndMode.OnCell);
        }

        /// <summary>
        /// 分岔节点选出口：读这一格上的道岔（三个出口存在网格分岔层里），问它这台机体的判据输出是几，
        /// 再取该出口的方向。返回 false 表示"照直走"——出口留空、这一格没有道岔、或分岔层里没有数据。
        /// 判定只读"机械体自身 + 这一格"，不扫地图，所以每踏入一格算一次也不心疼。
        /// </summary>
        private static bool TryResolveBranch(Pawn pawn, Map map, IntVec3 cell, out RailDirection direction)
        {
            direction = default;

            // 附加层里先看种类：只有道岔才有"选出口"这回事（充电节点走的是上面那条等电量的路）
            if (!RailGrid.TryGetAux(map, cell, out RailAuxNode node) || node.Kind != RailAuxKind.Branch)
            {
                return false;
            }

            CompRailBranch? branch = CompRailBranch.FindAt(map, cell);
            if (branch == null)
            {
                return false;
            }

            int output = branch.EvaluateOutput(pawn);

            // hasIncoming 传 false：出口留空时 TryResolve 会返回 false，正好就是"不改变走向、照直走"
            if (!node.TryResolve(output, false, default, out RailDirection resolved))
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("分岔：" + pawn.LabelShortCap + " 输出 " + output + " 的出口留空，照直走");
                }
                return false;
            }

            direction = resolved;
            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("分岔：" + pawn.LabelShortCap + " 输出 " + output + " → " + resolved);
            }
            return true;
        }

        /// <summary>
        /// 选中机械体时，按当前指令与上一次方向模拟一小段未来路径，并用世界线段画出来。
        /// 只做几何推演，不移动实体、不派任务、不改变状态；遇到低电充电点或断头停止。
        /// </summary>
        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            try
            {
                if (!(parent is Pawn pawn) || !pawn.Spawned)
                {
                    return;
                }

                Map map = pawn.Map;
                IntVec3 cell = pawn.Position;
                bool hasDirection = hasLastDirection;
                RailDirection direction = lastDirection;

                for (int step = 0; step < 40; step++)
                {
                    if (!RailGrid.TryGetCommand(map, cell, out RailCommand command))
                    {
                        return;
                    }

                    if (command.aux && PowerCell != null && PowerCell.ShouldWaitForCharge(pawn, map, cell))
                    {
                        return;
                    }

                    if (command.aux && RailGrid.TryGetAux(map, cell, out RailAuxNode node)
                        && node.Kind == RailAuxKind.Branch)
                    {
                        CompRailBranch? branch = CompRailBranch.FindAt(map, cell);
                        if (branch != null)
                        {
                            int output = branch.EvaluateOutput(pawn);
                            if (!node.TryResolve(output, hasDirection, direction, out RailDirection resolved))
                            {
                                return;
                            }

                            direction = resolved;
                            hasDirection = true;
                        }
                        else if (command.inheritDirection && !hasDirection)
                        {
                            return;
                        }
                    }
                    else if (command.inheritDirection)
                    {
                        if (!hasDirection)
                        {
                            return;
                        }
                    }
                    else
                    {
                        direction = command.direction;
                        hasDirection = true;
                    }

                    IntVec3 next = cell + direction.ToOffset();
                    if (!next.InBounds(map) || !RailGrid.TryGetCommand(map, next, out _))
                    {
                        return;
                    }

                    GenDraw.DrawLineBetween(
                        cell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                        next.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                        SimpleColor.Green);
                    cell = next;
                }
            }
            catch (System.Exception ex)
            {
                RailDrawGuard.Report("路径推演 Comp_RailRider", parent, ex);
            }
        }

        private CompRailPowerCell? powerCell;
        private bool powerCellResolved;

        /// <summary>
        /// 机体上的电力单元；这台机械体没挂就是 null（不参与充电，照常被轨道带走）。
        ///
        /// 缓存假设：`CompRailPowerCell` 由 mech def 在 spawn 时一次性挂载，当前系统不支持运行中增删 comp；
        /// 因此一旦解析就缓存到本体生命周期结束。如果以后支持运行时增删，必须在增删后
        /// 重置 `powerCellResolved=false` 并重新解析。
        /// </summary>
        private CompRailPowerCell? PowerCell
        {
            get
            {
                if (!powerCellResolved && parent is Pawn pawn)
                {
                    powerCell = pawn.GetComp<CompRailPowerCell>();
                    powerCellResolved = true;
                }

                return powerCell;
            }
        }
    }
}
